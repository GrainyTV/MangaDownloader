# Manga Downloader
Blazingly fast and easy to use GUI manga downloader application for the [MangaDex](https://mangadex.org) website, using their own [API](https://api.mangadex.org) and F# language with dotnet 10.

![Dark Theme](docs/MangaDownloader_wXlH8btLWE.png)
![Light Theme](docs/MangaDownloader_76KYB2q7lU.png)

## Building from Source
The application is provided as a bulky single file dynamic executable. The project contains a custom target to build for all platforms at once. The following command compiles all the executables and places them inside the `out/publish` folder.
```
dotnet msbuild -target:PublishAll
```
Or you can also build only for a single platform which takes less time. The currently supported RIDs are: `linux-x64`, `linux-musl-x64`, `win-x64` and `osx-x64`.
```
dotnet publish -c Release -r <RID>
```

## Context
Originally, I made this application to entertain myself during boring classes, but I figured it might be useful for others as well. The core idea is to create locally available PDF files that you can read with your preferred choice of application on pretty much any device without even needing an internet connection. This approach also has the added benefit of preserving the content in case it is removed from the website in a DMCA takedown.
