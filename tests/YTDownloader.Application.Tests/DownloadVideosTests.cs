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
            [("id-1", "First video", "downloads"), ("id-2", "Second video", "downloads")],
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
        Assert.Equal(("id-1", "First video", "downloads"), Assert.Single(downloader.Calls));
    }

    [Fact]
    public async Task ExecuteAsync_WithMp3_DownloadsAudio()
    {
        var downloader = new RecordingDownloader();
        var video = new VideoDetails { VideoId = "id-1", Title = "First video" };

        await new DownloadVideos(downloader).ExecuteAsync([video], "downloads", DownloadFormat.Mp3);

        Assert.Empty(downloader.Calls);
        Assert.Equal(("id-1", "First video", "downloads"), Assert.Single(downloader.AudioCalls));
    }

    private sealed class RecordingDownloader(Exception? failure = null) : IYouTubeVideoDownloaderService
    {
        public List<(string VideoId, string Title, string Directory)> Calls { get; } = [];

        public List<(string VideoId, string Title, string Directory)> AudioCalls { get; } = [];

        public Task DownloadAudioAsync(string videoId, string videoTitle, string filePath)
        {
            AudioCalls.Add((videoId, videoTitle, filePath));
            return failure is null ? Task.CompletedTask : Task.FromException(failure);
        }

        public Task DownloadVideoAsync(string videoId, string videoTitle, string filePath)
        {
            Calls.Add((videoId, videoTitle, filePath));
            return failure is null ? Task.CompletedTask : Task.FromException(failure);
        }
    }
}
