namespace MangaDownloader

open Avalonia
open Avalonia.Controls
open Avalonia.Input
open Avalonia.Markup.Xaml
open Avalonia.Styling
open System.Diagnostics

type MainWindowViewModel(window: Window) =
    let unhideDataProviderPanel = CommandAdapter(fun () ->
        let dpp = window.FindControl("DataProviderPanelMain")

        if not(obj.ReferenceEquals(dpp, null)) then
            if not dpp.IsVisible then
                dpp.IsVisible <- true
                dpp.IsEnabled <- true
        else
            Debug.WriteLine($"StackPanel not found! ({dpp})")
    )

    let themeSwitch = CommandAdapter(fun () ->
        if Application.Current.ActualThemeVariant = ThemeVariant.Dark then
            Application.Current.RequestedThemeVariant <- ThemeVariant.Light
        else
            Application.Current.RequestedThemeVariant <- ThemeVariant.Dark
    )

    member self.UnhideDataProviderPanel =
        unhideDataProviderPanel

    member self.ThemeSwitch =
        themeSwitch

type MainWindow() as self =
    inherit Window()

    do
        AvaloniaXamlLoader.Load(self)
        self.DataContext <- MainWindowViewModel(self)

    member self.AppBarDoubleTapped(sender: obj, e: Input.TappedEventArgs): unit =
        match self.WindowState with
        | WindowState.FullScreen ->
            self.WindowState <- WindowState.Normal
        | _ ->
            self.WindowState <- WindowState.FullScreen

    member self.AppBarPressed(sender: obj, e: Input.PointerPressedEventArgs): unit =
        self.BeginMoveDrag(e)
