namespace MangadexApi

open System
open System.IO

type MangadexWorkContext private (rootCacheFolder: string, title: string, chapterOrNone: option<string>) =
    static let createUniqueChapterSymbolFrom(chapterOrNone: option<string>): string =
        match chapterOrNone with
        | Some chapter ->
            let dotPosition = chapter.IndexOf('.')
            let isChapterFractional = dotPosition <> -1

            let (numerator, denominator) =
                if not isChapterFractional then (chapter, String.Empty)
                else (chapter.Substring(0, dotPosition), "-" + chapter.Substring(dotPosition + 1))

            let mutable chapterNumber: uint32 = 0u
            let parsed = UInt32.TryParse(numerator, &chapterNumber)

            if parsed then $"{chapterNumber:D5}{denominator}"
            else $"{numerator}{denominator}"

        | None ->
            // We can introduce a <UUID> if not chapter info is not available
            // This should fire very rarely either way
            // ---
            let uuid = Guid.NewGuid()
            uuid.ToString()

    static let getUserProvidedTitleOrTryFindFallback(titleOrNone: option<string>) (relationships: array<MangadexChapterInfoRelationship>): string =
        match titleOrNone with
        | Some title ->
            title
        | None ->
            let localizedTitles =
                relationships
                |> Seq.choose (fun rel ->
                        match rel with
                        | Manga(localizedTitles) -> Some(localizedTitles)
                        | _ -> None
                    )
                |> Seq.head

            if not localizedTitles.IsEmpty then
                let englishTitle = localizedTitles.TryFind("en")

                if englishTitle.IsSome then englishTitle.Value
                else localizedTitles.Values |> Seq.head
            else
                raise (InvalidOperationException("Unable to deduce fallback title"))

    let mangaTitle    = title
    let chapterSymbol = createUniqueChapterSymbolFrom (chapterOrNone)
    let uniqueId      = $"{mangaTitle} {chapterSymbol}"

    let userFolder      = Directory.GetParent(rootCacheFolder).FullName
    let cacheFolder     = Path.Join(rootCacheFolder, uniqueId)
    let publishFolder   = Path.Join(userFolder, mangaTitle)
    let publishArtifact = Path.Join(publishFolder, $"{uniqueId}.pdf")

    do
        Directory.CreateDirectory(cacheFolder) |> ignore
        Directory.CreateDirectory(publishFolder) |> ignore

    new(rootCacheFolder: string, titleOrNone: option<string>, info: MangadexChapterInfoResponse) =
        let mangaTitle = getUserProvidedTitleOrTryFindFallback (titleOrNone) (info.Relationships)
        MangadexWorkContext(rootCacheFolder, title=mangaTitle, chapterOrNone=info.Chapter)

    new(rootCacheFolder: string, title: string, chapter: string) =
        MangadexWorkContext(rootCacheFolder, title=title, chapterOrNone=Some(chapter))

    member self.RootCacheFolder =
        rootCacheFolder

    member self.CacheFolder =
        cacheFolder

    member self.PublishArtifact =
        publishArtifact
