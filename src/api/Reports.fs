namespace MangadexApi

open System
open System.Text

[<AbstractClass;Sealed>]
type ReportBack private () =
    static let mutable buffer = StringBuilder() // todo: capacity
    static let bufferChanged  = Event<string>()

    static member Text        = buffer.ToString()
    static member LogsUpdated = bufferChanged.Publish

    static member success (context: MangadexWorkContext): unit =
        buffer.AppendLine($"\x1B[1,[SUCCESS]\x1b[0m {context.PublishArtifact}") |> ignore
        bufferChanged.Trigger(ReportBack.Text)

    static member failure (message: string): unit =
        buffer.AppendLine($"[FAILURE] {message}") |> ignore
        bufferChanged.Trigger(ReportBack.Text)
