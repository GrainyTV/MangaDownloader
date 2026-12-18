namespace MangaDownloader

open Avalonia
open Avalonia.Controls
open Avalonia.Styling
open Avalonia.Themes.Simple
open OwnaudioNET
open System

module EntryPoint =
    [<EntryPoint>]
    [<STAThread>]
    let main (args: array<string>): int =
        let appMain (app: Application) (_: array<String>): unit =
            app.Resources.MergedDictionaries.Add(SimpleTheme())
            app.RunWithMainWindow<MainWindow>()

        OwnaudioNet.Initialize(
            #if DEBUG
                Logger.Log.Level.Info
            #else
                Logger.Log.Level.Disabled
            #endif
        )
        OwnaudioNet.Start()

        AppBuilder
            .Configure<GlobalAppProperties>()
            .EnableDebugMessagesIfNeeded()
            .InitializePlatform()
            .Start(appMain, args)

        0
