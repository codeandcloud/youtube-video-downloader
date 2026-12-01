using YTDownloader.Application.Abstractions;
using YTDownloader.Domain.Entities;

namespace YTDownloader.Application;

public sealed class DownloadVideos(IYouTubeVideoDownloaderService downloader)
{
    public async Task ExecuteAsync(
        IEnumerable<VideoDetails> videos,
        string outputDirectory,
        DownloadFormat format = DownloadFormat.Mp4)
    {
        foreach (var video in videos)
        {
            switch (format)
            {
                case DownloadFormat.Mp4:
                    await downloader.DownloadVideoAsync(video.VideoId, video.Title, outputDirectory);
                    break;
                case DownloadFormat.Mp3:
                    await downloader.DownloadAudioAsync(video.VideoId, video.Title, outputDirectory);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(format));
            }
        }
    }
}
