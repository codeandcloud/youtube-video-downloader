# Technical documentation

[Back to the README](../README.md)

## Project layout

| Project | Responsibility |
| --- | --- |
| [YTDownloader.Console](../src/YTDownloader.Console) | Checks prerequisites, reads menu input, constructs the services used by the CLI, and renders colored output and download progress with [Spectre.Console](https://spectreconsole.net/). |
| [YTDownloader.Application](../src/YTDownloader.Application) | Defines the download formats and service interfaces. `DownloadVideos` runs the download workflow. |
| [YTDownloader.Domain](../src/YTDownloader.Domain) | Defines `VideoDetails`, the shared video metadata record. |
| [YTDownloader.Infrastructure](../src/YTDownloader.Infrastructure) | Implements YouTube playlist lookup, media downloads, FFmpeg execution, and JSON file utilities. |

The console references all three production libraries. Application references Domain. Infrastructure references both libraries and implements the Application interfaces. The [solution](../YouTubeDownloader.slnx) includes the production projects and three xUnit projects. [Directory.Build.props](../Directory.Build.props) sets the shared `net11.0` target, and [Directory.Packages.props](../Directory.Packages.props) manages NuGet package versions.

## Execution flow

1. [Program.cs](../src/YTDownloader.Console/Program.cs) resolves the base directory from `AppContext.BaseDirectory`, using the path before the `bin` segment for a normal `dotnet run`. It runs `ffmpeg -version` and reads `config.json` from that base directory. If FFmpeg fails or either config field is missing, blank, or still set to the sample placeholder, startup exits with code `1`. The startup checks verify that FFmpeg launches and that config values are present. Encoder availability and key permissions are checked when the corresponding operation runs. [FFmpeg installation](FFMPEG.md) · [YouTube API setup](YOUTUBE_API_SETUP.md)
2. For options `1` and `2`, [VideoInput.cs](../src/YTDownloader.Console/VideoInput.cs) parses the input. It reads JSON property names case-insensitively, normalizes video URLs or IDs to IDs with YoutubeExplode, and validates all entries before starting a batch. Relative input file paths resolve from the process's working directory.
3. For option `3`, the console parses the playlist URL or ID, prompts for the format and file name style, then calls [YouTubeVideoListFetcherService](../src/YTDownloader.Infrastructure/Services/YouTubeVideoListFetcherService.cs). The service requests `playlistItems.list` with `part=snippet`, follows page tokens, and requests up to 50 items per page. It skips entries without a video ID and maps the rest to `VideoDetails` in playlist order. The console reports Google API failures with their HTTP status and returns to the menu. [YouTube playlistItems.list reference](https://developers.google.com/youtube/v3/docs/playlistItems/list)
4. The console creates `Output/Videos` under the base directory. [DownloadVideos](../src/YTDownloader.Application/DownloadVideos.cs) awaits each item in order, using the chosen format and file name style for every item in the request. The downloader reports start, bytes received out of the item's total (both streams when it downloads video and audio separately), FFmpeg conversion, completion with the saved file's size, and failure through `IDownloadReporter`. [ConsoleDownloadReporter](../src/YTDownloader.Console/ConsoleDownloadReporter.cs) runs one Spectre.Console live display per item, cleared when the item ends, and then prints that item's result line, so results reach the scrollback as each item finishes rather than at the end of the request. After a request with several items, it prints the totals, any failures, and the output directory. [YouTubeVideoDownloaderService](../src/YTDownloader.Infrastructure/Services/YouTubeVideoDownloaderService.cs) retrieves each stream manifest with YoutubeExplode. The console's YouTube Data API key is used for playlist metadata requests.

## Stream selection and output

| Format | Behavior |
| --- | --- |
| MP3 | Selects the highest-bitrate audio-only stream when available, falling back to the highest-bitrate combined stream. FFmpeg extracts the first audio track and encodes MP3 with `libmp3lame`. |
| MP4 | Downloads the highest-quality combined MP4 stream when available. Otherwise, it selects separate video and audio streams, preferring MP4 video. FFmpeg copies the video stream from an MP4 source or encodes it with `libx264` from another container, encodes audio as AAC, and enables fast start. |

The downloader stages each item in a unique `.download-*` directory under `Output/Videos`. It formats the supplied title in the chosen style, keeping only the first four words: Title Case splits on whitespace and Windows-invalid filename characters, drops tokens without a letter or digit, joins the words with single spaces and capitalizes all-lowercase words; snake_case slugifies to lowercase `a-z0-9` words joined by `_`, up to 45 characters. If that produces an empty stem, it fetches the YouTube title and formats it the same way. If the YouTube title also produces an empty stem, the downloader uses `video`. On success it moves the completed file to `<cleaned-title>.<ext>` and adds a number such as `-2` if that name is taken. The concrete downloader reports per-item failures so subsequent items can proceed, and it attempts to remove staging files after each item.

## Build and test

Run these commands from the repository root with the .NET 11 SDK.

```sh
dotnet build YouTubeDownloader.slnx
dotnet test YouTubeDownloader.slnx
dotnet run --project src/YTDownloader.Console
```

The [application tests](../tests/YTDownloader.Application.Tests) use a substitute downloader to check order, format and file name style forwarding, reporter forwarding, empty input, and exception propagation. The [infrastructure tests](../tests/YTDownloader.Infrastructure.Tests) check title casing, file name styles, filename formatting, stream-to-item byte progress, and local JSON file operations. The [console tests](../tests/YTDownloader.Console.Tests) check that each result prints before the next item starts, the batch summary, and size and duration formatting; they use a non-interactive console, so the live display itself is not covered. These tests run without YouTube credentials or FFmpeg.
