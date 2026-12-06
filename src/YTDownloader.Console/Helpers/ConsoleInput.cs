using Spectre.Console;
using YTDownloader.Application;

// Choices are read with Console.ReadLine rather than Spectre prompts so piped input and EOF (Ctrl+Z) keep working.
internal static class ConsoleInput
{
    public static string? ReadMainMenu() => Choose(
        "What would you like to download?",
        [
            ("1", "Download a video or audio"),
            ("2", "Download multiple videos or audios"),
            ("3", "Download a playlist"),
            ("0", "Exit")
        ],
        defaultKey: "3");

    public static DownloadFormat? ReadFormat() => Choose(
        "Download format",
        [
            ("1", "MP3 (audio)"),
            ("2", "MP4 (video)")
        ],
        defaultKey: "2") switch
    {
        null => null,
        "1" => DownloadFormat.Mp3,
        _ => DownloadFormat.Mp4
    };

    public static FileNameStyle? ReadFileNameStyle() => Choose(
        "File name style",
        [
            ("1", "snake_case (my_video_title)"),
            ("2", "Title Case (My Video Title)")
        ],
        defaultKey: "2") switch
    {
        null => null,
        "1" => FileNameStyle.SnakeCase,
        _ => FileNameStyle.TitleCase
    };

    public static string? Prompt(string message, string? defaultValue = null)
    {
        var hint = defaultValue is null ? "" : $" [grey]({Markup.Escape(defaultValue)})[/]";
        AnsiConsole.Markup($"[cyan]{Markup.Escape(message)}[/]{hint}: ");
        var input = Console.ReadLine()?.Trim();
        return input is "" && defaultValue is not null ? defaultValue : input;
    }

    private static string? Choose(string heading, (string Key, string Label)[] options, string defaultKey)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[bold yellow]{Markup.Escape(heading)}[/]");
        foreach (var (key, label) in options)
        {
            var marker = key == defaultKey ? " [grey](default)[/]" : "";
            AnsiConsole.MarkupLine($"  [cyan]{key}[/]. {Markup.Escape(label)}{marker}");
        }

        var keys = options.Select(option => option.Key).ToArray();
        while (true)
        {
            var choice = Prompt("Choose an option", defaultKey);
            if (choice is null || keys.Contains(choice))
            {
                return choice;
            }

            AnsiConsole.MarkupLine($"[red]Enter {string.Join(", ", keys[..^1])} or {keys[^1]}.[/]");
        }
    }
}
