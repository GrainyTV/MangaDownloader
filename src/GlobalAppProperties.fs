namespace MangaDownloader

open Avalonia
open Avalonia.Markup.Xaml

// This is just the glue code to associate our XAML resources and styles with an Avalonia.Application instance.
// ---
type GlobalAppProperties() as self =
    inherit Application()

    do
        AvaloniaXamlLoader.Load(self)
