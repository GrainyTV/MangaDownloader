namespace MangaDownloader

open Avalonia
open System
open System.Diagnostics

[<AutoOpen>]
module ExtFns =
    type AppBuilder with
        member self.EnableDebugMessagesIfNeeded(): AppBuilder =
        #if DEBUG
            Trace.Listeners.Add(new TextWriterTraceListener(Console.Error)) |> ignore
            Trace.AutoFlush <- true
            self.LogToTrace() |> ignore
        #endif
            self

        member self.InitializePlatform(): AppBuilder =
            let builder = self.UsePlatformDetect()

            if OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("XDG_SESSION_TYPE") = "wayland" then
                builder.UseWayland()
            else
                builder
