using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Functions.Services;

public static class FFmpegHelper
{
    public static string? FindFFmpeg()
    {
        var exe = OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";
        var candidates = new List<string>
        {
            // Bundled with the app (works on Azure Functions where FFmpeg isn't preinstalled).
            Path.Combine(AppContext.BaseDirectory, "tools", exe),
            Path.Combine(AppContext.BaseDirectory, exe),
            "ffmpeg",
            @"C:\ffmpeg\bin\ffmpeg.exe",
            @"C:\ProgramData\chocolatey\bin\ffmpeg.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Microsoft\WinGet\Links\ffmpeg.exe"),
        };

        // Azure Functions app content root (HOME\site\wwwroot\tools).
        var home = Environment.GetEnvironmentVariable("HOME");
        if (!string.IsNullOrEmpty(home))
            candidates.Add(Path.Combine(home, "site", "wwwroot", "tools", exe));

        var wingetPkgs = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\WinGet\Packages");
        if (Directory.Exists(wingetPkgs))
        {
            try
            {
                var found = Directory.GetFiles(wingetPkgs, "ffmpeg.exe", SearchOption.AllDirectories).FirstOrDefault();
                if (found != null) candidates.Add(found);
            }
            catch { }
        }

        foreach (var path in candidates)
        {
            try
            {
                var psi = new ProcessStartInfo(path, "-version")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var proc = Process.Start(psi);
                proc?.WaitForExit(3000);
                if (proc?.ExitCode == 0) return path;
            }
            catch { }
        }

        return null;
    }

    public static async Task RunAsync(string ffmpegPath, string args, ILogger? logger = null, string? description = null)
    {
        logger?.LogInformation("FFmpeg [{Desc}]: {Args}", description ?? "run", args);
        var psi = new ProcessStartInfo(ffmpegPath, args)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi)!;
        var stderrTask = proc.StandardError.ReadToEndAsync();
        var stdoutTask = proc.StandardOutput.ReadToEndAsync();
        await proc.WaitForExitAsync();
        var stderr = await stderrTask;
        await stdoutTask;

        if (proc.ExitCode != 0)
            logger?.LogError("FFmpeg failed [{Desc}] (exit {Code}): {Stderr}", description, proc.ExitCode, stderr);
    }

    public static async Task<double> GetDurationAsync(string ffmpegPath, string audioPath)
    {
        var ffprobe = ffmpegPath.Replace("ffmpeg.exe", "ffprobe.exe").Replace("ffmpeg", "ffprobe");
        var psi = new ProcessStartInfo(ffprobe,
            $"-v error -show_entries format=duration -of csv=p=0 \"{audioPath}\"")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi)!;
        var outputTask = proc.StandardOutput.ReadToEndAsync();
        var stderrTask = proc.StandardError.ReadToEndAsync();
        await proc.WaitForExitAsync();
        var output = await outputTask;
        await stderrTask;

        return double.TryParse(output.Trim(), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 5.0;
    }
}
