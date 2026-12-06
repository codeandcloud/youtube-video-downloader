using Xunit;
using YTDownloader.Application;
using YTDownloader.Infrastructure.Services;

namespace YTDownloader.Infrastructure.Tests;

public sealed class FileNameTitleTests
{
    [Theory]
    [InlineData("  my video (live)  ", "My Video (Live)")]
    [InlineData("Sam's iPhone Review!", "Sam's iPhone Review!")]
    public void Format_TitleCase_TrimsAndKeepsPunctuation(string title, string expected)
    {
        Assert.Equal(expected, FileNameTitle.Format(title, FileNameStyle.TitleCase));
    }

    [Theory]
    [InlineData(
        "Raja Raja Chozhan | HD Video Song | 5.1 Audio | Mohan | Radhika | Archana | KJ Yesudas | Ilaiyaraaja",
        "Raja Raja Chozhan HD")]
    [InlineData("Sundari Kannal - HD Video Song  சுந்தரி கண்ணால்", "Sundari Kannal HD Video")]
    [InlineData("my   video:part 2 (live)", "My Video Part 2")]
    [InlineData("AC/DC   live", "AC DC Live")]
    public void Format_TitleCase_KeepsTheFirstFourWordsSeparatedBySingleSpaces(string title, string expected)
    {
        Assert.Equal(expected, FileNameTitle.Format(title, FileNameStyle.TitleCase));
    }

    [Theory]
    [InlineData("My Video (Live)", "my_video_live")]
    [InlineData("Café — Déjà Vu", "cafe_deja_vu")]
    public void Format_SnakeCase_JoinsLowercaseWordsWithUnderscores(string title, string expected)
    {
        Assert.Equal(expected, FileNameTitle.Format(title, FileNameStyle.SnakeCase));
    }

    [Theory]
    [InlineData(
        "Raja Raja Chozhan | HD Video Song | 5.1 Audio | Mohan | Radhika | Archana | KJ Yesudas | Ilaiyaraaja",
        "raja_raja_chozhan_hd")]
    [InlineData("My Video: Part 2 (Live)", "my_video_part_2")]
    public void Format_SnakeCase_KeepsTheFirstFourWords(string title, string expected)
    {
        Assert.Equal(expected, FileNameTitle.Format(title, FileNameStyle.SnakeCase));
    }

    [Fact]
    public void Format_SnakeCase_LimitsTheStemTo45Characters()
    {
        Assert.Equal(new string('a', 45), FileNameTitle.Format(new string('a', 60), FileNameStyle.SnakeCase));
    }

    [Theory]
    [InlineData(FileNameStyle.TitleCase, "   ")]
    [InlineData(FileNameStyle.TitleCase, " | - ?! ")]
    [InlineData(FileNameStyle.SnakeCase, "!?")]
    [InlineData(FileNameStyle.SnakeCase, "日本語")]
    public void Format_ReturnsEmptyWhenNothingUsableRemains(FileNameStyle style, string title)
    {
        // An empty result makes the downloader fall back to the YouTube title.
        Assert.Equal("", FileNameTitle.Format(title, style));
    }

    [Fact]
    public void Format_WithUnknownStyle_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FileNameTitle.Format("title", (FileNameStyle)99));
    }
}
