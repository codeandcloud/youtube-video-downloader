using Google.Apis.Services;
using Google.Apis.YouTube.v3;
using Microsoft.Extensions.Configuration;
using YouTubeVideoDownloader.Application.Contracts;
using YouTubeVideoDownloader.Domain.Entities;

namespace YouTubeVideoDownloader.Infrastructure.Services;

internal sealed class YouTubeVideoListFetcherService : IYouTubeVideoListerService
{
    public async Task<List<VideoDetails>> GetChannelVideosMeta(string channelId)
    {
        var videos = new List<VideoDetails>();
        var youTubeData = GetYouTubeApiData();
        if (youTubeData == null)
        {
            Console.WriteLine("Error: YouTubeApiKey is missing from .NET User Secrets.");
            return videos;
        }
        var _service = new YouTubeService(new BaseClientService.Initializer()
        {
            ApiKey = youTubeData.YouTubeApiKey,
            ApplicationName = youTubeData.YouTubeApplicationName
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
        var youTubeData = GetYouTubeApiData();
        if (youTubeData == null)
        {
            Console.WriteLine("Error: YouTubeApiKey is missing from .NET User Secrets.");
            return videos;
        }
        var _service = new YouTubeService(new BaseClientService.Initializer()
        {
            ApiKey = youTubeData.YouTubeApiKey,
            ApplicationName = youTubeData.YouTubeApplicationName
        });

        // 1. Get the uploads playlist ID from the channel ID
        var playlistsListRequest  = _service.Playlists.List("contentDetails");
        playlistsListRequest.Id = playlistId;
        var playlistsListResponse = await playlistsListRequest.ExecuteAsync();

        var uploadsPlaylistId = playlistsListResponse.Items[0].Id;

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

    private static AppSettings? GetYouTubeApiData()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<YouTubeVideoListFetcherService>(optional: true)
            .Build();

        var apiKey = configuration["YouTubeApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return null;
        }

        var applicationName = configuration["YouTubeApplicationName"];
        return new AppSettings
        {
            YouTubeApiKey = apiKey,
            YouTubeApplicationName = string.IsNullOrWhiteSpace(applicationName)
                ? "YouTubeVideoDownloader"
                : applicationName
        };
    }
}
