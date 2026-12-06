using System.Text.RegularExpressions;
using YTDownloader.Application;
using YTDownloader.Infrastructure.Extensions;

namespace YTDownloader.Infrastructure.Services;

internal static class FileNameTitle
{
    private const int MaxWords = 4;

    public static string Format(string title, FileNameStyle style) => style switch
    {
        FileNameStyle.TitleCase => string.Join(' ', TitleCaseWords(title).Take(MaxWords)).ToTitleCase(),
        FileNameStyle.SnakeCase => string.Join('_', title.Slugify(" ").Split(' ').Take(MaxWords)),
        _ => throw new ArgumentOutOfRangeException(nameof(style))
    };

    // Characters Windows rejects in file names split words, so "A|B" doesn't fuse into "AB" once they are
    // stripped. Tokens with no letter or digit (the "|" and "-" YouTube titles use as dividers) aren't words.
    private static IEnumerable<string> TitleCaseWords(string title) =>
        Regex.Split(title, """[\s<>:"/\\|?*\x00-\x1F\x7F]+""")
            .Where(word => word.Any(char.IsLetterOrDigit));
}
