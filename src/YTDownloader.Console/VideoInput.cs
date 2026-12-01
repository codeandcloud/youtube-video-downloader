using System.Text.Json;
using YoutubeExplode.Videos;
using YTDownloader.Domain.Entities;

internal static class VideoInput
{
    public static List<VideoDetails> Parse(string input, bool batch, JsonSerializerOptions options)
    {
        var path = input.Trim('"');
        var isInlineJson = input.StartsWith('{') || input.StartsWith('[');
        if (!batch && !isInlineJson && !path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            return [Normalize(new VideoDetails { VideoId = input }, 1)];
        }

        var json = isInlineJson ? input : File.ReadAllText(path);
        try
        {
            if (!batch)
            {
                return [Normalize(JsonSerializer.Deserialize<VideoDetails>(json, options), 1)];
            }

            var entries = JsonSerializer.Deserialize<List<VideoDetails?>>(json, options);
            if (entries is null || entries.Count == 0)
            {
                throw new FormatException("The JSON array must contain at least one video.");
            }

            return entries.Select((entry, index) => Normalize(entry, index + 1)).ToList();
        }
        catch (JsonException ex)
        {
            var shape = batch ? "a JSON array of objects" : "a JSON object";
            throw new FormatException($"Expected {shape} with a VideoId field and an optional Title.", ex);
        }
    }

    private static VideoDetails Normalize(VideoDetails? entry, int position)
    {
        if (entry is null || VideoId.TryParse(entry.VideoId?.Trim() ?? "") is not { } id)
        {
            throw new FormatException($"Video {position} needs a valid YouTube URL or ID (VideoId in JSON).");
        }

        return entry with { VideoId = id.Value, Title = entry.Title?.Trim() ?? "" };
    }
}
