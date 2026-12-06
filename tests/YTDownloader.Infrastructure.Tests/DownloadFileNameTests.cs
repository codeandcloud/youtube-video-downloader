using System.Text;
using Xunit;
using YTDownloader.Infrastructure.Services;

namespace YTDownloader.Infrastructure.Tests;

public sealed class DownloadFileNameTests
{
    [Theory]
    [InlineData("Café — Episode #1 🎧", "Café — Episode #1 🎧.mp4")]
    [InlineData("  A<>:\"/\\|?*\u0000\t\u007fB.  ", "AB.mp4")]
    [InlineData(@"..\My Video", "..My Video.mp4")]
    [InlineData("nUl.txt", "_nUl.txt.mp4")]
    [InlineData("COM¹ .extra", "_COM¹ .extra.mp4")]
    [InlineData("..?", "video.mp4")]
    public void Create_MakesTheTitlePortable(string title, string expected)
    {
        Assert.Equal(expected, DownloadFileName.Create(title, ".mp4"));
    }

    [Fact]
    public void Create_FitsTheExtensionAndCollisionSuffixWithinTheByteLimit()
    {
        var title = new string('a', 248) + "🎧";

        Assert.Equal(new string('a', 248) + ".mp3", DownloadFileName.Create(title, ".mp3"));

        var duplicate = DownloadFileName.Create(title, ".mp3", "-12");

        Assert.Equal(new string('a', 248) + "-12.mp3", duplicate);
        Assert.Equal(255, Encoding.UTF8.GetByteCount(duplicate));
    }

    [Fact]
    public void Create_FitsTheReservedNamePrefixWithinTheByteLimit()
    {
        var title = "CON." + new string('a', 250);
        var fileName = DownloadFileName.Create(title, ".mp4");

        Assert.Equal("_CON." + new string('a', 246) + ".mp4", fileName);
        Assert.Equal(255, Encoding.UTF8.GetByteCount(fileName));
    }
}
