using YouTubeVideoDownloader.Domain.Entities;

namespace YouTubeVideoDownloader.Application.Abstractions;

internal interface IYouTubeVideoDownloaderService
{
    Task DownloadVideosAsync(List<VideoDetails> videos, string filePath);
    Task DownloadVideoAsync(string videoId, string videoTitle, string filePath);
}
