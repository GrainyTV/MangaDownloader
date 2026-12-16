namespace MangaDownloader

open Avalonia
open Avalonia.Controls
open Avalonia.Input
open Avalonia.Markup.Xaml
open Avalonia.Styling
open System.Diagnostics

type MainWindowViewModel(window: Window, app: Avalonia.Application) =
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

    let quitBtn = CommandAdapter(fun () -> window.Close())

    do
        app.ActualThemeVariantChanged.Add(fun args ->
            if app.ActualThemeVariant = ThemeVariant.Dark then
                themeSwitchLabel.Property <- light
            else
                themeSwitchLabel.Property <- dark
        )

    member self.UnhideDataProviderPanel = unhideDataProviderPanel
    member self.ThemeSwitch             = themeSwitch
    member self.ThemeSwitchLabel        = themeSwitchLabel
    member self.QuitBtn                 = quitBtn

type MainWindow() as self =
    inherit Window()

    do
        AvaloniaXamlLoader.Load(self)
        self.DataContext <- MainWindowViewModel(self, Application.Current)

    member self.AppBarDoubleTapped(sender: obj, e: Input.TappedEventArgs): unit =
        match self.WindowState with
        | WindowState.FullScreen -> self.WindowState <- WindowState.Normal
        | _                      -> self.WindowState <- WindowState.FullScreen

    member self.AppBarPressed(sender: obj, e: Input.PointerPressedEventArgs): unit =
        self.BeginMoveDrag(e)
