using Xunit;
using YTDownloader.Domain.Entities;
using YTDownloader.Infrastructure.Services;

namespace YTDownloader.Infrastructure.Tests;

public sealed class FileServiceTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("yt-downloader-tests-");
    private readonly FileService<VideoDetails> fileService = new();

    [Fact]
    public void GetDataListFromJson_ReadsMetadataWrittenByTheListSaver()
    {
        List<VideoDetails> videos =
        [
            new() { VideoId = "id-1", Title = "First video", PublishedAt = "2025-01-01", Description = "Details" },
            new() { VideoId = "id-2", Title = "Second video", PublishedAt = null, Description = null }
        ];
        var path = Path.Combine(directory.FullName, "videos.json");

        new YouTubeVideoListSaverService().CreateVideosMetaJson(videos, path);
        var restored = fileService.GetDataListFromJson(path);

        Assert.Equal(videos, restored);
    }

    [Fact]
    public void GetDataListFromJson_WhenFileIsMissing_ReturnsAnEmptyList()
    {
        var path = Path.Combine(directory.FullName, "missing.json");

        Assert.Empty(fileService.GetDataListFromJson(path));
    }

    [Theory]
    [InlineData("json")]
    [InlineData(".json")]
    public void DeleteFilesFromFolder_RemovesOnlyFilesWithTheRequestedExtension(string extension)
    {
        var matching = Path.Combine(directory.FullName, "videos.json");
        var retained = Path.Combine(directory.FullName, "notes.txt");
        File.WriteAllText(matching, "[]");
        File.WriteAllText(retained, "keep");

        var deleted = fileService.DeleteFilesFromFolder(directory.FullName, extension);

        Assert.True(deleted);
        Assert.False(File.Exists(matching));
        Assert.True(File.Exists(retained));
    }

    public void Dispose()
    {
        directory.Delete(recursive: true);
    }
}
