namespace MangaDownloader

open Avalonia
open Avalonia.Controls
open Avalonia.Styling
open Avalonia.Themes.Simple
open System

module EntryPoint =
    [<EntryPoint>]
    [<STAThread>]
    let main (args: array<string>): int =
        let appMain (app: Application) (_: array<String>): unit =
            Resources.registerDictionary ("Application") (app)
            Resources.registerDictionary ("Fonts") (app)

            Resources.registerTheme (ThemeVariant.Dark, "DarkTheme") (app)
            Resources.registerTheme (ThemeVariant.Light, "LightTheme") (app)

            Resources.registerStyles ("Styles") (app)

            app.Resources.MergedDictionaries.Add(SimpleTheme())
            app.RunWithMainWindow<MainWindow>()

        AppBuilder
            .Configure()
            .EnableDebugMessagesIfNeeded()
            .UsePlatformDetect()
            .UseWayland()
            .Start(appMain, args)

        0
