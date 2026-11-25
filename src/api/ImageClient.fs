namespace MangadexApi

open System.IO

module Image =
    type Association = {
        Remote: string
        Local: string
    }

    let private createImageAssociations(context: MangadexWorkContext) (imageInfo: MangadexChapterImagesResponse): array<Association> =
        let imageCount = imageInfo.Data.Length
        let quality    = nameof(imageInfo.Data).ToLower()

        Array.init (imageCount) (fun i -> {
            Remote = Path.Join(imageInfo.BaseUrl, quality, imageInfo.Hash, imageInfo.Data[i])
            Local  = Path.Join(context.CacheFolder, i.ToString())
        })

    let downloadImagesAsync(context: MangadexWorkContext) (imagesInfo: MangadexChapterImagesResponse): Async<array<Association>> =
        async {
            let assocArray = createImageAssociations (context) (imagesInfo)

            for assoc in assocArray do
                let! bytes = Http.sendGetRequestToByteArray(assoc.Remote)
                do! File.WriteAllBytesAsync(assoc.Local, bytes.Content) |> Async.AwaitTask

            return assocArray
        }
