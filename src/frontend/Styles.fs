module Styles

open Avalonia
open Avalonia.Controls
open Avalonia.Layout
open Avalonia.Media
open Avalonia.Styling
open Avalonia.Themes.Simple
open ObjectInitHelper
//open Fonts
open System
open Widgets

let private Resources = Application.Current.Resources

[<Literal>]
let private THEME_COLOR = 0xff152238

[<Literal>]
let OFF_WHITE = 0xfff2f0ef

[<Literal>]
let LIGHT_BLUE = 0xff384b69

[<Literal>]
let LIGHT_BLUE2 = 0xe6384b69

module LightTheme =
    let Flax = Color.from 0xffe6d17c

module DarkTheme =
    let FederalBlue = Color.from 0xff201256
    let RussianViolet = Color.from 0xff3d2e58
    let Lavender = Color.from 0xffe4ebfe

module Static =
    let private textBlock = Style(fun elem -> elem.OfType<TextBlock>())
    textBlock.AddRange [|
        //TextBlock.FontFamilyProperty, FontFamily Fonts.SYNE_SANS
        TextBlock.FontWeightProperty, FontWeight.ExtraBold
        TextBlock.ForegroundProperty, Color.from Colors.White
        TextBlock.FontSizeProperty, 20.0
        TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center
        TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center
        TextBlock.TextWrappingProperty, TextWrapping.Wrap
    |]

    let private button = Style(fun elem -> elem.OfType<Button>())
    button.AddRange [|
        Button.BorderThicknessProperty, Thickness(0)
        Button.BackgroundProperty, Color.from(THEME_COLOR)
        Button.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch
        Button.VerticalContentAlignmentProperty, VerticalAlignment.Stretch
    |]

    let private watermark = Style(fun elem -> Selectors.Name(elem, "watermark"))
    watermark.AddRange [|
        TextBlock.ForegroundProperty, Color.from Colors.Gray
        TextBlock.BackgroundProperty, Color.from Colors.Green
    |]

    let private textBox = Style(fun elem -> elem.OfType<TextBox>())
    textBox.AddRange [|
        // TODO ...
    |]

    let all = [|
        textBlock
        button
        watermark
    |]

module Dynamic =
    let private bindResource<'T when 'T :> AvaloniaObject>
        (target: 'T)
        (property: AvaloniaProperty)
        (resourceKey: string) : Unit = AppScope.DYNAMIC_BINDINGS.Add(target.Bind(property, Resources.GetResourceObservable resourceKey))

    let apply (control: Control) : Unit =
        match control with
        | :? Grid as grid when grid.Name = "appBar" -> bindResource (grid) (Grid.BackgroundProperty) ("mainThemeColor")
        | :? Image as img -> bindResource (img) (Image.SourceProperty) ("backgroundImage")
        | _ -> ()

let lightThemeResources() : ResourceDictionary =
    let resources = ResourceDictionary()
    resources.Add("mainThemeColor", LightTheme.Flax)
    resources.Add("backgroundImage", AppScope.BACKGROUND_LIGHTTHEME)
    resources

let darkThemeResources() : ResourceDictionary =
    let resources = ResourceDictionary()
    resources.Add("mainThemeColor", DarkTheme.FederalBlue)
    resources.Add("backgroundImage", AppScope.BACKGROUND_DARKTHEME)
    resources

let private isLightTheme(): Boolean = Application.Current.ActualThemeVariant = ThemeVariant.Light

let changeTheme(): Unit =
    if isLightTheme() then
        Application.Current.RequestedThemeVariant <- ThemeVariant.Dark

    else
        Application.Current.RequestedThemeVariant <- ThemeVariant.Light

type ExtendedSimpleTheme() as self =
    inherit SimpleTheme()

    do
        Static.all |> Seq.iter (fun style -> self.Add style)

(* 

*)
