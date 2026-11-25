namespace MangadexApi

open PdfSharp.Pdf
open System
open System.Runtime.CompilerServices

[<Extension>]
type ExtFns =
    // Language specific JSON is parsed as a list, where each element is also a list with a single key-value element
    // This function transforms that to a normal Map structure that makes more sense
    // ---
    [<Extension>]
    static member inline AccumulateIntoSingleMap<'a, 'b when 'a : comparison>(self: seq<list<'a * 'b>>): Map<'a, 'b> =
        self
        |> Seq.fold (fun accum kvLs ->
            let (key, value) = kvLs[0]
            Map.add key value accum
        ) (Map.empty)

    // Populates a PDF document with `count` empty pages
    // By default you can only add a single page at a time
    // ---
    [<Extension;TailCall>]
    static member AddPages(self: PdfDocument, count: int): unit =
        if count > 0 then
            self.AddPage() |> ignore
            self.AddPages(count - 1)

    // Extracts the uuid segment from a MangaDex url
    // They always have this as the 3rd component (2nd with 0-based indexing)
    // e.g. https://mangadex.org/title/<UUID>/...
    //      [         0         ][  1 ][  2  ]
    // ---
    [<Extension>]
    static member inline GetMangadexUuidSegment(self: Uri): string =
        if self.Segments.Length < 3 then
            raise (InvalidOperationException($"Cannot take UUID of MangaDex url `{self.ToString()}` with less than three segments in Extensions.fs:GetMangadexUuidSegment(...)"))

        self.Segments[2].TrimEnd('/')
