# YouTube Downloader

A .NET console application for downloading individual YouTube videos, batches,
or playlists as MP4 video or MP3 audio.

## Quick Start

### Prerequisites

1. Install the [.NET 11 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/11.0).
2. Install FFmpeg and ensure it is available in `PATH`. Also verify that the
   required encoders are installed:
   [FFmpeg installation guide](docs/FFMPEG.md).
3. Create a Google Cloud project, enable **YouTube Data API v3**, create an API
   key, and add it to the local configuration:
   [YouTube API setup guide](docs/YOUTUBE_API_SETUP.md).

### Run the Application

From the repository root, run:

```sh
dotnet run --project src/YTDownloader.Console
```

## How It Works

Before the menu opens, the application verifies that:

- FFmpeg is installed and accessible.
- `src/YTDownloader.Console/config.json` contains both required configuration values.

These checks also run when downloading a single video.

### 1. Choose a Source

The main menu displays a default option. Press <kbd>Enter</kbd> to accept the
default, or enter another option.

| Option | Source | Accepted input |
|:------:|--------|----------------|
| `1` | Single video | YouTube URL or ID, inline JSON object, or a [single-video JSON file](src/YTDownloader.Console/Examples/single-video.sample.json) |
| `2` | Batch | Inline JSON array or a [batch JSON file](src/YTDownloader.Console/Examples/batch-videos.sample.json) |
| `3` | Playlist | YouTube playlist URL or playlist ID. The app uses YouTube Data API v3 to retrieve the playlist videos. |

The main menu defaults to **`3` — Playlist**.

### 2. Choose a Format

| Option | Format |
|:------:|--------|
| `1` | MP3 |
| `2` | MP4 (default) |

### 3. Choose a File Name Style

| Option | Style | Example |
|:------:|-------|---------|
| `1` | `snake_case` | `me_at_the_zoo.mp3` |
| `2` | Title Case (default) | `Me At The Zoo.mp4` |

Both styles use no more than the first four words. For example:

```text
Raja Raja Chozhan | HD Video Song | 5.1 Audio
```

becomes:

```text
Raja Raja Chozhan HD.mp4
```

Naming behavior:

- Title Case capitalizes lowercase words, preserves words that already contain
  a capital (such as `iPhone`), removes divider tokens such as `|` and `-`, and
  keeps other punctuation and non-Latin text.
- `snake_case` keeps only `a-z` and `0-9` and limits names to 45 characters.
- Windows-prohibited filename characters are removed.
- If a file name already exists, the app appends a number, such as `-2`.

## Download Output

While downloading, the console shows:

- The video's position in the request, such as `5 of 12`.
- A progress bar.
- Downloaded size.
- Download speed.
- Estimated time remaining.
- The active FFmpeg step, such as merging or converting streams.

After each file is processed, the console reports the output size and elapsed
time, or the reason it failed. After a batch or playlist finishes, the app shows
a summary and repeats any failures.

Completed files are saved in:

```text
src/YTDownloader.Console/Output/Videos
```

The app uses the JSON `Title` when provided; otherwise, it uses the YouTube
video title. After the request finishes, the app returns to the menu. Choose
`0` to exit.

## JSON Input

Each object requires a `VideoId` containing a YouTube URL or ID. The optional
`Title` field overrides the filename title.

For a batch, provide a JSON array. Inline JSON can use a single line, while a
JSON file is recommended for a multiline object or list.

```json
[
  {
    "VideoId": "dQw4w9WgXcQ",
    "Title": "Example video"
  }
]
```

## Documentation

- [FFmpeg installation](docs/FFMPEG.md) covers Windows, macOS, Linux, `PATH`,
  and encoder checks.
- [YouTube Data API v3 setup](docs/YOUTUBE_API_SETUP.md) covers Google Cloud
  project creation, API enablement, API key creation and restrictions, and local
  configuration.
- [Technical documentation](docs/TECHNICAL.md) covers the project layout,
  execution flow, stream selection, and build and test commands.
