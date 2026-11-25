namespace MangadexApi

open ImageMagick
open PdfSharp
open PdfSharp.Pdf
open PdfSharp.Drawing
open System
open System.IO

module Pdf =
    let loadImageWithMagickFallback(path: string): Async<XImage> =
        async {
            try
                return XImage.FromFile(path)
            with
            | :? InvalidOperationException ->
                // We may encounter this due to an unsupported format
                // e.g. the image uses WEBP which PDFSharp does not support
                // ---
                use magickImage = new MagickImage(path)
                magickImage.Format <- MagickFormat.Png24

                use memoryStream = new MemoryStream()
                do! magickImage.WriteAsync(memoryStream) |> Async.AwaitTask

                return XImage.FromStream(memoryStream)
        }

    let createFinalPdfAsync(context: MangadexWorkContext) (images: array<Image.Association>): Async<unit> =
        async {
            let pageCount = images.Length

            use pdf = new PdfDocument()
            pdf.AddPages(pageCount)

            for i in 0 .. pageCount - 1 do
                use! image = loadImageWithMagickFallback(images[i].Local)

                let page = pdf.Pages[i]
                page.Width <- XUnit.FromPoint(image.PointWidth)
                page.Height <- XUnit.FromPoint(image.PointHeight)

                let gfx = XGraphics.FromPdfPage(page)
                gfx.DrawImage(image, 0, 0)

            do! pdf.SaveAsync(context.PublishArtifact) |> Async.AwaitTask
        }
