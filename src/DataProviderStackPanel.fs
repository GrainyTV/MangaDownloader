namespace MangaDownloader

open Avalonia.Collections
open Avalonia.Controls
open Avalonia.Markup.Xaml
open Avalonia.Media.Imaging
open Avalonia.Platform
open Avalonia.Platform.Storage
open Avalonia.Threading

open MangadexApi.EntryPoint
open MangadexApi.Requests

open System
open System.IO
open System.ComponentModel

type ActivePanel =
| Title             = 0
| OperationMode     = 1
| Url               = 2
| UserFolder        = 3
| ProcessInProgress = 4
| ProcessFinished   = 5
| ChapterRange      = 6
| Language          = 7

type RefreshProperty<'T>(defaultValue: 'T) =
    static let propertyChanged = Event<PropertyChangedEventHandler, PropertyChangedEventArgs>()

    let mutable property = defaultValue

    interface INotifyPropertyChanged with
        [<CLIEvent>]
        member self.PropertyChanged = propertyChanged.Publish

    member self.Property
        with get() = property

        and set value =
            property <- value
            propertyChanged.Trigger(self, PropertyChangedEventArgs(nameof self.Property))

type DataProviderStackPanelViewModel(changePanelToEvent: Event<ActivePanel>, enableUiInteraction: bool -> unit) =
    let mutable topLevel: option<TopLevel> = None

    let progressChanged = Event<float>()
    let processFinished = Event<Result>()

    // Title (0)
    // ---
    let titleText            = RefreshProperty<string>("")
    let useSiteProvidedTitle = RefreshProperty<bool>(false)
    let titleProceedBtn      = CommandAdapter(fun () -> changePanelToEvent.Trigger(ActivePanel.OperationMode))

    // OperationMode (1)
    // ---
    let mutable operationModeSingleChapter = true
    let operationModeSingleChapterRadio    = CommandAdapter(fun () -> operationModeSingleChapter <- true)
    let operationModeMultipleChaptersRadio = CommandAdapter(fun () -> operationModeSingleChapter <- false)
    let operationModeProceedBtn            = CommandAdapter(fun () -> changePanelToEvent.Trigger(ActivePanel.Url))

    // Url (2)
    // ---
    let urlText       = RefreshProperty<string>("")
    let urlProceedBtn = CommandAdapter(fun () -> changePanelToEvent.Trigger(ActivePanel.UserFolder))

    // UserFolder (3)
    // ---
    let mutable folder: option<Uri> = None
    let folderPickerOpt             = FolderPickerOpenOptions(AllowMultiple=false, Title="Select output folder")
    let folderSelectDialogBtn       = CommandAdapter(fun () ->
        match topLevel with
        | Some tl ->
            async {
                enableUiInteraction(false)
                let! startup = tl.StorageProvider.TryGetFolderFromPathAsync(Directory.GetCurrentDirectory()) |> Async.AwaitTask
                folderPickerOpt.SuggestedStartLocation <- startup

                let! selected = tl.StorageProvider.OpenFolderPickerAsync(folderPickerOpt) |> Async.AwaitTask

                if selected.Count > 0 then
                    Dispatcher.UIThread.Invoke(fun () -> folder <- Some(selected[0].Path))

                enableUiInteraction(true)
            }
            |> Async.StartImmediate
        | None -> ()
    )

    let folderSelectProceedBtn = CommandAdapter(fun () ->
        if operationModeSingleChapter then
            changePanelToEvent.Trigger(ActivePanel.ProcessInProgress)

            MangadexApi.EntryPoint.startWorkingOnUserInputAsync({
                Requests   = [|
                    { NEW_REQUEST with
                        Title = if not useSiteProvidedTitle.Property then Some(titleText.Property) else None
                        Url   = urlText.Property }
                |]
                UserFolder = folder.Value
                Progress   = progressChanged
                Finished   = processFinished
            }) |> Async.StartImmediate

        else
            changePanelToEvent.Trigger(ActivePanel.ChapterRange)
    )

    let folderSelectProceedBtnLabelSingle   = "Start"
    let folderSelectProceedBtnLabelMultiple = "Next"

    let progress = RefreshProperty<float>(0.0)

    let processResultImageSucc = new Bitmap(AssetLoader.Open(Uri("avares://MangaDownloader/assets/img/partypopper-64.png")))
    let processResultImageFail = new Bitmap(AssetLoader.Open(Uri("avares://MangaDownloader/assets/img/warningsign-64.png")))
    let mutable processResult  = Result.Success

    let chapterRangeLower      = RefreshProperty<string>("")
    let chapterRangeUpper      = RefreshProperty<string>("")
    let chapterRangeProceedBtn = CommandAdapter(fun () -> changePanelToEvent.Trigger(ActivePanel.Language))

    // Language (7)
    // ---
    let availableLanguages = [
        "English"
        "Japanese"
        "Japanese (Romanized)"
        "Chinese (Simplified)"
        "Indonesian"
    ]
    let selectedLanguage   = RefreshProperty<string>(availableLanguages[0])
    let languageProceedBtn = CommandAdapter(fun () ->
        changePanelToEvent.Trigger(ActivePanel.ProcessInProgress)

        MangadexApi.EntryPoint.startWorkingOnComplexUserQueryInputAsync({
            ChapterRange = seq{ Int32.Parse(chapterRangeLower.Property) .. Int32.Parse(chapterRangeUpper.Property) }
            Title        = if not useSiteProvidedTitle.Property then Some(titleText.Property) else None
            Url          = urlText.Property
            UserFolder   = folder.Value
            Progress     = progressChanged
            Finished     = processFinished
        }) |> Async.StartImmediate
    )

    do
        Event.add (fun increaseBy ->
            Dispatcher.UIThread.Invoke(fun () -> progress.Property <- Math.Min(progress.Property + increaseBy, 100))
        ) progressChanged.Publish

        Event.add (fun result ->
            Dispatcher.UIThread.Invoke(fun () ->
                processResult <- result
                changePanelToEvent.Trigger(ActivePanel.ProcessFinished)
            )
        ) processFinished.Publish

    member self.TopLevel
        with set value = topLevel <- Some(value)

    member self.TitleText            = titleText
    member self.UseSiteProvidedTitle = useSiteProvidedTitle
    member self.TitleProceedBtn      = titleProceedBtn

    member self.OperationModeSingleChapterRadio    = operationModeSingleChapterRadio
    member self.OperationModeMultipleChaptersRadio = operationModeMultipleChaptersRadio
    member self.OperationModeProceedBtn            = operationModeProceedBtn

    member self.UrlText       = urlText
    member self.UrlProceedBtn = urlProceedBtn

    member self.FolderSelectDialogBtn       = folderSelectDialogBtn
    member self.FolderSelectProceedBtn      = folderSelectProceedBtn
    member self.FolderSelectProceedBtnLabel =
        if operationModeSingleChapter then folderSelectProceedBtnLabelSingle
        else folderSelectProceedBtnLabelMultiple

    member self.Progress = progress

    member self.ProcessResultText
        with get() =
            match processResult with
            | Success -> "Success"
            | Failure -> "Issue detected"

    member self.ProcessResultImage
        with get() =
            match processResult with
            | Success -> processResultImageSucc
            | Failure -> processResultImageFail

    member self.ChapterRangeLower      = chapterRangeLower
    member self.ChapterRangeUpper      = chapterRangeUpper
    member self.ChapterRangeProceedBtn = chapterRangeProceedBtn

    member self.AvailableLanguages = availableLanguages
    member self.SelectedLanguage   = selectedLanguage
    member self.LanguageProceedBtn = languageProceedBtn

//|
//| Helper widget that keeps one of its children active at a time
//|
type DataProviderStackPanel() as self =
    inherit UserControl()

    static let ActivePanelProperty = Avalonia.AvaloniaProperty.Register<DataProviderStackPanel, DataProviderPanel>("ActivePanel")

    let panelChanged = Event<ActivePanel>()
    let panels       = AvaloniaList<DataProviderPanel>()

    let enableUiInteraction(enable: bool): unit =
        self.IsEnabled <- enable

    let hidePanel(): unit =
        enableUiInteraction(false)
        self.IsVisible <- false

    let viewmodel = DataProviderStackPanelViewModel(panelChanged, enableUiInteraction)

    do
        AvaloniaXamlLoader.Load(self)

        self.DataContext <- viewmodel
        self.ActivePanel <- panels[int ActivePanel.Title]

        // PanelChanged event changes the active view
        // ---
        Event.add (fun panelType -> self.ActivePanel <- panels[int panelType]) panelChanged.Publish

        // Panel is HIDDEN by default
        // ---
        hidePanel()

    override self.OnLoaded(e: Avalonia.Interactivity.RoutedEventArgs): unit =
        base.OnLoaded(e: Avalonia.Interactivity.RoutedEventArgs)
        viewmodel.TopLevel <- TopLevel.GetTopLevel(self)

    member self.Panels =
        panels

    member self.ActivePanel
        with get()    = self.GetValue(ActivePanelProperty)
        and set value =
            value.Close.Add(hidePanel)
            self.SetValue(ActivePanelProperty, value) |> ignore
