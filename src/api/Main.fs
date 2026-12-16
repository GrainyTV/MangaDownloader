namespace MangadexApi

open System
open System.IO

module Requests =
    type Result =
    | Success
    | Failure

    type MangadexRequest = {
        Title: option<string>
        Url: string
        WorkContext: option<MangadexWorkContext>
    }

    let NEW_REQUEST: MangadexRequest = {
        Title       = None
        Url         = String.Empty
        WorkContext = None
    }

    type MangadexUserInput = {
        Requests: array<MangadexRequest>
        UserFolder: Uri
        Progress: Event<float>
        Finished: Event<Result>
    }

    type MangadexQueryInput = {
        ChapterRange: seq<int>
        Title: option<string>
        Url: string
        UserFolder: Uri
        Progress: Event<float>
        Finished: Event<Result>
    }

module EntryPoint =
    let private selectCacheFolderFrom(userFolder: string): string =
        Path.Join(userFolder, ".MangaDownloader")

    let private invokePipelineOnRequestAsync(request: Requests.MangadexRequest) (rootCacheFolder: string) (progress: Event<float>) (progressTick: float): Async<unit> =
        async {
            let chapterId = Uri(request.Url).GetMangadexUuidSegment()

            // Step 1. - Set up context object for request
            // ---
            let! context: MangadexWorkContext =
                match request.WorkContext with
                | Some ctx -> async.Return ctx
                | None ->
                    async {
                        let! chapterInfo = Http.sendGetRequestToJson($"https://api.mangadex.org/chapter/{chapterId}?includes[]=scanlation_group&includes[]=manga") (Decoders.mangadexChapterInfoSingle)
                        return MangadexWorkContext(rootCacheFolder, request.Title, chapterInfo.Content)
                    }
            progress.Trigger(progressTick)

            // Step 2. - Collect required image information
            // ---
            let! imagesInfo = Http.sendGetRequestToJson($"https://api.mangadex.org/at-home/server/{chapterId}") (Decoders.mangadexChapterImages)
            progress.Trigger(progressTick)

            // Step 3. - Acquire local image files
            // ---
            let! assocArray = Image.downloadImagesAsync (context) (imagesInfo.Content)
            progress.Trigger(progressTick)

            // Step 4. - Create final PDF
            // ---
            do! Pdf.createFinalPdfAsync (context) (assocArray)
            progress.Trigger(progressTick)
        }

    let startWorkingOnUserInputAsync(input: Requests.MangadexUserInput): Async<unit> =
        async {
            let rootCacheFolder =
                match input.Requests[0].WorkContext with
                | Some ctx -> ctx.RootCacheFolder
                | None     -> selectCacheFolderFrom(input.UserFolder.LocalPath)

            let stepCount    = 4.0
            let requestCount = float input.Requests.Length
            let progressTick = Math.Round(100.0 / requestCount / stepCount, 3)

            let mutable result = Requests.Result.Success

            try
                try
                    let jobs =
                        input.Requests
                        |> Seq.map(fun request -> invokePipelineOnRequestAsync (request) (rootCacheFolder) (input.Progress) (progressTick))

                    do! Async.Parallel(jobs, Environment.ProcessorCount) |> Async.Ignore

                with
                | exn ->
                    printfn $"error ({exn})"
                    result <- Requests.Result.Failure

            finally
                if Directory.Exists(rootCacheFolder) then
                    Directory.Delete(rootCacheFolder, recursive=true)

                input.Finished.Trigger(result)
        }

    let startWorkingOnComplexUserQueryInputAsync(input: Requests.MangadexQueryInput) =
        async {
            let cacheFolder = selectCacheFolderFrom(input.UserFolder.LocalPath)

            let needed = Set.ofSeq(input.ChapterRange)
            let found  = ResizeArray<int>()

            let requests = ResizeArray<Requests.MangadexRequest>()
            let mangaId  = Uri(input.Url).GetMangadexUuidSegment()

            let! mangaInfo = Http.sendGetRequestToJson($"https://api.mangadex.org/manga/{mangaId}") (Decoders.mangadexMangaInfo)
            let title      = MangadexWorkContext.getUserProvidedTitleOrTryFindFallback (input.Title) (mangaInfo.Content)

            let batch = 500
            let mutable iter: int          = 0
            let mutable offset: int        = 0
            let mutable count: option<int> = None

            while count.IsNone || offset < count.Value do
                let! feedInfo = Http.sendGetRequestToJson($"https://api.mangadex.org/manga/{mangaId}/feed?limit={batch}&offset={offset}&translatedLanguage[]=en&order[publishAt]=asc&order[chapter]=asc&includes[]=scanlation_group") (Decoders.mangadexFeedInfo)
                let content   = feedInfo.Content

                if count.IsNone then
                    count <- Some(content.TotalFeedEntryCount)

                for entry in content.Entries do
                    match entry.Chapter with
                    | Some chapterStr ->
                        let mutable chapterF: float = 0

                        let parsed  = Double.TryParse(chapterStr, &chapterF)
                        let chapter = int(Math.Floor(chapterF))

                        if parsed && needed.Contains(chapter) then
                            found.Add(chapter)
                            requests.Add({
                                Title       = Some(title)
                                Url         = $"https://mangadex.org/chapter/{entry.ChapterId}"
                                WorkContext = Some(MangadexWorkContext(cacheFolder, title, chapterStr))
                            })

                    | None -> ()

                iter   <- iter + 1
                offset <- iter * batch

            let remainder = Set.difference (needed) (Set.ofSeq found)
            // TODO: ensure we found all requested chapters the user needs

            do! startWorkingOnUserInputAsync ({
                Requests   = requests.ToArray()
                UserFolder = input.UserFolder
                Progress   = input.Progress
                Finished   = input.Finished
            })
        }

// Different requests for testing:
// -------------------------------
// { EMPTY_REQUEST with Title = None; Url = "https://mangadex.org/chapter/e75693e8-9387-498d-8fc3-39ec612b8dbb" }
// { EMPTY_REQUEST with Title = None; Url = "https://mangadex.org/chapter/9f5d95dc-3cb8-44f9-a76f-399e0626e0cd" }
// { EMPTY_REQUEST with Title = None; Url = "https://mangadex.org/chapter/6f63aaec-387b-46d0-9ac4-a4f52f0505ef" }
// { EMPTY_REQUEST with Title = Some("Guilty Library"); Url = "https://mangadex.org/chapter/1856f8c7-8b84-42f0-9158-91205f0bfe2c" } (No title)
// { EMPTY_REQUEST with Title = Some("Qualia the Purple"); Url = "https://mangadex.org/chapter/f947b938-92ef-4098-ad45-9fdeb82c01d3" } (Inner "half" chapter)
// https://mangadex.org/title/3d0c83fd-2fc9-4f00-93f3-bd134f755e4b/adabana (Bad image format for PdfSharp)
