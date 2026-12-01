# YouTube Downloader

A .NET console app that saves individual YouTube videos, batches, or playlists as MP4 video or MP3 audio.

## Quick start

1. Install the [.NET 11 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/11.0).
2. Install FFmpeg, add it to your `PATH`, and check the required encoders. [FFmpeg installation guide](docs/FFMPEG.md)
3. Create a Google Cloud project, enable **YouTube Data API v3**, create an API key, and add it to the local config. [YouTube Data API v3 setup guide](docs/YOUTUBE_API_SETUP.md)
4. From the repository root, start the console.

   ```sh
   dotnet run --project src/YTDownloader.Console
   ```

## Download flow

1. The app checks that FFmpeg runs and that `src/YTDownloader.Console/config.json` contains both required values. These checks run before the menu opens, even for a single video.
2. Choose a source from the menu.

   | Option | Input |
   | --- | --- |
   | `1` Single video | YouTube video URL or ID, inline JSON object, or a path to a [single-video JSON file](src/YTDownloader.Console/Examples/single-video.sample.json). |
   | `2` Batch | Inline JSON array or a path to a [batch JSON file](src/YTDownloader.Console/Examples/batch-videos.sample.json). |
   | `3` Playlist | YouTube playlist URL or playlist ID. The app uses YouTube Data API v3 to list the playlist's videos. |

3. Choose `mp3` or `mp4`. The app retrieves media streams with YoutubeExplode and uses FFmpeg when it needs to convert or combine streams.
4. Find completed files in `src/YTDownloader.Console/Output/Videos`. Filenames use the cleaned-up title. If a name already exists, the app adds a number such as `-2`. The app returns to the menu after the request. Choose `0` to exit.

For JSON input, each object needs a `VideoId` (a YouTube URL or ID) and can include a `Title`. Paste inline JSON on one line or use a file for multiline JSON. This example is an array for option `2`.

```json
[{"VideoId":"dQw4w9WgXcQ","Title":"Example video"}]
```

## Documentation

- [FFmpeg installation](docs/FFMPEG.md) covers Windows, macOS, Linux, PATH, and encoder checks.
- [YouTube Data API v3 setup](docs/YOUTUBE_API_SETUP.md) covers Google Cloud project creation, API enablement, key creation and restrictions, and local configuration.
- [Technical documentation](docs/TECHNICAL.md) covers the project layout, execution flow, stream selection, and build and test commands.
