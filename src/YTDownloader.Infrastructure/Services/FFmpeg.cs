using System.ComponentModel;
using System.Diagnostics;

namespace YTDownloader.Infrastructure.Services;

public static class FFmpeg
{
    public static async Task<bool> IsAvailableAsync()
    {
        try
        {
            await RunAsync(["-version"]);
            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return false;
        }
    }

    internal static async Task RunAsync(IEnumerable<string> arguments)
    {
        var startInfo = new ProcessStartInfo("ffmpeg")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start FFmpeg.");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        await output;
        var errorText = await errors;

        if (process.ExitCode != 0)
        {
            throw new IOException($"FFmpeg exited with code {process.ExitCode}. {errorText.Trim()}");
        }
    }
}
