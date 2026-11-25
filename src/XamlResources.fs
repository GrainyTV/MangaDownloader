namespace MangaDownloader

open Avalonia
open Avalonia.Controls
open Avalonia.Markup.Xaml
open Avalonia.Styling
open System

module Resources =
    [<Literal>]
    let private CSS_RESOURCE_ASSEMBLY = "avares://MangaDownloader/src/css"

    let private loadXamlFromAssembly(resource: string): obj =
        AvaloniaXamlLoader.Load(Uri($"{CSS_RESOURCE_ASSEMBLY}/{resource}.axaml"))

    let registerDictionary (resource: string) (app: Application): unit =
        let xaml = loadXamlFromAssembly(resource)
        app.Resources.MergedDictionaries.Add(xaml :?> ResourceDictionary)

    let registerTheme (theme: ThemeVariant * string) (app: Application): unit =
        let (variant, resource) = theme
        let xaml = loadXamlFromAssembly(resource)
        app.Resources.ThemeDictionaries.Add(variant, xaml :?> ResourceDictionary)

    let registerStyles (resource: string) (app: Application): unit =
        let xaml = loadXamlFromAssembly(resource)
        app.Styles.AddRange(xaml :?> Styles)
