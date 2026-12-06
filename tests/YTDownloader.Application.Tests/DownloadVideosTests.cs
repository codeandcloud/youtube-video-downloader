using Xunit;
using YTDownloader.Application.Abstractions;
using YTDownloader.Domain.Entities;

namespace YTDownloader.Application.Tests;

public sealed class DownloadVideosTests
{
    [Fact]
    public async Task ExecuteAsync_DownloadsVideosInInputOrderWithTheRequestedDirectory()
    {
        var downloader = new RecordingDownloader();
        var workflow = new DownloadVideos(downloader);
        var first = new VideoDetails { VideoId = "id-1", Title = "First video" };
        var second = new VideoDetails { VideoId = "id-2", Title = "Second video" };

        await workflow.ExecuteAsync([first, second], "downloads");

        Assert.Equal(
            [
                ("id-1", "First video", "downloads", FileNameStyle.TitleCase),
                ("id-2", "Second video", "downloads", FileNameStyle.TitleCase)
            ],
            downloader.Calls);
    }

    [Fact]
    public async Task ExecuteAsync_WithNoVideos_DoesNotCallDownloader()
    {
        var downloader = new RecordingDownloader();

        await new DownloadVideos(downloader).ExecuteAsync([], "downloads");

        Assert.Empty(downloader.Calls);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDownloadFails_PropagatesFailureAndStops()
    {
        var failure = new IOException("Download failed.");
        var downloader = new RecordingDownloader(failure);
        var first = new VideoDetails { VideoId = "id-1", Title = "First video" };
        var second = new VideoDetails { VideoId = "id-2", Title = "Second video" };

        var thrown = await Assert.ThrowsAsync<IOException>(
            () => new DownloadVideos(downloader).ExecuteAsync([first, second], "downloads"));

        Assert.Same(failure, thrown);
        Assert.Equal(("id-1", "First video", "downloads", FileNameStyle.TitleCase), Assert.Single(downloader.Calls));
    }

    [Fact]
    public async Task ExecuteAsync_WithMp3_DownloadsAudio()
    {
        var downloader = new RecordingDownloader();
        var video = new VideoDetails { VideoId = "id-1", Title = "First video" };

        await new DownloadVideos(downloader).ExecuteAsync([video], "downloads", DownloadFormat.Mp3);

        Assert.Empty(downloader.Calls);
        Assert.Equal(
            ("id-1", "First video", "downloads", FileNameStyle.TitleCase),
            Assert.Single(downloader.AudioCalls));
    }

    [Theory]
    [InlineData(DownloadFormat.Mp4)]
    [InlineData(DownloadFormat.Mp3)]
    public async Task ExecuteAsync_ForwardsTheFileNameStyle(DownloadFormat format)
    {
        var downloader = new RecordingDownloader();
        var video = new VideoDetails { VideoId = "id-1", Title = "First video" };

        await new DownloadVideos(downloader).ExecuteAsync([video], "downloads", format, FileNameStyle.SnakeCase);

        var call = Assert.Single(downloader.Calls.Concat(downloader.AudioCalls));
        Assert.Equal(FileNameStyle.SnakeCase, call.Style);
    }

    [Fact]
    public async Task ExecuteAsync_ForwardsTheSuppliedReporter()
    {
        var downloader = new RecordingDownloader();
        var reporter = new SilentReporter();
        var video = new VideoDetails { VideoId = "id-1", Title = "First video" };

        await new DownloadVideos(downloader).ExecuteAsync(
            [video], "downloads", DownloadFormat.Mp4, FileNameStyle.TitleCase, reporter);

        Assert.Same(reporter, Assert.Single(downloader.Reporters));
    }

    [Fact]
    public async Task ExecuteAsync_WithoutReporter_PassesANonNullReporter()
    {
        var downloader = new RecordingDownloader();
        var video = new VideoDetails { VideoId = "id-1", Title = "First video" };

        await new DownloadVideos(downloader).ExecuteAsync([video], "downloads");

        Assert.NotNull(Assert.Single(downloader.Reporters));
    }

    private sealed class RecordingDownloader(Exception? failure = null) : IYouTubeVideoDownloaderService
    {
        public List<(string VideoId, string Title, string Directory, FileNameStyle Style)> Calls { get; } = [];

        public List<(string VideoId, string Title, string Directory, FileNameStyle Style)> AudioCalls { get; } = [];

        public List<IDownloadReporter> Reporters { get; } = [];

        public Task DownloadAudioAsync(
            string videoId, string videoTitle, string filePath, FileNameStyle style, IDownloadReporter reporter)
        {
            AudioCalls.Add((videoId, videoTitle, filePath, style));
            Reporters.Add(reporter);
            return failure is null ? Task.CompletedTask : Task.FromException(failure);
        }

        public Task DownloadVideoAsync(
            string videoId, string videoTitle, string filePath, FileNameStyle style, IDownloadReporter reporter)
        {
            Calls.Add((videoId, videoTitle, filePath, style));
            Reporters.Add(reporter);
            return failure is null ? Task.CompletedTask : Task.FromException(failure);
        }
    }

    private sealed class SilentReporter : IDownloadReporter
    {
        public void Started(string fileName) { }
        public void Progress(long bytesReceived, long totalBytes) { }
        public void Converting() { }
        public void Completed(string fileName, long fileSizeBytes) { }
        public void Failed(string videoId, string message) { }
        public void Warning(string message) { }
    }
}
