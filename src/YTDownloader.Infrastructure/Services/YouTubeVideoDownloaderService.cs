using YoutubeExplode;
using YoutubeExplode.Videos;
using YoutubeExplode.Videos.Streams;
using YTDownloader.Application.Abstractions;
using YTDownloader.Infrastructure.Extensions;

namespace YTDownloader.Infrastructure.Services;

public class YouTubeVideoDownloaderService(bool preserveProvidedTitle = false) : IYouTubeVideoDownloaderService
{
    public Task DownloadVideoAsync(string videoId, string videoTitle, string filePath) =>
        DownloadAsync(videoId, videoTitle, filePath, audioOnly: false);

    public Task DownloadAudioAsync(string videoId, string videoTitle, string filePath) =>
        DownloadAsync(videoId, videoTitle, filePath, audioOnly: true);

    private async Task DownloadAsync(string videoId, string videoTitle, string outputDirectory, bool audioOnly)
    {
        string? stagingDirectory = null;
        try
        {
            var id = VideoId.Parse(videoId);
            using var client = new YoutubeClient();
            var useProvidedTitle = preserveProvidedTitle && videoTitle.Length > 0;
            var title = useProvidedTitle ? videoTitle : videoTitle.Slugify();
            if (title.Length == 0)
            {
                title = (await client.Videos.GetAsync(id)).Title.Slugify();
            }

            var extension = audioOnly ? ".mp3" : ".mp4";
            Console.WriteLine($"Downloading {DownloadFileName.Create(title, extension)}");

            var streams = client.Videos.Streams;
            var manifest = await streams.GetManifestAsync(id);

            stagingDirectory = Path.Combine(outputDirectory, $".download-{Guid.NewGuid():N}");
            Directory.CreateDirectory(stagingDirectory);
            var stagedOutput = Path.Combine(stagingDirectory, $"output{extension}");
            var audio = manifest.GetAudioOnlyStreams().TryGetWithHighestBitrate();

            if (audioOnly)
            {
                IStreamInfo source = (IStreamInfo?)audio ?? manifest.GetMuxedStreams().TryGetWithHighestBitrate()
                    ?? throw new IOException("No audio stream is available.");
                var audioPath = Path.Combine(stagingDirectory, $"audio.{source.Container}");
                await streams.DownloadAsync(source, audioPath);
                await FFmpeg.RunAsync([
                    "-nostdin", "-v", "error", "-i", audioPath, "-map", "0:a:0",
                    "-c:a", "libmp3lame", "-q:a", "2", stagedOutput
                ]);
            }
            else if (manifest.GetMuxedStreams().Where(stream => stream.Container == Container.Mp4)
                .TryGetWithHighestVideoQuality() is { } muxed)
            {
                await streams.DownloadAsync(muxed, stagedOutput);
            }
            else
            {
                var videoOnly = manifest.GetVideoOnlyStreams();
                var video = videoOnly.Where(stream => stream.Container == Container.Mp4).TryGetWithHighestVideoQuality()
                    ?? videoOnly.TryGetWithHighestVideoQuality();
                if (video is null || audio is null)
                {
                    throw new IOException("No suitable video and audio streams are available for MP4.");
                }

                var videoPath = Path.Combine(stagingDirectory, $"video.{video.Container}");
                var audioPath = Path.Combine(stagingDirectory, $"audio.{audio.Container}");
                await streams.DownloadAsync(video, videoPath);
                await streams.DownloadAsync(audio, audioPath);
                await FFmpeg.RunAsync([
                    "-nostdin", "-v", "error", "-i", videoPath, "-i", audioPath,
                    "-map", "0:v:0", "-map", "1:a:0", "-c:v", video.Container == Container.Mp4 ? "copy" : "libx264",
                    "-c:a", "aac", "-movflags", "+faststart", stagedOutput
                ]);
            }

            var fileName = MoveToAvailableFileName(stagedOutput, outputDirectory, title, extension);
            Console.WriteLine($"Downloaded {fileName}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Download failed for {videoId}. {ex.Message}");
        }
        finally
        {
            if (stagingDirectory is not null)
            {
                DeleteStagingDirectory(stagingDirectory);
            }
        }
    }

    private static string MoveToAvailableFileName(string source, string directory, string title, string extension)
    {
        var fileName = DownloadFileName.Create(title, extension);
        for (var suffix = 2; ; suffix++)
        {
            var destination = Path.Combine(directory, fileName);
            try
            {
                File.Move(source, destination);
                return fileName;
            }
            catch (IOException) when (File.Exists(destination) || Directory.Exists(destination))
            {
                fileName = DownloadFileName.Create(title, extension, $"-{suffix}");
            }
        }
    }

    private static void DeleteStagingDirectory(string path)
    {
        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Could not remove temporary files in {path}. {ex.Message}");
        }
    }
}
