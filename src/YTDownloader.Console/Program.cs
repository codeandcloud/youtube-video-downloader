using System.Text.Json;
using Google;
using YoutubeExplode.Playlists;
using YTDownloader.Application;
using YTDownloader.Infrastructure.Configuration;
using YTDownloader.Infrastructure.Services;

var basePath = AppContext.BaseDirectory.Split($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", 2)[0];
var configPath = Path.Combine(basePath, "config.json");
var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

Console.WriteLine("YouTube Downloader");
Console.WriteLine();
Console.WriteLine("Prerequisites");

var ffmpegAvailable = await FFmpeg.IsAvailableAsync();
Console.WriteLine($"  FFmpeg on PATH [{(ffmpegAvailable ? "OK" : "missing or unable to run")}]");

YouTubeOptions? options = null;
try
{
    options = JsonSerializer.Deserialize<YouTubeOptions>(File.ReadAllText(configPath), jsonOptions);
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
{
    // Report the config status without echoing its contents.
}

var hasApiKey = IsConfigured(options?.YouTubeApiKey);
var hasProjectName = IsConfigured(options?.YouTubeApplicationName);
Console.WriteLine($"  YouTube API key (YouTubeApiKey) [{(hasApiKey ? "OK" : "missing")}]");
Console.WriteLine($"  Google project name (YouTubeApplicationName) [{(hasProjectName ? "OK" : "missing")}]");

if (!ffmpegAvailable || options is null || !hasApiKey || !hasProjectName)
{
    if (!ffmpegAvailable)
    {
        Console.WriteLine("Install FFmpeg and add it to PATH.");
    }

    if (options is null || !hasApiKey || !hasProjectName)
    {
        Console.WriteLine($"Set both values in {configPath}. Use config.json.example as a template.");
    }

    return 1;
}

var downloadVideos = new DownloadVideos(new YouTubeVideoDownloaderService());
var playlistFetcher = new YouTubeVideoListFetcherService(options);
var outputDirectory = Path.Combine(basePath, "Output", "Videos");

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1. Download a video or audio");
    Console.WriteLine("2. Download multiple videos or audios");
    Console.WriteLine("3. Download a playlist");
    Console.WriteLine("0. Exit");

    var choice = Prompt("Choose an option");
    if (choice is null or "0")
    {
        return 0;
    }

    var (inputPrompt, jsonExample) = choice switch
    {
        "1" => (
            "Enter a video URL, ID, JSON object, or .json file path",
            """{"VideoId":"dQw4w9WgXcQ","Title":"Example video"}"""),
        "2" => (
            "Enter a JSON array or .json file path",
            """[{"VideoId":"dQw4w9WgXcQ","Title":"Example video"},{"VideoId":"https://www.youtube.com/watch?v=aqz-KE-bpKQ"}]"""),
        "3" => ("Enter a playlist URL or ID", null),
        _ => (null, null)
    };
    if (inputPrompt is null)
    {
        Console.WriteLine("Choose 0, 1, 2, or 3.");
        continue;
    }

    if (jsonExample is not null)
    {
        Console.WriteLine("Example JSON");
        Console.WriteLine(jsonExample);
    }

    var input = Prompt(inputPrompt);
    if (input is null)
    {
        return 0;
    }

    try
    {
        var playlistId = choice == "3"
            ? PlaylistId.TryParse(input)?.Value ?? throw new FormatException("Enter a valid YouTube playlist URL or ID.")
            : null;
        var videos = playlistId is null ? VideoInput.Parse(input, batch: choice == "2", jsonOptions) : null;

        var format = ReadFormat();
        if (format is null)
        {
            return 0;
        }

        videos ??= await playlistFetcher.GetPlaylistVideosMeta(playlistId!);
        if (videos.Count == 0)
        {
            Console.WriteLine("The playlist contains no videos.");
            continue;
        }

        Directory.CreateDirectory(outputDirectory);
        Console.WriteLine($"Saving to {outputDirectory}");
        await downloadVideos.ExecuteAsync(videos, outputDirectory, format.Value);
    }
    catch (GoogleApiException ex)
    {
        Console.WriteLine($"YouTube could not load the playlist (HTTP {(int)ex.HttpStatusCode}).");
    }
    catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException)
    {
        Console.WriteLine(ex.Message);
    }
}

static bool IsConfigured(string? value) =>
    !string.IsNullOrWhiteSpace(value) &&
    !value.TrimStart().StartsWith("ADD YOUR GOOGLE YOUTUBE DATA V3 ", StringComparison.OrdinalIgnoreCase);

static string? Prompt(string message)
{
    Console.Write($"{message}: ");
    return Console.ReadLine()?.Trim();
}

static DownloadFormat? ReadFormat()
{
    while (true)
    {
        switch (Prompt("Download format (mp3 or mp4)")?.ToLowerInvariant())
        {
            case "mp3": return DownloadFormat.Mp3;
            case "mp4": return DownloadFormat.Mp4;
            case null: return null;
            default:
                Console.WriteLine("Enter mp3 or mp4.");
                break;
        }
    }
}
