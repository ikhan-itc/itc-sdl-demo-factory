using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Functions.Services;

public class SpeechService(ILogger<SpeechService> logger)
{
    private static readonly string EdgeTtsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        @"Python\Python314\Scripts\edge-tts.exe");
    private const string Voice = "en-US-AriaNeural";

    public async Task<byte[]> GenerateSpeechAsync(string text)
    {
        if (File.Exists(EdgeTtsPath))
        {
            var result = await GenerateWithEdgeTts(text);
            if (result != null) return result;
        }

        logger.LogWarning("edge-tts not available, falling back to SAPI");
        return GenerateWithSapi(text);
    }

    private async Task<byte[]?> GenerateWithEdgeTts(string text)
    {
        var tempMp3 = Path.Combine(Path.GetTempPath(), $"tts_{Guid.NewGuid():N}.mp3");
        var tempWav = Path.ChangeExtension(tempMp3, ".wav");
        try
        {
            var psi = new ProcessStartInfo(EdgeTtsPath,
                $"--text \"{text.Replace("\"", "'")}\" --voice {Voice} --write-media \"{tempMp3}\"")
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
            var err = await stderrTask;
            await stdoutTask;

            if (proc.ExitCode != 0 || !File.Exists(tempMp3))
            {
                logger.LogWarning("edge-tts failed: {Err}", err);
                return null;
            }

            var ffmpeg = FFmpegHelper.FindFFmpeg();
            if (ffmpeg != null)
            {
                var wavPsi = new ProcessStartInfo(ffmpeg,
                    $"-y -i \"{tempMp3}\" -ar 44100 -ac 2 -sample_fmt s16 \"{tempWav}\"")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var wavProc = Process.Start(wavPsi)!;
                await wavProc.StandardError.ReadToEndAsync();
                await wavProc.StandardOutput.ReadToEndAsync();
                await wavProc.WaitForExitAsync();

                if (File.Exists(tempWav))
                {
                    var wavData = await File.ReadAllBytesAsync(tempWav);
                    logger.LogInformation("Neural TTS generated {Size} bytes", wavData.Length);
                    return wavData;
                }
            }

            var mp3Data = await File.ReadAllBytesAsync(tempMp3);
            logger.LogInformation("Neural TTS generated {Size} bytes (MP3)", mp3Data.Length);
            return mp3Data;
        }
        catch (Exception ex)
        {
            logger.LogWarning("edge-tts error: {Msg}", ex.Message);
            return null;
        }
        finally
        {
            TryDelete(tempMp3);
            TryDelete(tempWav);
        }
    }

    private byte[] GenerateWithSapi(string text)
    {
        using var synth = new System.Speech.Synthesis.SpeechSynthesizer();
        using var ms = new MemoryStream();
        synth.SetOutputToWaveStream(ms);
        synth.Speak(text);
        return ms.ToArray();
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}
