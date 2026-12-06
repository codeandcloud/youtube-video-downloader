using Spectre.Console;
using Xunit;
using YTDownloader.Application.Abstractions;
using YTDownloader.Domain.Entities;

namespace YTDownloader.Console.Tests;

public sealed class ConsoleDownloadReporterTests
{
    private static readonly VideoDetails First = new() { VideoId = "id-1", Title = "First video" };
    private static readonly VideoDetails Second = new() { VideoId = "id-2", Title = "Second video" };

    [Fact]
    public async Task RunAsync_PrintsEachResultBeforeTheNextVideoStarts()
    {
        var (console, output) = CreateConsole();
        string? outputWhenSecondStarted = null;

        await ConsoleDownloadReporter.RunAsync(console, [First, Second], "downloads", (video, reporter) =>
        {
            if (video == Second)
            {
                outputWhenSecondStarted = output.ToString();
            }

            reporter.Started($"{video.Title}.mp4");
            reporter.Completed($"{video.Title}.mp4", 5 * 1024 * 1024);
            return Task.CompletedTask;
        });

        Assert.NotNull(outputWhenSecondStarted);
        Assert.Contains("✓ First video.mp4", outputWhenSecondStarted);
        Assert.Contains($"{5.0:0.0} MB", outputWhenSecondStarted);
        Assert.DoesNotContain("Second video.mp4", outputWhenSecondStarted);
    }

    [Fact]
    public async Task RunAsync_ForABatch_SummarizesTotalsAndRepeatsFailures()
    {
        var (console, output) = CreateConsole();

        await ConsoleDownloadReporter.RunAsync(console, [First, Second], "downloads", (video, reporter) =>
        {
            if (video == First)
            {
                reporter.Started("First video.mp4");
                reporter.Completed("First video.mp4", 2048);
            }
            else
            {
                reporter.Failed(video.VideoId, "Video is unavailable.");
            }

            return Task.CompletedTask;
        });

        var text = output.ToString();
        Assert.Contains("✗ id-2  Video is unavailable.", text);
        Assert.Contains("1 downloaded  1 failed  2 KB", text);
        Assert.Contains("Failed: id-2  Video is unavailable.", text);
        Assert.Contains("Saved to downloads", text);
    }

    [Fact]
    public async Task RunAsync_WhenAStartedVideoFails_NamesTheFileAndTheId()
    {
        var (console, output) = CreateConsole();

        await ConsoleDownloadReporter.RunAsync(console, [First, Second], "downloads", (video, reporter) =>
        {
            reporter.Started($"{video.Title}.mp4");
            reporter.Failed(video.VideoId, "FFmpeg exited with code 1.");
            return Task.CompletedTask;
        });

        var text = output.ToString();
        Assert.Contains("✗ First video.mp4  FFmpeg exited with code 1.", text);
        Assert.Contains("Failed: First video.mp4 (id-1)  FFmpeg exited with code 1.", text);
        Assert.Contains("0 downloaded  2 failed", text);
        Assert.DoesNotContain("Saved to", text);
    }

    [Fact]
    public async Task RunAsync_ForASingleVideo_PrintsOnlyItsResult()
    {
        var (console, output) = CreateConsole();

        await ConsoleDownloadReporter.RunAsync(console, [First], "downloads", (_, reporter) =>
        {
            reporter.Started("First video.mp3");
            reporter.Progress(512, 1024);
            reporter.Converting();
            reporter.Completed("First video.mp3", 512);
            return Task.CompletedTask;
        });

        var text = output.ToString();
        Assert.Contains("✓ First video.mp3", text);
        Assert.Contains("512 B", text);
        Assert.DoesNotContain("downloaded", text);
        Assert.DoesNotContain("Saved to", text);
    }

    [Fact]
    public async Task RunAsync_PrintsWarningsAfterTheVideoResult()
    {
        var (console, output) = CreateConsole();

        await ConsoleDownloadReporter.RunAsync(console, [First], "downloads", (_, reporter) =>
        {
            reporter.Started("First video.mp4");
            reporter.Completed("First video.mp4", 1);
            reporter.Warning("Could not remove temporary files.");
            return Task.CompletedTask;
        });

        var text = output.ToString();
        Assert.True(text.IndexOf("✓ First video.mp4", StringComparison.Ordinal)
            < text.IndexOf("! Could not remove temporary files.", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(1023, "1023 B")]
    [InlineData(1024, "1 KB")]
    public void FormatBytes_UsesWholeUnitsBelowOneMegabyte(long bytes, string expected) =>
        Assert.Equal(expected, ConsoleDownloadReporter.FormatBytes(bytes));

    [Fact]
    public void FormatBytes_UsesOneDecimalForMegabytesAndTwoForGigabytes()
    {
        Assert.Equal($"{48.2:0.0} MB", ConsoleDownloadReporter.FormatBytes((long)(48.2 * 1024 * 1024)));
        Assert.Equal($"{1.24:0.00} GB", ConsoleDownloadReporter.FormatBytes((long)(1.24 * 1024 * 1024 * 1024)));
    }

    [Theory]
    [InlineData(41, "0:41")]
    [InlineData(847, "14:07")]
    [InlineData(3_723, "1:02:03")]
    public void FormatDuration_ShowsHoursOnlyWhenNeeded(int seconds, string expected) =>
        Assert.Equal(expected, ConsoleDownloadReporter.FormatDuration(TimeSpan.FromSeconds(seconds)));

    private static (IAnsiConsole Console, StringWriter Output) CreateConsole()
    {
        var output = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Interactive = InteractionSupport.No,
            Out = new AnsiConsoleOutput(output)
        });
        return (console, output);
    }
}
