using System.Text.Json;
using YTDownloader.Application.Abstractions;
using YTDownloader.Domain.Entities;

namespace YTDownloader.Infrastructure.Services;

public class YouTubeVideoListSaverService : IYouTubeVideoListSaverService
{
    public void CreateVideosMetaJson(List<VideoDetails> videos, string fullPath = "")
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        string jsonString = JsonSerializer.Serialize(videos, options);

        File.WriteAllText(fullPath, jsonString);

        Console.WriteLine($"Successfully saved {videos.Count} videos to {fullPath}");
    }
}
