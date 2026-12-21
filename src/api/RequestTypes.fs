namespace MangadexApi

open System
open System.IO

module Requests =
    type ReportBackToUi = {
        Progress: Event<float>
        Finished: Event<bool>
    }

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
        UserFolder: Uri
        Report: ReportBackToUi
    }

    type MangadexQueryInput = {
        ChapterRange: seq<int>
        Title: option<string>
        Url: string
        UserFolder: Uri
        Report: ReportBackToUi
    }
