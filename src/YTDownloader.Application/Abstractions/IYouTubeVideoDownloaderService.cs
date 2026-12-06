namespace YTDownloader.Application.Abstractions;

public interface IYouTubeVideoDownloaderService
{
    Task DownloadVideoAsync(string videoId, string videoTitle, string filePath, FileNameStyle style, IDownloadReporter reporter);
    Task DownloadAudioAsync(string videoId, string videoTitle, string filePath, FileNameStyle style, IDownloadReporter reporter);
}
