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
            app.Resources.MergedDictionaries.Add(SimpleTheme())
            app.RunWithMainWindow<MainWindow>()

        AppBuilder
            .Configure<GlobalAppProperties>()
            .EnableDebugMessagesIfNeeded()
            .InitializePlatform()
            .Start(appMain, args)

        0
