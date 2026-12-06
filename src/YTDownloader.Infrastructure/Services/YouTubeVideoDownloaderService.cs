using YoutubeExplode;
using YoutubeExplode.Videos;
using YoutubeExplode.Videos.Streams;
using YTDownloader.Application;
using YTDownloader.Application.Abstractions;

namespace YTDownloader.Infrastructure.Services;

public class YouTubeVideoDownloaderService : IYouTubeVideoDownloaderService
{
    public Task DownloadVideoAsync(
        string videoId, string videoTitle, string filePath, FileNameStyle style, IDownloadReporter reporter) =>
        DownloadAsync(videoId, videoTitle, filePath, style, reporter, audioOnly: false);

    public Task DownloadAudioAsync(
        string videoId, string videoTitle, string filePath, FileNameStyle style, IDownloadReporter reporter) =>
        DownloadAsync(videoId, videoTitle, filePath, style, reporter, audioOnly: true);

    private static async Task DownloadAsync(
        string videoId,
        string videoTitle,
        string outputDirectory,
        FileNameStyle style,
        IDownloadReporter reporter,
        bool audioOnly)
    {
        string? stagingDirectory = null;
        try
        {
            var id = VideoId.Parse(videoId);
            using var client = new YoutubeClient();
            var title = FileNameTitle.Format(videoTitle, style);
            if (title.Length == 0)
            {
                title = FileNameTitle.Format((await client.Videos.GetAsync(id)).Title, style);
            }

            var extension = audioOnly ? ".mp3" : ".mp4";
            reporter.Started(DownloadFileName.Create(title, extension));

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
                await streams.DownloadAsync(source, audioPath, StreamProgress.Whole(reporter, source.Size.Bytes));
                reporter.Converting();
                await FFmpeg.RunAsync([
                    "-nostdin", "-v", "error", "-i", audioPath, "-map", "0:a:0",
                    "-c:a", "libmp3lame", "-q:a", "2", stagedOutput
                ]);
            }
            else if (manifest.GetMuxedStreams().Where(stream => stream.Container == Container.Mp4)
                .TryGetWithHighestVideoQuality() is { } muxed)
            {
                await streams.DownloadAsync(muxed, stagedOutput, StreamProgress.Whole(reporter, muxed.Size.Bytes));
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

                // Report both streams as one download so size, speed and time left cover the whole item.
                var totalBytes = video.Size.Bytes + audio.Size.Bytes;
                var videoPath = Path.Combine(stagingDirectory, $"video.{video.Container}");
                var audioPath = Path.Combine(stagingDirectory, $"audio.{audio.Container}");
                await streams.DownloadAsync(
                    video, videoPath, new StreamProgress(reporter, 0, video.Size.Bytes, totalBytes));
                await streams.DownloadAsync(
                    audio, audioPath, new StreamProgress(reporter, video.Size.Bytes, audio.Size.Bytes, totalBytes));
                reporter.Converting();
                await FFmpeg.RunAsync([
                    "-nostdin", "-v", "error", "-i", videoPath, "-i", audioPath,
                    "-map", "0:v:0", "-map", "1:a:0", "-c:v", video.Container == Container.Mp4 ? "copy" : "libx264",
                    "-c:a", "aac", "-movflags", "+faststart", stagedOutput
                ]);
            }

            var fileSizeBytes = new FileInfo(stagedOutput).Length;
            var fileName = MoveToAvailableFileName(stagedOutput, outputDirectory, title, extension);
            reporter.Completed(fileName, fileSizeBytes);
        }
        catch (Exception ex)
        {
            reporter.Failed(videoId, ex.Message);
        }
        finally
        {
            if (stagingDirectory is not null)
            {
                DeleteStagingDirectory(stagingDirectory, reporter);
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

    private static void DeleteStagingDirectory(string path, IDownloadReporter reporter)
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
            reporter.Warning($"Could not remove temporary files in {path}. {ex.Message}");
        }
    }
}
