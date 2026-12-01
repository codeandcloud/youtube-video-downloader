using YTDownloader.Application;

internal static class ConsoleInput
{
    public static string? Prompt(string message)
    {
        Console.Write($"{message}: ");
        return Console.ReadLine()?.Trim();
    }

    public static DownloadFormat? ReadFormat()
    {
        while (true)
        {
            switch (Prompt("Download format (mp3 or mp4)")?.ToLowerInvariant())
            {
                case "mp3": return DownloadFormat.Mp3;
                case "mp4": return DownloadFormat.Mp4;
                case null: return null;
                default:
                    Console.WriteLine("Enter mp3 or mp4.");
                    break;
            }
        }
    }
}
