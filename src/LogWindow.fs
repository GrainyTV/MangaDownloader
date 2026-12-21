namespace MangaDownloader

open Avalonia.Controls
open Avalonia.Markup.Xaml

type LogWindowViewModel() =
    let logs = RefreshProperty<string>(MangadexApi.ReportBack.Text)

    do
        MangadexApi.ReportBack.LogsUpdated.Add(fun updated -> logs.Property <- updated)

    member self.Logs = logs

type LogWindow() as self =
    inherit Window()

    do
        AvaloniaXamlLoader.Load(self)
        self.DataContext <- LogWindowViewModel()
