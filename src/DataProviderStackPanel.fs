namespace MangaDownloader

open Avalonia.Platform
open Avalonia.Collections
open Avalonia.Controls
open Avalonia.Markup.Xaml
open Avalonia.Media.Imaging
open Avalonia.Threading

open MangadexApi.EntryPoint
open MangadexApi.Requests

open System
open System.ComponentModel

type ActivePanel =
| Title             = 0
| OperationMode     = 1
| Url               = 2
| ProcessInProgress = 3
| ProcessFinished   = 4

type RefreshProperty<'T>(defaultValue: 'T) =
    let propertyChanged  = Event<PropertyChangedEventHandler, PropertyChangedEventArgs>()
    let mutable property = defaultValue

    interface INotifyPropertyChanged with
        [<CLIEvent>]
        member self.PropertyChanged = propertyChanged.Publish

    member self.Property
        with get() =
            property

        and set value =
            property <- value
            propertyChanged.Trigger(self, PropertyChangedEventArgs(nameof self.Property))

// TODO: introduce enum instead of magic int values
type DataProviderStackPanelViewModel(changePanelToEvent: Event<ActivePanel>) =
    let mutable titleText            = ""
    let mutable useSiteProvidedTitle = false

    let mutable isSingleChapter = true

    let mutable urlText = ""

    let progressChanged = Event<float>()
    let progress        = RefreshProperty<float>(0.0)

    let processFinished        = Event<Result>()
    let processResultImageSucc = new Bitmap(AssetLoader.Open(Uri("avares://MangaDownloader/assets/img/partypopper-64.png")))
    let processResultImageFail = new Bitmap(AssetLoader.Open(Uri("avares://MangaDownloader/assets/img/warningsign-64.png")))
    let mutable processResult  = Result.Success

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

    member self.TitleText
        with get()    = titleText
        and set value = titleText <- value

    member self.UseSiteProvidedTitle
        with get()    = useSiteProvidedTitle
        and set value = useSiteProvidedTitle <- value

    member self.TitleNext =
        CommandAdapter(fun () -> changePanelToEvent.Trigger(ActivePanel.OperationMode))

    member self.SingleChapterRadio =
        CommandAdapter(fun () -> isSingleChapter <- true)

    member self.MultipleChaptersRadio =
        CommandAdapter(fun () -> isSingleChapter <- false)

    member self.ModeNext =
        CommandAdapter(fun () -> changePanelToEvent.Trigger(ActivePanel.Url))

    member self.UrlText
        with get()    = urlText
        and set value = urlText <- value

    member self.UrlNext =
        CommandAdapter(fun () ->
            changePanelToEvent.Trigger(ActivePanel.ProcessInProgress)

            MangadexApi.EntryPoint.startWorkingOnUserInputAsync({
                Requests   = [|
                    { NEW_REQUEST with
                        Title = if self.UseSiteProvidedTitle then None else Some(self.TitleText)
                        Url   = self.UrlText }
                |]
                UserFolder = "/home/akane/Downloads/Mangadex"
                Progress   = progressChanged
                Finished   = processFinished
            }) |> Async.StartImmediate
        )

    member self.Progress = progress

    member self.ProcessResultText
        with get() =
            match processResult with
            | Success -> "Operation completed"
            | Failure -> "Operation failed"

    member self.ProcessResultImage
        with get() =
            match processResult with
            | Success -> processResultImageSucc
            | Failure -> processResultImageFail

//|
//| Helper widget that keeps one of its children active at a time
//|
type DataProviderStackPanel() as self =
    inherit UserControl()

    static let ActivePanelProperty = Avalonia.AvaloniaProperty.Register<DataProviderStackPanel, DataProviderPanel>("ActivePanel")

    let panelChanged = Event<ActivePanel>()
    let panels       = AvaloniaList<DataProviderPanel>()

    let hidePanel(): unit =
        self.IsVisible <- false
        self.IsEnabled <- false

    do
        AvaloniaXamlLoader.Load(self)

        self.DataContext <- DataProviderStackPanelViewModel(panelChanged)
        self.ActivePanel <- panels[int ActivePanel.Title]

        // PanelChanged event changes the active view
        // ---
        Event.add (fun panelType -> self.ActivePanel <- panels[int panelType]) panelChanged.Publish

        // Panel is HIDDEN by default
        // ---
        hidePanel()

    member self.Panels =
        panels

    member self.ActivePanel
        with get()    = self.GetValue(ActivePanelProperty)
        and set value =
            value.Close.Add(hidePanel)
            self.SetValue(ActivePanelProperty, value) |> ignore
