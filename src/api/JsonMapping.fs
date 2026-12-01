namespace MangadexApi

open System
open Thoth.Json.Core

//| Get relevant descriptor attributes with a given manga ID
//| Documentation: https://api.mangadex.org/docs/redoc.html#tag/Manga/operation/get-manga-id
//| ---
type MangadexMangaInfoResponse = {
    LocalizedTitles: Map<string, string>
}

type MangadexChapterInfoRelationship =
| Manga of MangadexMangaInfoResponse //LocalizedTitles: Map<string, string>
| MangaNotExpanded
| ScanlationGroup of Name: string
| UserNotExpanded

//| Get associated image files from a given chapter ID
//| Documentation: https://api.mangadex.org/docs/redoc.html#tag/AtHome/operation/get-at-home-server-chapterId
//| ---
type MangadexChapterImagesResponse = {
    BaseUrl: string
    Hash: string
    Data: array<string>
}

//| Get available info from a given chapter ID
//| Documentation: https://api.mangadex.org/docs/redoc.html#tag/Chapter/operation/get-chapter-id
//| ---
type MangadexChapterInfoResponse = {
    ChapterId: string
    Chapter: option<string>
    ExternalUrl: option<string>
    IsUnavailable: bool
    TranslatedLanguage: string
    Relationships: array<MangadexChapterInfoRelationship>
}

//| Get a batch of chapter entries associated with a given manga ID
//| Documentation: https://api.mangadex.org/docs/redoc.html#tag/Manga/operation/get-manga-id-feed
//| ---
type MangadexFeedInfoResponse = {
    TotalFeedEntryCount: int
    Entries: array<MangadexChapterInfoResponse>
}

module Decoders =
    let private mangadexMangaInfoAttributes: Decoder<MangadexMangaInfoResponse> = Decode.object(
        fun (get: Decode.IGetters) ->
            let originalTitle    = get.Required.Field "title" (Decode.keyValuePairs Decode.string)
            let translatedTitles = get.Required.Field "altTitles" (Decode.array (Decode.keyValuePairs Decode.string))

            let combined = Array.append [| originalTitle |] (translatedTitles)

            { LocalizedTitles = combined.AccumulateIntoSingleMap() }
    )

    let private mangadexRelationships: Decoder<MangadexChapterInfoRelationship> = Decode.object(
        fun (get: Decode.IGetters) ->
            let variant = get.Required.Field "type" (Decode.string)

            match variant with
            | "manga" ->
                let mangaInfoOpt = get.Optional.Field ("attributes") (mangadexMangaInfoAttributes)

                match mangaInfoOpt with
                | Some info -> Manga(info)
                | None      -> MangaNotExpanded
            | "scanlation_group" ->
                let name = get.Required.At ["attributes"; "name"] (Decode.string)
                ScanlationGroup(Name=name)
            | "user" ->
                UserNotExpanded
            | _ ->
                raise (InvalidOperationException($"Matched unknown relationship type `{variant}` in JsonMapping.fs:mangadexRelationships(...)"))
    )

    let private mangadexChapterInfo: Decoder<MangadexChapterInfoResponse> = Decode.object(
        fun (get: Decode.IGetters) -> {
            ChapterId          = get.Required.Field "id" (Decode.string)
            Chapter            = get.Optional.At ["attributes"; "chapter"] (Decode.string)
            ExternalUrl        = get.Optional.At ["attributes"; "externalUrl"] (Decode.string)
            IsUnavailable      = get.Required.At ["attributes"; "isUnavailable"] (Decode.bool)
            TranslatedLanguage = get.Required.At ["attributes"; "translatedLanguage"] (Decode.string)
            Relationships      = get.Required.Field "relationships" (Decode.array mangadexRelationships)
    })

    let mangadexChapterImages: Decoder<MangadexChapterImagesResponse> = Decode.object(
        fun (get: Decode.IGetters) -> {
            BaseUrl = get.Required.Field "baseUrl" (Decode.string)
            Hash    = get.Required.At ["chapter"; "hash"] (Decode.string)
            Data    = get.Required.At ["chapter"; "data"] (Decode.array Decode.string)
    })

    let mangadexChapterInfoSingle: Decoder<MangadexChapterInfoResponse> = Decode.object(
        fun (get: Decode.IGetters) -> get.Required.Field "data" (mangadexChapterInfo)
    )

    //let mangadexChapterInfoMultiple: Decoder<array<MangadexChapterInfoResponse>> = Decode.object(
    //    fun (get: Decode.IGetters) ->
    //        get.Required.Field "data" (Decode.array mangadexChapterInfo)
    //)

    let mangadexFeedInfo: Decoder<MangadexFeedInfoResponse> = Decode.object(
        fun (get: Decode.IGetters) -> {
            TotalFeedEntryCount = get.Required.Field "total" (Decode.int)
            Entries             = get.Required.Field "data" (Decode.array mangadexChapterInfo) //get.Required.Raw (mangadexChapterInfoMultiple)
    })

    let mangadexMangaInfo: Decoder<MangadexMangaInfoResponse> = Decode.object(
        fun (get: Decode.IGetters) -> get.Required.At ["data"; "attributes"] (mangadexMangaInfoAttributes)
    )
