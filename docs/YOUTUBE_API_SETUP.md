# Set up YouTube Data API v3

[Back to the README](../README.md)

The downloader uses a standard API key to request public playlist metadata. It retrieves video and audio streams separately through YoutubeExplode. The console requires both configuration values before opening the menu. [YouTube Data API authorization guide](https://developers.google.com/youtube/data/guides/authentication)

## Create a project and enable the API

1. Sign in with your Google account. In the project picker, choose **New Project**, give it a name such as `YouTube Downloader`, and select **Create**. You can also select an existing project. [Google Cloud Console](https://console.cloud.google.com/)
2. Select that project. Open **APIs & Services → Library**, search for **YouTube Data API v3**, then select **Enable**. [YouTube Data API v3 in the API Library](https://console.cloud.google.com/apis/library/youtube.googleapis.com)

## Create and restrict the API key

1. In the same project, open **APIs & Services → Credentials**. Select **Create credentials → API key**. [Google Cloud Credentials](https://console.cloud.google.com/apis/credentials)
2. Under **API restrictions**, choose **Restrict key** and select **YouTube Data API v3**. If the console displays the key first, open the key's settings to apply and save the restriction.
3. For a machine with a fixed public outbound IP address, you can also use the **IP addresses** application restriction. For a local console app on a changing IP address, use **None** under **Application restrictions** and keep the **YouTube Data API v3** restriction in place. [Google Cloud API key restrictions](https://docs.cloud.google.com/docs/authentication/api-keys#api_key_restrictions)
4. Select **Create** to finish creating the key. If you edited an existing key, select **Save**. Copy the key value and keep it private. [Google Cloud API key best practices](https://docs.cloud.google.com/docs/authentication/api-keys-best-practices)

## Configure the downloader

1. From the repository root, copy the [config template](../src/YTDownloader.Console/config.json.example) to `src/YTDownloader.Console/config.json` if you do not already have a local config file.

   ```powershell
   Copy-Item src/YTDownloader.Console/config.json.example src/YTDownloader.Console/config.json
   ```

   On macOS or Linux, use `cp src/YTDownloader.Console/config.json.example src/YTDownloader.Console/config.json`.

2. Edit the new file and replace both sample values. Use the API key value for `YouTubeApiKey` and your Google Cloud project's display name for `YouTubeApplicationName`, which the app passes to the Google API client as its application name.

   ```json
   {
     "YouTubeApiKey": "paste-your-api-key-here",
     "YouTubeApplicationName": "YouTube Downloader"
   }
   ```

   Git ignores `config.json`. Keep the key in that local file.

3. Run `dotnet run --project src/YTDownloader.Console`. After installing FFmpeg, both config lines should show `OK`. To verify that Google accepts the key, choose option `3`, enter a public playlist URL or ID, and select a format. A successful lookup starts the download.

## Troubleshoot playlist lookup

- If startup reports a missing config value, check the printed config path, JSON syntax, and both values.
- If the lookup returns HTTP `403`, check that **YouTube Data API v3** is enabled in the project that owns the key, that the key's restrictions allow the request, and that the project has available quota. [YouTube Data API errors](https://developers.google.com/youtube/v3/docs/errors) · [Google Cloud Quotas](https://console.cloud.google.com/apis/api/youtube.googleapis.com/quotas)
- If the playlist cannot be found or accessed, check the playlist ID and confirm that the playlist is publicly accessible. The app uses an API key for this request. [YouTube playlistItems.list errors](https://developers.google.com/youtube/data/reference/rest/v3/playlistItems/list#errors)
