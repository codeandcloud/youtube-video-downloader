# YouTube Downloader App

## YouTube Data API credentials

The channel and playlist metadata fetcher reads its API key from **.NET User Secrets** rather than `config.json`.

The project already has a `UserSecretsId` and references `Microsoft.Extensions.Configuration.UserSecrets`. No package changes are required for this setup.

On Windows, open **Manage User Secrets** from the `YouTubeVideoDownloader` project in Visual Studio, or edit the local file at:

```text
%APPDATA%\Microsoft\UserSecrets\62ced4b8-c71d-4f9e-a9a1-83f18b1a17f2\secrets.json
```

The local `secrets.json` should contain:

```json
{
  "YouTubeApiKey": "YOUR_GOOGLE_YOUTUBE_DATA_API_V3_KEY",
  "YouTubeApplicationName": "YouTubeVideoDownloader"
}
```

The file resides outside this repository and must **never** be committed. The repository also ignores files named `secrets.json` as a safety measure.

The API key is used only when fetching channel or playlist metadata via YouTube Data API v3. Video downloads use YoutubeExplode separately.
