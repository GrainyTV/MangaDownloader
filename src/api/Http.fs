namespace MangadexApi

open System
open System.Net
open System.Net.Http
open System.Net.Http.Headers
open System.Threading.Tasks
open System.Threading.RateLimiting
open Thoth.Json.Core
open Thoth.Json.System.Text.Json

type HttpResponse<'T> = {
    Headers: HttpResponseHeaders
    Content: 'T
}

[<AbstractClass;Sealed>]
type Http =
    [<Literal>]
    static let USER_AGENT = "MangaDownloader/1.0"

    [<Literal>]
    static let REFERER = "https://mangadex.org/"

    [<Literal>]
    static let ACCEPT_ANY = "*/*"

    static let httpClient = new HttpClient(
        Timeout=TimeSpan.FromSeconds(5L),
        DefaultRequestVersion=HttpVersion.Version30
    )

    //|
    //| [Rate Limiting Options]
    //| These are enforced by the MangaDex website. We have to respect them.
    //| More info: https://api.mangadex.org/docs/2-limitations/#general-rate-limit
    //|
    static let globalRatelimiter = new FixedWindowRateLimiter(
        FixedWindowRateLimiterOptions(
            AutoReplenishment=true,
            PermitLimit=5,
            Window=TimeSpan.FromSeconds(1L),
            QueueLimit=Int32.MaxValue,
            QueueProcessingOrder=QueueProcessingOrder.OldestFirst
        )
    )

    static let atHomeRatelimiter = new FixedWindowRateLimiter(
        FixedWindowRateLimiterOptions(
            AutoReplenishment=true,
            PermitLimit=40,
            Window=TimeSpan.FromMinutes(1L),
            QueueLimit=Int32.MaxValue,
            QueueProcessingOrder=QueueProcessingOrder.OldestFirst
        )
    )

    static do
        httpClient.DefaultRequestHeaders.Add("User-Agent", USER_AGENT)
        httpClient.DefaultRequestHeaders.Add("Referer", REFERER)
        httpClient.DefaultRequestHeaders.Add("Accept", ACCEPT_ANY)

    static member private respectRatelimitersAsync(request: HttpRequestMessage): Async<unit> =
        async {
            if request.RequestUri.AbsolutePath.StartsWith("/at-home") then
                use! lease = atHomeRatelimiter.AcquireAsync().AsTask() |> Async.AwaitTask
                ()

            if request.RequestUri.Host.Contains("api.mangadex.org") then
                use! lease = globalRatelimiter.AcquireAsync().AsTask() |> Async.AwaitTask
                ()
        }

    static member private sendGetRequestTo(url: string) (responseFormatCallback: HttpContent -> Task<'T>): Async<HttpResponse<'T>> =
        async {
            use request = new HttpRequestMessage(HttpMethod.Get, url)
            do! Http.respectRatelimitersAsync(request)

            use! response = httpClient.SendAsync(request) |> Async.AwaitTask
            response.EnsureSuccessStatusCode() |> ignore

            let! content = responseFormatCallback(response.Content) |> Async.AwaitTask

            return {
                Headers = response.Headers
                Content = content
            }
        }

    static member sendGetRequestToString(url: string): Async<HttpResponse<string>> =
        Http.sendGetRequestTo (url) (fun content -> content.ReadAsStringAsync())

    static member sendGetRequestToByteArray(url: string): Async<HttpResponse<array<byte>>> =
        Http.sendGetRequestTo (url) (fun content -> content.ReadAsByteArrayAsync())

    static member sendGetRequestToJson<'T>(url: string) (decoder: Decoder<'T>): Async<HttpResponse<'T>> =
        async {
            let! response = Http.sendGetRequestToString(url)
            printfn $"{response.Content}"

            return {
                Headers = response.Headers
                Content = Decode.unsafeFromString (decoder) (response.Content)
            }
        }

