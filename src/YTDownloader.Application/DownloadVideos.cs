using YTDownloader.Application.Abstractions;
using YTDownloader.Domain.Entities;

namespace YTDownloader.Application;

public sealed class DownloadVideos(IYouTubeVideoDownloaderService downloader)
{
    public async Task ExecuteAsync(
        IEnumerable<VideoDetails> videos,
        string outputDirectory,
        DownloadFormat format = DownloadFormat.Mp4,
        FileNameStyle style = FileNameStyle.TitleCase,
        IDownloadReporter? reporter = null)
    {
        reporter ??= NoOpReporter.Instance;
        foreach (var video in videos)
        {
            switch (format)
            {
                case DownloadFormat.Mp4:
                    await downloader.DownloadVideoAsync(video.VideoId, video.Title, outputDirectory, style, reporter);
                    break;
                case DownloadFormat.Mp3:
                    await downloader.DownloadAudioAsync(video.VideoId, video.Title, outputDirectory, style, reporter);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(format));
            }
        }
    }

    private sealed class NoOpReporter : IDownloadReporter
    {
        public static readonly NoOpReporter Instance = new();

        public void Started(string fileName) { }
        public void Progress(long bytesReceived, long totalBytes) { }
        public void Converting() { }
        public void Completed(string fileName, long fileSizeBytes) { }
        public void Failed(string videoId, string message) { }
        public void Warning(string message) { }
    }
}
