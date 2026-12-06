using Xunit;
using YTDownloader.Infrastructure.Extensions;

namespace YTDownloader.Infrastructure.Tests;

public sealed class StringExtensionsTests
{
    [Theory]
    [InlineData("  Café   Déjà Vu!  ", "-", "cafe-deja-vu")]
    [InlineData("Anthropic Just Killed AI Agents - Everything", "-", "anthropic-just-killed-ai-agents-everything")]
    [InlineData("-- Built-in  —  Dashes --", "_", "built_in_dashes")]
    [InlineData(" - — -- ", "-", "")]
    [InlineData("Video # 42", "_", "video_42")]
    [InlineData("!?.", "-", "")]
    public void Slugify_NormalizesVideoTitles(string title, string separator, string expected)
    {
        Assert.Equal(expected, title.Slugify(separator));
    }

    [Fact]
    public void Slugify_LimitsTheFileNameStemTo45Characters()
    {
        var title = new string('a', 46);

        Assert.Equal(new string('a', 45), title.Slugify());
    }

    [Theory]
    [InlineData("how to use an iPhone", "How To Use An iPhone")]
    [InlineData("don't stop (official video)", "Don't Stop (Official Video)")]
    [InlineData("NASA live: día 2", "NASA Live: Día 2")]
    [InlineData("  spaced   out  ", "  Spaced   Out  ")]
    [InlineData("日本語 100% 🎵", "日本語 100% 🎵")]
    [InlineData("", "")]
    public void ToTitleCase_CapitalizesLowercaseWordsOnly(string title, string expected)
    {
        Assert.Equal(expected, title.ToTitleCase());
    }
}
