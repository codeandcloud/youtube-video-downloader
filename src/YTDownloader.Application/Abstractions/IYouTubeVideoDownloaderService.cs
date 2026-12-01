namespace YTDownloader.Application.Abstractions;

public interface IYouTubeVideoDownloaderService
{
    Task DownloadVideoAsync(string videoId, string videoTitle, string filePath);
    Task DownloadAudioAsync(string videoId, string videoTitle, string filePath);
}
