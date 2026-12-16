namespace MangadexApi

open PdfSharp
open PdfSharp.Pdf
open PdfSharp.Drawing
open SkiaSharp
open System
open System.IO

module Pdf =
    let loadImageWithSkiaFallback(path: string): XImage =
        try
            XImage.FromFile(path)
        with
        | :? InvalidOperationException ->
            // We may encounter this due to an unsupported format
            // e.g. the image uses WEBP which PDFSharp does not support
            // ---
            use unsupportedImage = SKBitmap.Decode(path)
            use memoryStream     = new MemoryStream()

            unsupportedImage.Encode(memoryStream, SKEncodedImageFormat.Png, 100) |> ignore
            XImage.FromStream(memoryStream)

    let createFinalPdfAsync(context: MangadexWorkContext) (images: array<Image.Association>): Async<unit> =
        async {
            let pageCount = images.Length

            use pdf = new PdfDocument()
            pdf.AddPages(pageCount)

            for i in 0 .. pageCount - 1 do
                use image = loadImageWithSkiaFallback(images[i].Local)

                let page = pdf.Pages[i]
                page.Width <- XUnit.FromPoint(image.PointWidth)
                page.Height <- XUnit.FromPoint(image.PointHeight)

                let gfx = XGraphics.FromPdfPage(page)
                gfx.DrawImage(image, 0, 0)

            do! pdf.SaveAsync(context.PublishArtifact) |> Async.AwaitTask
        }
