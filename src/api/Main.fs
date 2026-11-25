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
        UserFolder: string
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
                | None     -> selectCacheFolderFrom(input.UserFolder)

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

    let findRangeOfChaptersAsync(): Async<unit> =
        async {
            let first = 21
            let last  = 28
            //let url   = "https://mangadex.org/title/733fc3ac-deca-444e-bb79-14186e00ccf1/shadows-house"
            //let title = "Shadows House"

            //let url   = "https://mangadex.org/title/2107b84a-fc7f-41ca-afb6-9935e614bac1/murasakiiro-no-qualia"
            //let title = "Murasakiiro no Qualia"

            let url = "https://mangadex.org/title/3d0c83fd-2fc9-4f00-93f3-bd134f755e4b/adabana"
            let title = "Adabana"

            let userFolder  = "/home/akane/Downloads/Mangadex"
            let cacheFolder = selectCacheFolderFrom(userFolder)

            let requested = Set.ofSeq(seq { first .. last })
            let found     = ResizeArray<int>()
            let cache     = ResizeArray<Requests.MangadexRequest>()

            let mangaId = Uri(url).GetMangadexUuidSegment()

            let batch = 500
            let mutable iter: int          = 0
            let mutable offset: int        = 0
            let mutable count: option<int> = None

            while count.IsNone || iter * batch < count.Value do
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

                        if parsed && requested.Contains(chapter) then
                            found.Add(chapter)
                            cache.Add({
                                Title       = Some(title)
                                Url         = $"https://mangadex.org/chapter/{entry.ChapterId}"
                                WorkContext = Some(MangadexWorkContext(cacheFolder, title, chapterStr))
                            })

                    | None -> ()

                iter <- iter + 1
                offset <- iter * batch

            let remainder = Set.difference (requested) (Set.ofSeq found)
            printfn "%A" remainder

            // let userInput = {
            //     Requests = cache.ToArray()
            //     UserFolder = userFolder
            // }
            // do! handleUserInputAsync (userInput)
        }

    //[<EntryPoint>]
    //let main(args: array<string>): int =
    //    let input = {
    //        Requests = [|
    //            { EMPTY_REQUEST with Title = None; Url = "https://mangadex.org/chapter/e75693e8-9387-498d-8fc3-39ec612b8dbb" }
    //            { EMPTY_REQUEST with Title = None; Url = "https://mangadex.org/chapter/9f5d95dc-3cb8-44f9-a76f-399e0626e0cd" }
    //            { EMPTY_REQUEST with Title = None; Url = "https://mangadex.org/chapter/6f63aaec-387b-46d0-9ac4-a4f52f0505ef" }
    //            { EMPTY_REQUEST with Title = Some("Guilty Library"); Url = "https://mangadex.org/chapter/1856f8c7-8b84-42f0-9158-91205f0bfe2c" }
    //            { EMPTY_REQUEST with Title = Some("Qualia the Purple"); Url = "https://mangadex.org/chapter/f947b938-92ef-4098-ad45-9fdeb82c01d3" }
    //        |]
//
    //        UserFolder = "/home/akane/Downloads/Mangadex"
    //    }
//
    //    //handleUserInputAsync(input) |> Async.RunSynchronously
    //    findRangeOfChaptersAsync() |> Async.RunSynchronously
//
    //    0
