namespace MangaDownloader

open Avalonia
open Avalonia.Controls
open Avalonia.Input
open Avalonia.Markup.Xaml
open Avalonia.Platform
open Avalonia.Styling

open OwnaudioNET
open OwnaudioNET.Mixing
open OwnaudioNET.Sources
open System
open System.Diagnostics

type MainWindowViewModel(window: Window, app: Avalonia.Application, player: AudioMixer) =
    let songCache =
        AssetLoader.GetAssets(Uri("avares://MangaDownloader/assets/audio"), null)
        |> Seq.randomShuffle
        |> Seq.toArray

    let mutable songIdx = 0

    let queueNextActiveSong(): unit =
        player.ClearSources()
        player.MasterClock.Reset()
        player.AddSource(
            new FileSource(
                AssetLoader.Open(songCache[songIdx]),
                Ownaudio.Decoders.AudioFormat.Mp3
            )
        ) |> ignore

    let unhideDataProviderPanel = CommandAdapter(fun () ->
        let dpp = window.FindControl("DataProviderPanelMain")

        if not(obj.ReferenceEquals(dpp, null)) then
            if not dpp.IsVisible then
                dpp.IsVisible <- true
                dpp.IsEnabled <- true
        else
            Debug.WriteLine($"StackPanel not found! ({dpp})")
    )

    let (light, dark)    = ("Light Theme", "Dark Theme")
    let themeSwitchLabel = RefreshProperty<string>(dark)
    let themeSwitch      = CommandAdapter(fun () ->
        if app.ActualThemeVariant = ThemeVariant.Dark then
            app.RequestedThemeVariant <- ThemeVariant.Light
        else
            app.RequestedThemeVariant <- ThemeVariant.Dark
    )

    let (audioOn, audioOff) = ("Audio ON", "Audio OFF")
    let audioToggleLabel    = RefreshProperty<string>(audioOff)
    let audioToggle         = CommandAdapter(fun () ->
        if player.IsRunning then
            player.Pause()
            audioToggleLabel.Property <- audioOn
        else
            player.Start()
            audioToggleLabel.Property <- audioOff
    )

    let logsWindowOpen = CommandAdapter(fun () ->
        let logWindow = LogWindow()

        logWindow.ShowDialog(window)
        |> Async.AwaitTask
        |> Async.StartImmediate
    )

    let quitBtn = CommandAdapter(fun () -> window.Close())

    do
        app.ActualThemeVariantChanged.Add(fun _ ->
            if app.ActualThemeVariant = ThemeVariant.Dark then
                themeSwitchLabel.Property <- light
            else
                themeSwitchLabel.Property <- dark
        )

        player.PlaybackEnded.Add(fun _ ->
            songIdx <- (songIdx + 1) % songCache.Length
            queueNextActiveSong()
        )

        queueNextActiveSong()

    member self.UnhideDataProviderPanel = unhideDataProviderPanel
    member self.ThemeSwitch             = themeSwitch
    member self.ThemeSwitchLabel        = themeSwitchLabel
    member self.AudioToggle             = audioToggle
    member self.AudioToggleLabel        = audioToggleLabel
    member self.LogsWindowOpen          = logsWindowOpen
    member self.QuitBtn                 = quitBtn

type MainWindow() as self =
    inherit Window()

    let player = new AudioMixer(OwnaudioNet.Engine.UnderlyingEngine, MasterVolume=0.5f)

    do
        player.Start()

        AvaloniaXamlLoader.Load(self)
        self.DataContext <- MainWindowViewModel(self, Application.Current, player)

    member self.AppBarDoubleTapped(sender: obj, e: Input.TappedEventArgs): unit =
        match self.WindowState with
        | WindowState.FullScreen -> self.WindowState <- WindowState.Normal
        | _                      -> self.WindowState <- WindowState.FullScreen

    member self.AppBarPressed(sender: obj, e: Input.PointerPressedEventArgs): unit =
        self.BeginMoveDrag(e)
