using YTDownloader.Domain.Entities;

namespace YTDownloader.Application.Abstractions;

public interface IYouTubeVideoListerService
{
    Task<List<VideoDetails>> GetChannelVideosMeta(string channelId);
    Task<List<VideoDetails>> GetPlaylistVideosMeta(string playlistId);
}
