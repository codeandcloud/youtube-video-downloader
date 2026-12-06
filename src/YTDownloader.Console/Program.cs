using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Google;
using Spectre.Console;
using YoutubeExplode.Playlists;
using YTDownloader.Application;
using YTDownloader.Infrastructure.Configuration;
using YTDownloader.Infrastructure.Services;

// Legacy Windows code pages cannot draw the progress bar or the ✓/✗ markers.
Console.OutputEncoding = Encoding.UTF8;

var basePath = AppContext.BaseDirectory.Split($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", 2)[0];
var configPath = Path.Combine(basePath, "config.json");
var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

AnsiConsole.MarkupLine("[bold cyan]YouTube Downloader[/]");
AnsiConsole.WriteLine();
AnsiConsole.MarkupLine("[bold yellow]Prerequisites[/]");

var ffmpegAvailable = await FFmpeg.IsAvailableAsync();
WriteStatus("FFmpeg on PATH", ffmpegAvailable, "missing or unable to run");

YouTubeOptions? options = null;
try
{
    options = JsonSerializer.Deserialize<YouTubeOptions>(File.ReadAllText(configPath), jsonOptions);
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
{
    // Report the config status without echoing its contents.
}

var hasApiKey = ConfigurationValue.IsConfigured(options?.YouTubeApiKey);
var hasProjectName = ConfigurationValue.IsConfigured(options?.YouTubeApplicationName);
WriteStatus("YouTube API key (YouTubeApiKey)", hasApiKey, "missing");
WriteStatus("Google project name (YouTubeApplicationName)", hasProjectName, "missing");

if (!ffmpegAvailable || options is null || !hasApiKey || !hasProjectName)
{
    if (!ffmpegAvailable)
    {
        AnsiConsole.MarkupLine("[red]Install FFmpeg and add it to PATH.[/]");
    }

    if (options is null || !hasApiKey || !hasProjectName)
    {
        AnsiConsole.MarkupLineInterpolated($"[red]Set both values in {configPath}. Use config.json.example as a template.[/]");
    }

    return 1;
}

var downloadVideos = new DownloadVideos(new YouTubeVideoDownloaderService());
var playlistFetcher = new YouTubeVideoListFetcherService(options);
var outputDirectory = Path.Combine(basePath, "Output", "Videos");

while (true)
{
    var choice = ConsoleInput.ReadMainMenu();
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
        _ => throw new UnreachableException($"Unexpected menu choice {choice}.")
    };

    if (jsonExample is not null)
    {
        AnsiConsole.MarkupLine("[grey]Example JSON[/]");
        AnsiConsole.WriteLine(jsonExample);
    }

    var input = ConsoleInput.Prompt(inputPrompt);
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

        var format = ConsoleInput.ReadFormat();
        var style = format is null ? null : ConsoleInput.ReadFileNameStyle();
        if (format is null || style is null)
        {
            return 0;
        }

        videos ??= await AnsiConsole.Status().StartAsync(
            "Loading playlist…", _ => playlistFetcher.GetPlaylistVideosMeta(playlistId!));
        if (videos.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]The playlist contains no videos.[/]");
            continue;
        }

        Directory.CreateDirectory(outputDirectory);
        AnsiConsole.MarkupLineInterpolated($"[grey]Saving to {outputDirectory}[/]");
        await ConsoleDownloadReporter.RunAsync(
            AnsiConsole.Console,
            videos,
            outputDirectory,
            (video, reporter) => downloadVideos.ExecuteAsync([video], outputDirectory, format.Value, style.Value, reporter));
    }
    catch (GoogleApiException ex)
    {
        AnsiConsole.MarkupLine($"[red]YouTube could not load the playlist (HTTP {(int)ex.HttpStatusCode}).[/]");
    }
    catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException)
    {
        AnsiConsole.MarkupLineInterpolated($"[red]{ex.Message}[/]");
    }
}

static void WriteStatus(string label, bool ok, string failure) =>
    AnsiConsole.MarkupLine(ok
        ? $"  {Markup.Escape(label)} [[[green]OK[/]]]"
        : $"  {Markup.Escape(label)} [[[red]{Markup.Escape(failure)}[/]]]");
