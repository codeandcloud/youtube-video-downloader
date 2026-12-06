using System.Text;
using System.Text.RegularExpressions;

namespace YTDownloader.Infrastructure.Services;

internal static class DownloadFileName
{
    private const int MaxUtf8Bytes = 255;

    public static string Create(string title, string extension, string collisionSuffix = "")
    {
        var stem = Regex.Replace(title, """[<>:"/\\|?*\x00-\x1F\x7F]""", "").TrimStart(' ');
        var maxStemBytes = MaxUtf8Bytes - Encoding.UTF8.GetByteCount(collisionSuffix + extension);
        stem = Truncate(stem, maxStemBytes).TrimEnd(' ', '.');

        if (stem.Length == 0)
        {
            stem = "video";
        }

        if (Regex.IsMatch(stem, @"^(?:con|prn|aux|nul|conin\$|conout\$|com[1-9¹²³]|lpt[1-9¹²³]) *(?:\.|$)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            stem = "_" + Truncate(stem, maxStemBytes - 1).TrimEnd(' ', '.');
        }

        return $"{stem}{collisionSuffix}{extension}";
    }

    private static string Truncate(string value, int maxUtf8Bytes)
    {
        var utf8Length = 0;
        var utf16Length = 0;
        foreach (var rune in value.EnumerateRunes())
        {
            utf8Length += rune.Utf8SequenceLength;
            if (utf8Length > maxUtf8Bytes)
            {
                break;
            }

            utf16Length += rune.Utf16SequenceLength;
        }

        return value[..utf16Length];
    }
}
