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
}
