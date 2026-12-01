using YTDownloader.Domain.Entities;

namespace YTDownloader.Application.Abstractions;

public interface IYouTubeVideoListSaverService
{
    void CreateVideosMetaJson(List<VideoDetails> videos, string fullPath);
}
