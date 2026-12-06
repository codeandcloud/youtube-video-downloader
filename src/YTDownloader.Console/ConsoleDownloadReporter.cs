using System.Diagnostics;
using Spectre.Console;
using Spectre.Console.Rendering;
using YTDownloader.Application.Abstractions;
using YTDownloader.Domain.Entities;

// Spectre's live display must not be interleaved with other console writes, so each video gets its own display
// that clears when the video ends; its result line is printed after that and stays in the scrollback.
internal sealed class ConsoleDownloadReporter : IDownloadReporter
{
    private const string LookingUp = "Looking up video";

    private readonly IAnsiConsole console;
    private readonly List<IRenderable> pendingLines = [];
    private readonly List<string> failures = [];
    // Read by Spectre's refresh thread, so it is replaced as a whole rather than mutated.
    private volatile LiveState live = new("", LookingUp, 0);
    private ProgressTask? task;
    private string? position;
    private string currentName = "";
    private bool started;
    private long videoStarted;
    private int downloadedCount;
    private long downloadedBytes;

    private ConsoleDownloadReporter(IAnsiConsole console) => this.console = console;

    public static async Task RunAsync(
        IAnsiConsole console,
        IReadOnlyList<VideoDetails> videos,
        string outputDirectory,
        Func<VideoDetails, IDownloadReporter, Task> download)
    {
        var reporter = new ConsoleDownloadReporter(console);
        var runStarted = Stopwatch.GetTimestamp();
        foreach (var (index, video) in videos.Index())
        {
            reporter.Begin(video, videos.Count > 1 ? $"{index + 1} of {videos.Count}" : null);
            try
            {
                await console.Progress()
                    .AutoClear(true)
                    .ExcludeVerticalPadding()
                    .Columns(
                        new SpinnerColumn { Style = new Style(Color.Aqua) },
                        new ProgressBarColumn
                        {
                            CompletedStyle = new Style(Color.Aqua),
                            FinishedStyle = new Style(Color.Lime),
                            RemainingStyle = new Style(Color.Grey23)
                        },
                        new StatusColumn(reporter))
                    .UseRenderHook((renderable, _) => new Rows(Text.Empty, new Markup(reporter.live.Header), renderable))
                    .StartAsync(context =>
                    {
                        reporter.task = context.AddTask(Markup.Escape(reporter.currentName), maxValue: 1);
                        reporter.task.IsIndeterminate = true;
                        return download(video, reporter);
                    });
            }
            finally
            {
                reporter.FlushLines();
            }
        }

        if (videos.Count > 1)
        {
            reporter.WriteSummary(Stopwatch.GetElapsedTime(runStarted), outputDirectory);
        }
    }

    public void Started(string fileName)
    {
        currentName = fileName;
        started = true;
        if (task is not null)
        {
            task.Description = Markup.Escape(fileName);
        }

        SetLive(LookingUp);
    }

    public void Progress(long bytesReceived, long totalBytes)
    {
        if (task is null || totalBytes <= 0)
        {
            return;
        }

        task.MaxValue = totalBytes;
        task.Value = Math.Clamp(bytesReceived, 0, totalBytes);
        if (live.Activity is not null)
        {
            task.IsIndeterminate = false;
            SetLive(null);
        }
    }

    public void Converting()
    {
        if (task is not null)
        {
            // A full bar counts as finished, and Spectre hides the spinner of a finished task.
            task.Value = 0;
            task.IsIndeterminate = true;
        }

        SetLive(currentName.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)
            ? "Converting to MP3"
            : "Merging video and audio");
    }

    public void Completed(string fileName, long fileSizeBytes)
    {
        downloadedCount++;
        downloadedBytes += fileSizeBytes;
        pendingLines.Add(ResultLine(fileName, fileSizeBytes, Stopwatch.GetElapsedTime(videoStarted)));
    }

    public void Failed(string videoId, string message)
    {
        // A failure before Started (e.g. an unavailable video) has no file name yet.
        var label = started ? Markup.Escape(currentName) : Markup.Escape(videoId);
        pendingLines.Add(new Markup($"[red]✗[/] {label}  [red]{Markup.Escape(message)}[/]"));
        var id = started ? $" [grey62]({Markup.Escape(videoId)})[/]" : "";
        failures.Add($"{label}{id}  [grey62]{Markup.Escape(message)}[/]");
    }

    public void Warning(string message) => pendingLines.Add(new Markup($"[yellow]! {Markup.Escape(message)}[/]"));

    internal static string FormatBytes(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024d:0} KB",
        < 1024 * 1024 * 1024 => $"{bytes / (1024d * 1024):0.0} MB",
        _ => $"{bytes / (1024d * 1024 * 1024):0.00} GB"
    };

    internal static string FormatDuration(TimeSpan duration) =>
        duration.ToString(duration.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss");

    private void Begin(VideoDetails video, string? videoPosition)
    {
        position = videoPosition;
        currentName = video.Title.Length > 0 ? video.Title : video.VideoId;
        started = false;
        task = null;
        videoStarted = Stopwatch.GetTimestamp();
        SetLive(LookingUp);
    }

    private void SetLive(string? activity)
    {
        var name = $"[bold]{Markup.Escape(currentName)}[/]";
        var header = position is null ? name : $"[bold aqua]{position}[/]  {name}";
        live = new LiveState(header, activity, Stopwatch.GetTimestamp());
    }

    private Grid ResultLine(string fileName, long fileSizeBytes, TimeSpan elapsed)
    {
        // Fixed column widths keep separately printed lines aligned; Spectre truncates long names with an ellipsis.
        var nameWidth = Math.Clamp(console.Profile.Width - 22, 20, 60);
        var gap = new Padding(0, 0, 1, 0);
        var grid = new Grid()
            .AddColumn(new GridColumn { Width = 1, NoWrap = true, Padding = gap })
            .AddColumn(new GridColumn { Width = nameWidth, NoWrap = true, Padding = gap })
            .AddColumn(new GridColumn { Width = 10, Alignment = Justify.Right, Padding = gap })
            .AddColumn(new GridColumn { Width = 6, Alignment = Justify.Right, Padding = gap });
        grid.AddRow(
            new Markup("[lime]✓[/]"),
            new Markup(Markup.Escape(fileName)) { Overflow = Overflow.Ellipsis },
            new Markup($"[grey62]{FormatBytes(fileSizeBytes)}[/]"),
            new Markup($"[grey62]{FormatDuration(elapsed)}[/]"));
        return grid;
    }

    private void FlushLines()
    {
        foreach (var line in pendingLines)
        {
            console.Write(line);
            if (line is Markup)
            {
                console.WriteLine();
            }
        }

        pendingLines.Clear();
    }

    private void WriteSummary(TimeSpan elapsed, string outputDirectory)
    {
        List<string> totals = [$"[bold]Done in {FormatDuration(elapsed)}[/]", $"[lime]{downloadedCount} downloaded[/]"];
        if (failures.Count > 0)
        {
            totals.Add($"[red]{failures.Count} failed[/]");
        }

        totals.Add($"[grey62]{FormatBytes(downloadedBytes)}[/]");
        console.WriteLine();
        console.MarkupLine(string.Join("  ", totals));
        foreach (var failure in failures)
        {
            console.MarkupLine($"[red]Failed:[/] {failure}");
        }

        if (downloadedCount > 0)
        {
            console.MarkupLine($"[grey62]Saved to {Markup.Escape(outputDirectory)}[/]");
        }
    }

    private sealed record LiveState(string Header, string? Activity, long Since);

    // Shows percentage, size, speed and time left, or what FFmpeg or the lookup is doing while the bar pulses.
    private sealed class StatusColumn(ConsoleDownloadReporter reporter) : ProgressColumn
    {
        protected override bool NoWrap => true;

        public override IRenderable Render(RenderOptions options, ProgressTask task, TimeSpan deltaTime)
        {
            var state = reporter.live;
            if (state.Activity is not null)
            {
                var activityTime = FormatDuration(Stopwatch.GetElapsedTime(state.Since));
                return new Markup($"{state.Activity}  [grey62]{activityTime}[/]");
            }

            var details = $"{FormatBytes((long)task.Value)} / {FormatBytes((long)task.MaxValue)}";
            if (task.Speed is { } speed)
            {
                details += $"   {FormatBytes((long)speed)}/s";
            }

            if (task.RemainingTime is { } remaining)
            {
                details += $"   {FormatDuration(remaining)} left";
            }

            return new Markup($"{task.Percentage,3:0}%  [grey62]{details}[/]");
        }
    }
}
