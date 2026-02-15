using YoutubeExplode.Videos;
using YouTubeVideoDownloader.Application.Common.Extensions;
using YouTubeVideoDownloader.Domain.Entities;
using YouTubeVideoDownloader.Infrastructure.Services;

var basePath = AppContext.BaseDirectory.Split(@"\bin")[0];
var outputPath = Path.Combine(basePath, "Output");
var videosPath = Path.Combine(outputPath, "Videos");
var videosMetaPath = Path.Combine(outputPath, "video-meta.json");


//// https://www.youtube.com/@iiLuminary/videos
//var channelId = "UCa2LutmrR7J96a_2mOm5LtA";
//YouTubeVideoListFetcherService videoListerService = new();
//var videosMeta = await videoListerService.GetChannelVideosMeta(channelId);

// https://youtube.com/playlist?list=PLnzwipauHsksSya1ZsvgWtBbwV755fqmM
//var playlistId = "PLnzwipauHsksSya1ZsvgWtBbwV755fqmM";
//YouTubeVideoListFetcherService videoListerService = new();
//var videosMeta = await videoListerService.GetPlaylistVideosMeta(playlistId);


//YouTubeVideoListSaverService videoSaverService = new();
//videoSaverService.CreateVideosMetaJson(videosMeta, videosMetaPath);

var fileService = new FileService<VideoDetails>();
var videosData = fileService.GetDataListFromJson(videosMetaPath);

//// Delete existing videos if needed
//var areVideosDeleted = fileService.DeleteFilesFromFolder(videosPath, "mp4");

//// Download multiple videos
//var videos = new List<VideoDetails>()
//{
//    // new VideoDetails { Title = "SPA SPORTS NEWS BULLETIN FINAL", VideoId = "s0_BLgtlUNA" },
//    new VideoDetails { Title = "SPA JUNIOR NEWS BULLETIN", VideoId = "EwtJxy6nwMo" }
//};
YouTubeVideoDownloaderService videoDownloaderService = new();
await videoDownloaderService.DownloadVideosAsync(videosData, videosPath);

//// Download a single video
//YouTubeVideoDownloaderService videoDownloaderService = new();
//var video = new VideoDetails
//{
//    Title = "tu-kya-jaane",
//    VideoId = "2xuUTpILIVI"
//};
//await videoDownloaderService.DownloadVideoAsync(video.VideoId, video.Title, videosPath);

Console.WriteLine("Process Completed");
