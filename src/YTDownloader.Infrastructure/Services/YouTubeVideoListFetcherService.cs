using Google.Apis.Services;
using Google.Apis.YouTube.v3;
using YTDownloader.Application.Abstractions;
using YTDownloader.Domain.Entities;
using YTDownloader.Infrastructure.Configuration;

namespace YTDownloader.Infrastructure.Services;

public sealed class YouTubeVideoListFetcherService(YouTubeOptions options) : IYouTubeVideoListerService
{
    public YouTubeVideoListFetcherService() : this(LoadOptions())
    {
    }

    public async Task<List<VideoDetails>> GetChannelVideosMeta(string channelId)
    {
        var videos = new List<VideoDetails>();
        if (string.IsNullOrWhiteSpace(options.YouTubeApiKey))
        {
            Console.WriteLine("Error: YouTube API key is not set in the configuration file.");
            return videos;
        }
        var _service = new YouTubeService(new BaseClientService.Initializer()
        {
            ApiKey = options.YouTubeApiKey,
            ApplicationName = options.YouTubeApplicationName
        });

        // 1. Get the uploads playlist ID from the channel ID
        var channelsListRequest = _service.Channels.List("contentDetails");
        channelsListRequest.Id = channelId;
        var channelsListResponse = await channelsListRequest.ExecuteAsync();

        var uploadsPlaylistId = channelsListResponse.Items[0].ContentDetails.RelatedPlaylists.Uploads;

        // 2. Get the videos from the uploads playlist
        string nextPageToken = "";
        while (nextPageToken != null)
        {
            var playlistItemsListRequest = _service.PlaylistItems.List("snippet");
            playlistItemsListRequest.PlaylistId = uploadsPlaylistId;
            playlistItemsListRequest.MaxResults = 50;
            playlistItemsListRequest.PageToken = nextPageToken;

            var playlistItemsListResponse = await playlistItemsListRequest.ExecuteAsync();

            foreach (var playlistItem in playlistItemsListResponse.Items)
            {
                var snippet = playlistItem.Snippet;
                var video = new VideoDetails()
                {
                    Title = snippet.Title,
                    VideoId = snippet.ResourceId.VideoId,
                    PublishedAt = snippet.PublishedAtDateTimeOffset.HasValue ? snippet.PublishedAtDateTimeOffset.Value.ToString("F") : "",
                    Description = snippet.Description,
                };
                videos.Add(video);
            }

            nextPageToken = playlistItemsListResponse.NextPageToken;
        }

        return videos;
    }
    public async Task<List<VideoDetails>> GetPlaylistVideosMeta(string playlistId)
    {
        var videos = new List<VideoDetails>();
        if (string.IsNullOrWhiteSpace(options.YouTubeApiKey))
        {
            Console.WriteLine("Error: YouTube API key is not set in the configuration file.");
            return videos;
        }

        using var service = new YouTubeService(new BaseClientService.Initializer
        {
            ApiKey = options.YouTubeApiKey,
            ApplicationName = options.YouTubeApplicationName
        });

        var request = service.PlaylistItems.List("snippet");
        request.PlaylistId = playlistId;
        request.MaxResults = 50;

        do
        {
            var response = await request.ExecuteAsync();
            foreach (var item in response.Items)
            {
                var snippet = item.Snippet;
                if (snippet?.ResourceId?.VideoId is not { Length: > 0 } videoId)
                {
                    continue;
                }

                videos.Add(new VideoDetails
                {
                    Title = snippet.Title ?? "",
                    VideoId = videoId,
                    PublishedAt = snippet.PublishedAtDateTimeOffset?.ToString("F") ?? "",
                    Description = snippet.Description
                });
            }

            request.PageToken = response.NextPageToken;
        }
        while (!string.IsNullOrEmpty(request.PageToken));

        return videos;
    }

    private static YouTubeOptions LoadOptions()
    {
        var basePath = AppContext.BaseDirectory.Split($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", 2)[0];
        var configPath = Path.Combine(basePath, "config.json");
        return new FileService<YouTubeOptions>().GetDataFromJson(configPath) ?? new YouTubeOptions();
    }
}
