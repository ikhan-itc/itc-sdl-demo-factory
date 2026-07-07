using System.Diagnostics;
using System.Globalization;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Functions.Services;

public class SpeechService(ILogger<SpeechService> logger)
{
    private static readonly string EdgeTtsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        @"Python\Python314\Scripts\edge-tts.exe");
    private const string Voice = "en-US-AriaNeural";

    // Microsoft Edge "read aloud" neural TTS endpoint (keyless, same as edge-tts CLI).
    private const string TrustedClientToken = "6A5AA1D4EAFF4E9FB37E23D68491D6F4";
    private const string ChromiumFullVersion = "143.0.3650.75";
    private const string ChromiumMajorVersion = "143";
    private const long WinEpochSeconds = 11644473600L;

    public async Task<byte[]> GenerateSpeechAsync(string text)
    {
        // 1. Native neural TTS over WebSocket — keyless and works on Azure (no Python needed).
        try
        {
            var mp3 = await GenerateWithEdgeWebSocketAsync(text);
            if (mp3 is { Length: > 0 })
            {
                var wav = await ConvertMp3ToWavAsync(mp3);
                if (wav is { Length: > 0 }) return wav;
                return mp3;
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning("Native neural TTS failed: {Msg}", ex.Message);
        }

        // 2. Local edge-tts CLI (developer machines with the Python package installed).
        if (File.Exists(EdgeTtsPath))
        {
            var result = await GenerateWithEdgeTts(text);
            if (result != null) return result;
        }

        // 3. SAPI is Windows-only and depends on speech registry tokens that are not
        // available in server/sandboxed environments. Guard it so a missing engine
        // degrades gracefully instead of throwing NullReferenceException.
        if (OperatingSystem.IsWindows())
        {
            try
            {
                logger.LogWarning("Neural TTS unavailable, falling back to SAPI");
                var sapi = GenerateWithSapi(text);
                if (sapi.Length > 0) return sapi;
            }
            catch (Exception ex)
            {
                logger.LogWarning("SAPI speech synthesis unavailable: {Msg}", ex.Message);
            }
        }

        // 4. Final fallback: produce silent audio sized to the text so the pipeline can
        // still render a video instead of failing outright.
        logger.LogWarning("No TTS engine available; generating silent narration audio");
        return await GenerateSilentAudioAsync(text);
    }

    private async Task<byte[]?> GenerateWithEdgeWebSocketAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        // The service intermittently drops rapid consecutive connections, so retry with backoff.
        const int maxAttempts = 4;
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                var audio = await SynthesizeOnceAsync(text);
                if (audio is { Length: > 0 }) return audio;
            }
            catch (Exception ex)
            {
                logger.LogWarning("Native TTS attempt {Attempt}/{Max} failed: {Msg}", attempt, maxAttempts, ex.Message);
            }

            if (attempt < maxAttempts)
                await Task.Delay(TimeSpan.FromMilliseconds(500 * attempt));
        }
        return null;
    }

    private async Task<byte[]?> SynthesizeOnceAsync(string text)
    {
        var connectId = Guid.NewGuid().ToString("N");
        var gec = GenerateSecMsGec();
        var url =
            $"wss://speech.platform.bing.com/consumer/speech/synthesize/readaloud/edge/v1" +
            $"?TrustedClientToken={TrustedClientToken}" +
            $"&ConnectionId={connectId}" +
            $"&Sec-MS-GEC={gec}" +
            $"&Sec-MS-GEC-Version=1-{ChromiumFullVersion}";

        using var ws = new ClientWebSocket();
        try { ws.Options.DangerousDeflateOptions = new WebSocketDeflateOptions(); } catch { }
        ws.Options.SetRequestHeader("Pragma", "no-cache");
        ws.Options.SetRequestHeader("Cache-Control", "no-cache");
        ws.Options.SetRequestHeader("Origin", "chrome-extension://jdiccldimpdaibmpdkjnbmckianbfold");
        ws.Options.SetRequestHeader("Accept-Encoding", "gzip, deflate, br, zstd");
        ws.Options.SetRequestHeader("Accept-Language", "en-US,en;q=0.9");
        ws.Options.SetRequestHeader("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) " +
            $"Chrome/{ChromiumMajorVersion}.0.0.0 Safari/537.36 Edg/{ChromiumMajorVersion}.0.0.0");
        ws.Options.SetRequestHeader("Cookie", $"muid={RandomHex(16)};");

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            await ws.ConnectAsync(new Uri(url), cts.Token);

            // Send audio output configuration.
            var config =
                $"X-Timestamp:{DateToString()}\r\n" +
                "Content-Type:application/json; charset=utf-8\r\n" +
                "Path:speech.config\r\n\r\n" +
                "{\"context\":{\"synthesis\":{\"audio\":{\"metadataoptions\":{" +
                "\"sentenceBoundaryEnabled\":\"false\",\"wordBoundaryEnabled\":\"false\"}," +
                "\"outputFormat\":\"audio-24khz-48kbitrate-mono-mp3\"}}}}\r\n";
            await SendTextAsync(ws, config, cts.Token);

            // Send the SSML request.
            var ssml =
                "<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='en-US'>" +
                $"<voice name='{Voice}'>" +
                "<prosody pitch='+0Hz' rate='+0%' volume='+0%'>" +
                EscapeXml(text) +
                "</prosody></voice></speak>";
            var ssmlMessage =
                $"X-RequestId:{Guid.NewGuid():N}\r\n" +
                "Content-Type:application/ssml+xml\r\n" +
                $"X-Timestamp:{DateToString()}Z\r\n" +
                "Path:ssml\r\n\r\n" +
                ssml;
            await SendTextAsync(ws, ssmlMessage, cts.Token);

            // Receive audio frames until turn.end.
            var audio = new MemoryStream();
            var buffer = new byte[16384];
            var message = new MemoryStream();
            while (ws.State == WebSocketState.Open)
            {
                message.SetLength(0);
                WebSocketReceiveResult result;
                do
                {
                    result = await ws.ReceiveAsync(buffer, cts.Token);
                    if (result.MessageType == WebSocketMessageType.Close)
                        return audio.Length > 0 ? audio.ToArray() : null;
                    message.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);

                var data = message.ToArray();
                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var textMsg = Encoding.UTF8.GetString(data);
                    if (textMsg.Contains("Path:turn.end"))
                        break;
                }
                else if (result.MessageType == WebSocketMessageType.Binary && data.Length >= 2)
                {
                    // First two bytes (big-endian) = header length; audio follows the header.
                    int headerLength = (data[0] << 8) | data[1];
                    if (headerLength <= data.Length - 2)
                    {
                        var headerText = Encoding.ASCII.GetString(data, 2, headerLength);
                        if (headerText.Contains("Path:audio"))
                        {
                            int audioStart = 2 + headerLength;
                            if (audioStart < data.Length)
                                audio.Write(data, audioStart, data.Length - audioStart);
                        }
                    }
                }
            }

            if (audio.Length == 0) return null;
            logger.LogInformation("Native neural TTS generated {Size} bytes (MP3)", audio.Length);
            return audio.ToArray();
        }
        finally
        {
            // Best-effort close; abort if it doesn't complete quickly to avoid lingering sockets.
            try
            {
                if (ws.State == WebSocketState.Open)
                {
                    using var closeCts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                    await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, closeCts.Token);
                }
            }
            catch { ws.Abort(); }
        }
    }

    private static async Task SendTextAsync(ClientWebSocket ws, string message, CancellationToken ct)
    {
        var bytes = Encoding.UTF8.GetBytes(message);
        await ws.SendAsync(bytes, WebSocketMessageType.Text, true, ct);
    }

    private static string GenerateSecMsGec()
    {
        // Replicates edge-tts DRM: Windows file-time ticks rounded down to 5 minutes,
        // concatenated with the trusted client token, SHA-256, uppercase hex.
        double ticks = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
        ticks += WinEpochSeconds;
        ticks -= ticks % 300.0;
        ticks *= 1e9 / 100.0;
        var toHash = ticks.ToString("F0", CultureInfo.InvariantCulture) + TrustedClientToken;
        var hash = SHA256.HashData(Encoding.ASCII.GetBytes(toHash));
        return Convert.ToHexString(hash);
    }

    private static string DateToString() =>
        DateTime.UtcNow.ToString("ddd MMM dd yyyy HH:mm:ss 'GMT+0000 (Coordinated Universal Time)'",
            CultureInfo.InvariantCulture);

    private static string RandomHex(int bytes)
    {
        var buf = new byte[bytes];
        RandomNumberGenerator.Fill(buf);
        return Convert.ToHexString(buf);
    }

    private static string EscapeXml(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private async Task<byte[]?> ConvertMp3ToWavAsync(byte[] mp3)
    {
        var ffmpeg = FFmpegHelper.FindFFmpeg();
        if (ffmpeg == null) return null;

        var tempMp3 = Path.Combine(Path.GetTempPath(), $"tts_{Guid.NewGuid():N}.mp3");
        var tempWav = Path.ChangeExtension(tempMp3, ".wav");
        try
        {
            await File.WriteAllBytesAsync(tempMp3, mp3);
            await FFmpegHelper.RunAsync(ffmpeg,
                $"-y -i \"{tempMp3}\" -ar 44100 -ac 2 -sample_fmt s16 \"{tempWav}\"",
                logger, "convert neural TTS to WAV");
            return File.Exists(tempWav) ? await File.ReadAllBytesAsync(tempWav) : null;
        }
        finally
        {
            TryDelete(tempMp3);
            TryDelete(tempWav);
        }
    }

    private async Task<byte[]> GenerateSilentAudioAsync(string text)
    {
        // Approximate natural narration duration (~15 chars/sec), clamped to a sane range.
        var seconds = Math.Clamp(text.Length / 15.0, 2.0, 30.0);
        var ffmpeg = FFmpegHelper.FindFFmpeg();
        if (ffmpeg == null)
        {
            logger.LogWarning("FFmpeg not found; returning empty audio buffer");
            return [];
        }

        var tempWav = Path.Combine(Path.GetTempPath(), $"silence_{Guid.NewGuid():N}.wav");
        try
        {
            await FFmpegHelper.RunAsync(ffmpeg,
                $"-y -f lavfi -i anullsrc=r=44100:cl=stereo -t {seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)} -sample_fmt s16 \"{tempWav}\"",
                logger, "generate silent narration");
            return File.Exists(tempWav) ? await File.ReadAllBytesAsync(tempWav) : [];
        }
        finally
        {
            TryDelete(tempWav);
        }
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

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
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
