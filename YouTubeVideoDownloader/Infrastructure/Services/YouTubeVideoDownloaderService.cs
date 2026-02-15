using YoutubeExplode;
using YoutubeExplode.Converter;
using YoutubeExplode.Videos.Streams;
using YouTubeVideoDownloader.Application.Abstractions;
using YouTubeVideoDownloader.Application.Common.Extensions;
using YouTubeVideoDownloader.Domain.Entities;

namespace YouTubeVideoDownloader.Infrastructure.Services;

internal class YouTubeVideoDownloaderService : IYouTubeVideoDownloaderService
{
    public async Task DownloadVideosAsync(List<VideoDetails> videos, string filePath)
    {
        foreach (var video in videos)
        {
            await DownloadVideoAsync(video.VideoId, video.Title, filePath);
        }
    }

    public async Task DownloadVideoAsync(string videoId, string videoTitle, string filePath)
    {
        videoTitle = $@"{videoTitle.Slugify()}.mp4";
        var fullPath = $@"{filePath}\{videoTitle}";
        var videoUrl = $"https://youtube.com/watch?v={videoId}";
        var client = new YoutubeClient();

        try
        {
            Console.WriteLine($"Started Processing {videoTitle}");

            // 1. Get the manifest first (This is where the signature is solved)
            var streamManifest = await client.Videos.Streams.GetManifestAsync(videoUrl);

            // 2. Select the best muxed stream (Contains both Video + Audio)
            // This avoids the need for FFmpeg conversion/presets which often trigger 403s
            var streamInfo = streamManifest.GetMuxedStreams()
                .Where(s => s.Container == Container.Mp4)
                .GetWithHighestVideoQuality();

            if (streamInfo != null)
            {
                await client.Videos.Streams.DownloadAsync(streamInfo, fullPath);
            }

            //await client.Videos.DownloadAsync(
            //    videoUrl,
            //    fullPath,
            //    config => config
            //        .SetContainer("mp4")
            //        .SetPreset(ConversionPreset.UltraFast)
            //);
            Console.WriteLine($"Downloaded {videoTitle}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error Processing: {videoTitle}");
            Console.WriteLine($"Error: {ex.Message}");
        }
    }

}
