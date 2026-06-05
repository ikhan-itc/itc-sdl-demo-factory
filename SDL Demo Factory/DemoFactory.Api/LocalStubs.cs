using System.Diagnostics;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using A = DocumentFormat.OpenXml.Drawing;
using DemoFactory.Core.Interfaces;
using DemoFactory.Core.Models;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Api;

/// <summary>Local speech service using Microsoft Edge neural TTS — produces natural human-like audio.</summary>
public class StubSpeechService : ISpeechService
{
    private readonly ILogger<StubSpeechService> _logger;
    private static readonly string EdgeTtsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        @"Python\Python314\Scripts\edge-tts.exe");
    private const string Voice = "en-US-AriaNeural";

    public StubSpeechService(ILogger<StubSpeechService> logger) => _logger = logger;

    public async Task<byte[]> GenerateSpeechAsync(string ssml)
    {
        var plainText = StripSsmlToText(ssml);

        // Try edge-tts neural voice first
        if (File.Exists(EdgeTtsPath))
        {
            var result = await GenerateWithEdgeTts(plainText);
            if (result != null)
                return result;
        }

        // Fallback to Windows SAPI
        _logger.LogWarning("edge-tts not available, falling back to Windows SAPI");
        return GenerateWithSapi(plainText);
    }

    private async Task<byte[]?> GenerateWithEdgeTts(string text)
    {
        var tempMp3 = Path.Combine(Path.GetTempPath(), $"tts_{Guid.NewGuid():N}.mp3");
        var tempWav = Path.ChangeExtension(tempMp3, ".wav");
        try
        {
            // Generate MP3 with edge-tts
            var psi = new ProcessStartInfo(EdgeTtsPath,
                $"--text \"{text.Replace("\"", "'")}\" --voice {Voice} --write-media \"{tempMp3}\"")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var proc = Process.Start(psi)!;
            await proc.WaitForExitAsync();

            if (proc.ExitCode != 0 || !File.Exists(tempMp3))
            {
                var err = await proc.StandardError.ReadToEndAsync();
                _logger.LogWarning("edge-tts failed: {Err}", err);
                return null;
            }

            // Convert MP3 to WAV using FFmpeg (pipeline expects WAV) — 44100Hz stereo for browser compatibility
            var ffmpeg = FindFFmpeg();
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
                await wavProc.WaitForExitAsync();

                if (File.Exists(tempWav))
                {
                    var wavData = await File.ReadAllBytesAsync(tempWav);
                    _logger.LogInformation("Neural TTS ({Voice}) generated {Size} bytes of audio",
                        Voice, wavData.Length);
                    return wavData;
                }
            }

            // If no FFmpeg, return MP3 directly (some downstream steps may still work)
            var mp3Data = await File.ReadAllBytesAsync(tempMp3);
            _logger.LogInformation("Neural TTS ({Voice}) generated {Size} bytes (MP3)", Voice, mp3Data.Length);
            return mp3Data;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("edge-tts error: {Msg}", ex.Message);
            return null;
        }
        finally
        {
            if (File.Exists(tempMp3)) try { File.Delete(tempMp3); } catch { }
            if (File.Exists(tempWav)) try { File.Delete(tempWav); } catch { }
        }
    }

    private byte[] GenerateWithSapi(string text)
    {
        using var synth = new System.Speech.Synthesis.SpeechSynthesizer();
        using var stream = new MemoryStream();
        synth.SetOutputToWaveStream(stream);
        synth.Speak(text);
        var data = stream.ToArray();
        _logger.LogInformation("Windows SAPI TTS generated {Size} bytes of audio", data.Length);
        return data;
    }

    private static string? FindFFmpeg()
    {
        var wingetPkgs = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\WinGet\Packages");
        if (Directory.Exists(wingetPkgs))
        {
            try
            {
                var found = Directory.GetFiles(wingetPkgs, "ffmpeg.exe", SearchOption.AllDirectories).FirstOrDefault();
                if (found != null) return found;
            }
            catch { }
        }
        return null;
    }

    private static string StripSsmlToText(string ssml)
    {
        var text = Regex.Replace(ssml, "<[^>]+>", " ");
        text = Regex.Replace(text, @"\s+", " ").Trim();
        return text;
    }
}

/// <summary>Stub audio storage that writes to local disk instead of Azure Blob.</summary>
public class StubAudioStorageService : IAudioStorageService
{
    private readonly ILogger<StubAudioStorageService> _logger;
    private readonly string _basePath;

    public StubAudioStorageService(string basePath, ILogger<StubAudioStorageService> logger)
    {
        _basePath = basePath;
        _logger = logger;
    }

    public Task<string> UploadAudioAsync(string slideId, byte[] audioData)
    {
        var dir = Path.Combine(_basePath, "audio", slideId);
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"{DateTime.UtcNow:yyyyMMddHHmmss}.wav");
        File.WriteAllBytes(filePath, audioData);
        _logger.LogInformation("[STUB] Audio saved locally: {Path} ({Size} bytes)", filePath, audioData.Length);
        return Task.FromResult(filePath);
    }

    public Task<byte[]> DownloadAudioAsync(string blobUri)
    {
        return Task.FromResult(File.ReadAllBytes(blobUri));
    }
}

/// <summary>Stub Dataverse service that stores timings in-memory for local testing.</summary>
public class StubDataverseService : IDataverseService
{
    private readonly ILogger<StubDataverseService> _logger;
    private readonly Dictionary<string, TimingMap> _store = new();

    public StubDataverseService(ILogger<StubDataverseService> logger) => _logger = logger;

    public Task SaveTimingAsync(TimingMap timing)
    {
        _store[timing.SlideId] = timing;
        _logger.LogInformation("[STUB] Timing saved in-memory for slide {SlideId} ({Count} cues)",
            timing.SlideId, timing.CueTimings.Count);
        return Task.CompletedTask;
    }

    public Task<TimingMap?> GetTimingAsync(string slideId)
    {
        _store.TryGetValue(slideId, out var timing);
        return Task.FromResult(timing);
    }

    public Task<List<TimingMap>> GetAllTimingsAsync(string deckId)
    {
        return Task.FromResult(_store.Values.ToList());
    }
}

/// <summary>Video export service that renders PPTX slides into an MP4 with per-slide TTS audio using FFmpeg.</summary>
public class StubVideoExportService : IVideoExportService
{
    private readonly ILogger<StubVideoExportService> _logger;

    public StubVideoExportService(ILogger<StubVideoExportService> logger) => _logger = logger;

    public async Task<string> ExportVideoAsync(string pptxPath, IEnumerable<string> audioFiles, string outputPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

        var audioList = audioFiles.ToList();
        var ffmpegPath = FindFFmpeg();
        if (ffmpegPath == null)
        {
            _logger.LogWarning("FFmpeg not found.");
            return outputPath;
        }

        var tempDir = Path.Combine(Path.GetDirectoryName(outputPath)!, "video_temp");
        Directory.CreateDirectory(tempDir);

        try
        {
            // Step 1: Export actual slides as PNG using PowerPoint COM
            var slideImages = ExportSlidesAsPng(pptxPath, tempDir);
            _logger.LogInformation("Exported {Count} slide images from PowerPoint", slideImages.Count);

            // Fallback: if PowerPoint export failed, use OpenXml text rendering
            if (slideImages.Count == 0)
            {
                _logger.LogWarning("PowerPoint export failed, falling back to text-rendered slides");
                var slideContents = ExtractSlideContents(pptxPath);
                slideImages = RenderSlideImages(slideContents, tempDir);
            }

            // Step 2: Fix audio files — replace invalid/empty ones with generated silence
            var validAudioList = new List<string>();
            for (int i = 0; i < audioList.Count; i++)
            {
                var audioPath = audioList[i];
                if (File.Exists(audioPath) && new FileInfo(audioPath).Length > 100)
                {
                    validAudioList.Add(audioPath);
                }
                else
                {
                    // Generate 3-second silence WAV for this slide
                    var silencePath = Path.Combine(tempDir, $"silence_{i}.wav");
                    await GenerateSilence(ffmpegPath, silencePath, 3.0);
                    validAudioList.Add(silencePath);
                    _logger.LogWarning("Slide {Num}: empty audio replaced with silence", i + 1);
                }
            }

            // Step 3: Generate SRT subtitles from slide narrations
            var srtPath = Path.ChangeExtension(outputPath, ".srt");
            var narrations = ExtractNarrations(pptxPath);
            await GenerateSrtSubtitles(ffmpegPath, validAudioList, narrations, srtPath);

            // Step 4: Create per-slide video segments using actual slide PNGs + audio
            var segments = new List<string>();
            for (int i = 0; i < validAudioList.Count; i++)
            {
                var segPath = Path.Combine(tempDir, $"segment_{i}.mp4");
                var imagePath = i < slideImages.Count ? slideImages[i] : slideImages[^1];

                var args = $"-y -loop 1 -i \"{imagePath}\" -i \"{validAudioList[i]}\" " +
                           $"-vf \"scale=1920:1080:force_original_aspect_ratio=decrease,pad=1920:1080:(ow-iw)/2:(oh-ih)/2:color=black\" " +
                           $"-c:v libx264 -preset ultrafast -tune stillimage -pix_fmt yuv420p " +
                           $"-c:a aac -b:a 192k -ar 44100 -ac 2 -shortest -movflags +faststart \"{segPath}\"";
                await RunFFmpeg(ffmpegPath, args, $"slide {i + 1} segment");

                if (File.Exists(segPath) && new FileInfo(segPath).Length > 0)
                    segments.Add(segPath);
            }

            if (segments.Count == 0)
            {
                _logger.LogWarning("No video segments created.");
                return outputPath;
            }

            // Step 5: Concatenate all segments into final MP4 (without subtitles first)
            var rawMp4 = Path.Combine(tempDir, "raw_concat.mp4");
            if (segments.Count == 1)
            {
                File.Copy(segments[0], rawMp4, true);
            }
            else
            {
                await ConcatenateSegments(ffmpegPath, segments, tempDir, rawMp4);
            }

            // Step 6: Burn subtitles into final video if SRT exists, normalize audio with loudnorm for clear playback
            if (File.Exists(srtPath) && File.Exists(rawMp4))
            {
                var srtPathEscaped = srtPath.Replace("\\", "/").Replace(":", "\\:");
                var args = $"-y -i \"{rawMp4}\" " +
                           $"-vf \"subtitles='{srtPathEscaped}':force_style='FontName=Segoe UI,FontSize=22,PrimaryColour=&H00FFFFFF,OutlineColour=&H00000000,Outline=2,Shadow=1,MarginV=30'\" " +
                           $"-af loudnorm=I=-14:TP=-2:LRA=7 " +
                           $"-c:v libx264 -preset fast -crf 23 -c:a aac -b:a 192k -ar 44100 -ac 2 -movflags +faststart \"{outputPath}\"";
                await RunFFmpeg(ffmpegPath, args, "burn subtitles + loudnorm");

                if (!File.Exists(outputPath) || new FileInfo(outputPath).Length == 0)
                {
                    // Subtitle burn failed — use raw video with normalized audio
                    var args2 = $"-y -i \"{rawMp4}\" -af loudnorm=I=-14:TP=-2:LRA=7 -c:v copy -c:a aac -b:a 192k -ar 44100 -ac 2 -movflags +faststart \"{outputPath}\"";
                    await RunFFmpeg(ffmpegPath, args2, "loudnorm audio");
                    _logger.LogWarning("Subtitle burn failed, using video without subtitles");
                }
            }
            else if (File.Exists(rawMp4))
            {
                // No subtitles — just normalize audio with loudnorm
                var args = $"-y -i \"{rawMp4}\" -af loudnorm=I=-14:TP=-2:LRA=7 -c:v copy -c:a aac -b:a 192k -ar 44100 -ac 2 -movflags +faststart \"{outputPath}\"";
                await RunFFmpeg(ffmpegPath, args, "loudnorm audio");
            }

            // Also save a version without subtitles for the subtitle toggle
            var noSubPath = Path.Combine(Path.GetDirectoryName(outputPath)!,
                Path.GetFileNameWithoutExtension(outputPath) + "_nosub.mp4");
            if (File.Exists(rawMp4))
                File.Copy(rawMp4, noSubPath, true);

            if (File.Exists(outputPath))
            {
                _logger.LogInformation("MP4 created: {Path} ({Size} bytes, {Slides} slides)",
                    outputPath, new FileInfo(outputPath).Length, segments.Count);
            }
        }
        finally
        {
            try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); }
            catch { /* temp cleanup best-effort */ }
        }

        return outputPath;
    }

    private async Task GenerateSilence(string ffmpegPath, string outputPath, double seconds)
    {
        var args = $"-y -f lavfi -i anullsrc=r=44100:cl=stereo -t {seconds} \"{outputPath}\"";
        await RunFFmpeg(ffmpegPath, args, "generate silence");
    }

    // ─── Subtitle generation ────────────────────────────────────────────

    private List<string> ExtractNarrations(string pptxPath)
    {
        var narrations = new List<string>();
        try
        {
            using var doc = PresentationDocument.Open(pptxPath, false);
            var presPart = doc.PresentationPart;
            if (presPart?.Presentation.SlideIdList == null) return narrations;

            foreach (var slideId in presPart.Presentation.SlideIdList.Elements<DocumentFormat.OpenXml.Presentation.SlideId>())
            {
                var slidePart = (SlidePart)presPart.GetPartById(slideId.RelationshipId!);

                // First try speaker notes (real narration content)
                var notesPart = slidePart.NotesSlidePart;
                string notesText = "";
                if (notesPart != null)
                {
                    // Extract notes but filter out the slide number placeholder
                    var notesShapes = notesPart.NotesSlide?.CommonSlideData?.ShapeTree?
                        .Elements<DocumentFormat.OpenXml.Presentation.Shape>().ToList()
                        ?? new List<DocumentFormat.OpenXml.Presentation.Shape>();
                    var notesParagraphs = new List<string>();
                    foreach (var shape in notesShapes)
                    {
                        var name = shape.NonVisualShapeProperties?.NonVisualDrawingProperties?.Name?.Value ?? "";
                        // Skip the slide number placeholder in notes
                        if (name.Contains("Slide Number", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains("slide image", StringComparison.OrdinalIgnoreCase))
                            continue;
                        var textBody = shape.TextBody;
                        if (textBody == null) continue;
                        var paragraphs = textBody.Elements<A.Paragraph>()
                            .Select(p => string.Concat(p.Elements<A.Run>().Select(r => r.Text?.Text ?? "")))
                            .Where(t => !string.IsNullOrWhiteSpace(t) && t.Trim().Length > 2 && !int.TryParse(t.Trim(), out _));
                        notesParagraphs.AddRange(paragraphs);
                    }
                    notesText = string.Join(". ", notesParagraphs).Trim();
                }

                // If notes have real content (>20 chars), use them
                if (notesText.Length > 20)
                {
                    narrations.Add(notesText);
                    continue;
                }

                // Otherwise, generate presenter-style narration from slide content
                var shapes = slidePart.Slide.CommonSlideData?.ShapeTree?
                    .Elements<DocumentFormat.OpenXml.Presentation.Shape>().ToList()
                    ?? new List<DocumentFormat.OpenXml.Presentation.Shape>();

                string title = "";
                var bullets = new List<string>();

                foreach (var shape in shapes)
                {
                    var name = shape.NonVisualShapeProperties?.NonVisualDrawingProperties?.Name?.Value ?? "";
                    if (name.Contains("notes", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.Contains("Slide Number", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.Contains("Date", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.Contains("Footer", StringComparison.OrdinalIgnoreCase)) continue;

                    var textBody = shape.TextBody;
                    if (textBody == null) continue;

                    var paragraphs = textBody.Elements<A.Paragraph>()
                        .Select(p => string.Concat(p.Elements<A.Run>().Select(r => r.Text?.Text ?? "")))
                        .Where(t => !string.IsNullOrWhiteSpace(t) && t.Trim().Length > 2 && !int.TryParse(t.Trim(), out _))
                        .ToList();

                    if (paragraphs.Count == 0) continue;

                    if (string.IsNullOrEmpty(title) &&
                        (name.Contains("title", StringComparison.OrdinalIgnoreCase) ||
                         name.Contains("Title", StringComparison.Ordinal)))
                    {
                        title = paragraphs[0];
                        bullets.AddRange(paragraphs.Skip(1));
                    }
                    else
                    {
                        bullets.AddRange(paragraphs);
                    }
                }

                // Generate natural presentation narration
                narrations.Add(GeneratePresenterNarration(title, bullets));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Could not extract narrations for subtitles: {Msg}", ex.Message);
        }
        return narrations;
    }

    /// <summary>Generates a natural presenter-style narration from extracted slide content.</summary>
    private static string GeneratePresenterNarration(string title, List<string> bullets)
    {
        var parts = new List<string>();
        bool hasTitle = !string.IsNullOrWhiteSpace(title) && title.Length > 2 && !int.TryParse(title, out _);
        var validBullets = bullets.Where(b => b.Trim().Length > 2).Take(6).ToList();

        if (hasTitle && validBullets.Count > 0)
        {
            parts.Add($"Let's look at {title}.");
            if (validBullets.Count == 1)
            {
                parts.Add(validBullets[0].TrimEnd('.') + ".");
            }
            else
            {
                parts.Add("The key points are:");
                foreach (var b in validBullets)
                    parts.Add(b.TrimEnd('.') + ".");
            }
        }
        else if (hasTitle)
        {
            parts.Add($"Now, let's discuss {title}.");
        }
        else if (validBullets.Count > 0)
        {
            foreach (var b in validBullets)
                parts.Add(b.TrimEnd('.') + ".");
        }
        else
        {
            parts.Add("Moving on to the next section.");
        }

        return string.Join(" ", parts);
    }

    private async Task GenerateSrtSubtitles(string ffmpegPath, List<string> audioFiles, List<string> narrations, string srtPath)
    {
        var srt = new System.Text.StringBuilder();
        double currentTime = 0;
        int subIndex = 1;

        for (int i = 0; i < audioFiles.Count; i++)
        {
            // Get audio duration using ffprobe
            var duration = await GetAudioDuration(ffmpegPath, audioFiles[i]);
            if (duration <= 0) duration = 3.0;

            var narration = i < narrations.Count ? narrations[i] : "";
            if (string.IsNullOrWhiteSpace(narration))
            {
                currentTime += duration;
                continue;
            }

            // Split long narrations into chunks of ~80 chars for subtitle readability
            var chunks = SplitForSubtitles(narration, 80);
            double chunkDuration = duration / Math.Max(chunks.Count, 1);

            foreach (var chunk in chunks)
            {
                var startTs = FormatSrtTime(currentTime);
                var endTs = FormatSrtTime(currentTime + chunkDuration);

                srt.AppendLine($"{subIndex}");
                srt.AppendLine($"{startTs} --> {endTs}");
                srt.AppendLine(chunk);
                srt.AppendLine();

                currentTime += chunkDuration;
                subIndex++;
            }
        }

        if (srt.Length > 0)
        {
            File.WriteAllText(srtPath, srt.ToString(), System.Text.Encoding.UTF8);
            _logger.LogInformation("SRT subtitles generated: {Path} ({Count} entries)", srtPath, subIndex - 1);
        }
    }

    private async Task<double> GetAudioDuration(string ffmpegPath, string audioPath)
    {
        var ffprobePath = Path.Combine(Path.GetDirectoryName(ffmpegPath)!, "ffprobe.exe");
        if (!File.Exists(ffprobePath)) ffprobePath = ffmpegPath.Replace("ffmpeg.exe", "ffprobe.exe");
        if (!File.Exists(ffprobePath)) return 5.0; // default fallback

        var psi = new ProcessStartInfo(ffprobePath,
            $"-v error -show_entries format=duration -of default=noprint_wrappers=1:nokey=1 \"{audioPath}\"")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var proc = Process.Start(psi)!;
            var output = await proc.StandardOutput.ReadToEndAsync();
            await proc.WaitForExitAsync();
            if (double.TryParse(output.Trim(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var dur))
                return dur;
        }
        catch { }
        return 5.0;
    }

    private static string FormatSrtTime(double seconds)
    {
        var ts = TimeSpan.FromSeconds(seconds);
        return $"{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2},{ts.Milliseconds:D3}";
    }

    private static List<string> SplitForSubtitles(string text, int maxLen)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) return result;

        // Split by sentences first
        var sentences = text.Split(new[] { ". ", "! ", "? " }, StringSplitOptions.RemoveEmptyEntries);
        var current = "";

        foreach (var sentence in sentences)
        {
            var s = sentence.Trim();
            if (s.Length == 0) continue;

            if (current.Length + s.Length + 2 <= maxLen)
            {
                current = string.IsNullOrEmpty(current) ? s : current + ". " + s;
            }
            else
            {
                if (!string.IsNullOrEmpty(current))
                    result.Add(current);
                // If single sentence is too long, split by words
                if (s.Length > maxLen)
                {
                    var words = s.Split(' ');
                    current = "";
                    foreach (var w in words)
                    {
                        if (current.Length + w.Length + 1 <= maxLen)
                            current = string.IsNullOrEmpty(current) ? w : current + " " + w;
                        else
                        {
                            if (!string.IsNullOrEmpty(current)) result.Add(current);
                            current = w;
                        }
                    }
                }
                else
                {
                    current = s;
                }
            }
        }
        if (!string.IsNullOrEmpty(current)) result.Add(current);
        if (result.Count == 0 && !string.IsNullOrWhiteSpace(text))
            result.Add(text.Length > maxLen ? text[..maxLen] : text);
        return result;
    }

    // ─── PowerPoint COM slide export ─────────────────────────────────

    private List<string> ExportSlidesAsPng(string pptxPath, string tempDir)
    {
        var images = new List<string>();
        dynamic? pptApp = null;
        dynamic? pres = null;

        try
        {
            var pptType = Type.GetTypeFromProgID("PowerPoint.Application");
            if (pptType == null) return images;

            pptApp = Activator.CreateInstance(pptType);
            pptApp.Visible = 0; // MsoTriState.msoFalse — run hidden

            // Open the PPTX read-only, without a window
            pres = pptApp.Presentations.Open(
                Path.GetFullPath(pptxPath),
                1,  // ReadOnly = msoTrue
                0,  // Untitled = msoFalse
                0   // WithWindow = msoFalse
            );

            int slideCount = pres.Slides.Count;
            _logger.LogInformation("PowerPoint opened: {Path} ({Count} slides)", pptxPath, slideCount);

            // Export each slide as PNG (1920x1080)
            for (int i = 1; i <= slideCount; i++)
            {
                var pngPath = Path.Combine(tempDir, $"slide_{i}.png");
                pres.Slides[i].Export(pngPath, "PNG", 1920, 1080);

                if (File.Exists(pngPath))
                {
                    images.Add(pngPath);
                    _logger.LogInformation("Exported slide {Num} → {Path}", i, pngPath);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("PowerPoint COM export failed: {Msg}", ex.Message);
        }
        finally
        {
            try { if (pres != null) { pres.Close(); } } catch { }
            try { if (pptApp != null) { pptApp.Quit(); } } catch { }
            // Release COM references so POWERPNT.EXE exits
            try
            {
                if (pres != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(pres);
                if (pptApp != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(pptApp);
            }
            catch { }
        }

        return images;
    }

    // ─── Slide content extraction ───────────────────────────────────

    private record SlideContent(string Title, List<string> Bullets);

    private List<SlideContent> ExtractSlideContents(string pptxPath)
    {
        var result = new List<SlideContent>();
        try
        {
            using var doc = PresentationDocument.Open(pptxPath, false);
            var presPart = doc.PresentationPart;
            if (presPart?.Presentation.SlideIdList == null) return result;

            foreach (var slideId in presPart.Presentation.SlideIdList.Elements<DocumentFormat.OpenXml.Presentation.SlideId>())
            {
                var slidePart = (SlidePart)presPart.GetPartById(slideId.RelationshipId!);
                var shapes = slidePart.Slide.CommonSlideData?.ShapeTree?
                    .Elements<DocumentFormat.OpenXml.Presentation.Shape>().ToList()
                    ?? new List<DocumentFormat.OpenXml.Presentation.Shape>();

                string title = "";
                var bullets = new List<string>();

                foreach (var shape in shapes)
                {
                    var name = shape.NonVisualShapeProperties?.NonVisualDrawingProperties?.Name?.Value ?? "";
                    if (name.Contains("notes", StringComparison.OrdinalIgnoreCase)) continue;

                    // Extract text from each paragraph separately for better bullet parsing
                    var textBody = shape.TextBody;
                    if (textBody == null) continue;

                    var paragraphs = textBody.Elements<A.Paragraph>()
                        .Select(p => p.InnerText?.Trim())
                        .Where(t => !string.IsNullOrWhiteSpace(t))
                        .ToList();

                    if (paragraphs.Count == 0) continue;

                    if (string.IsNullOrEmpty(title) &&
                        (name.Contains("title", StringComparison.OrdinalIgnoreCase) ||
                         name.Contains("Title", StringComparison.Ordinal) ||
                         name.StartsWith("Title", StringComparison.OrdinalIgnoreCase)))
                    {
                        title = paragraphs[0]!;
                        bullets.AddRange(paragraphs.Skip(1)!);
                    }
                    else
                    {
                        bullets.AddRange(paragraphs!);
                    }
                }

                // If no title detected, promote first bullet to title
                if (string.IsNullOrEmpty(title) && bullets.Count > 0)
                {
                    title = bullets[0];
                    bullets.RemoveAt(0);
                }

                result.Add(new SlideContent(title, bullets));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Could not extract slide contents: {Msg}", ex.Message);
        }

        return result;
    }

    // ─── Slide image rendering ────────────────────────────────────────

    private List<string> RenderSlideImages(List<SlideContent> slides, string tempDir)
    {
        var images = new List<string>();

        for (int i = 0; i < slides.Count; i++)
        {
            var imgPath = Path.Combine(tempDir, $"slide_{i + 1}.bmp");
            RenderSlideToBmp(slides[i], i + 1, slides.Count, imgPath);
            images.Add(imgPath);
        }

        return images;
    }

    private static void RenderSlideToBmp(SlideContent slide, int slideNum, int totalSlides, string outputPath)
    {
        const int W = 1280, H = 720;

        // BMP file format: header + pixel data (24-bit BGR, bottom-up)
        int rowBytes = ((W * 3 + 3) / 4) * 4; // rows padded to 4-byte boundary
        int pixelDataSize = rowBytes * H;
        int fileSize = 54 + pixelDataSize;

        var pixels = new byte[pixelDataSize];

        // Fill background: dark blue-grey (0x1a1a2e → BGR: 0x2e, 0x1a, 0x1a)
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            int offset = y * rowBytes + x * 3;
            pixels[offset] = 0x2e;     // B
            pixels[offset + 1] = 0x1a; // G
            pixels[offset + 2] = 0x1a; // R
        }

        // Draw a subtle accent bar at top
        for (int y = H - 6; y < H; y++) // BMP is bottom-up, so top = H-1
        for (int x = 0; x < W; x++)
        {
            int offset = y * rowBytes + x * 3;
            pixels[offset] = 0xD4;     // B (0x0078D4 → BGR)
            pixels[offset + 1] = 0x78; // G
            pixels[offset + 2] = 0x00; // R
        }

        // Write BMP
        using var fs = File.Create(outputPath);
        using var bw = new BinaryWriter(fs);

        // BMP Header (14 bytes)
        bw.Write((byte)'B'); bw.Write((byte)'M');
        bw.Write(fileSize);
        bw.Write(0);          // reserved
        bw.Write(54);         // pixel data offset

        // DIB Header (40 bytes - BITMAPINFOHEADER)
        bw.Write(40);         // header size
        bw.Write(W);
        bw.Write(H);
        bw.Write((short)1);   // planes
        bw.Write((short)24);  // bits per pixel
        bw.Write(0);          // compression (none)
        bw.Write(pixelDataSize);
        bw.Write(2835);       // horizontal resolution (72 DPI)
        bw.Write(2835);       // vertical resolution
        bw.Write(0);          // colors in palette
        bw.Write(0);          // important colors

        bw.Write(pixels);
    }

    // ─── FFmpeg segment creation ──────────────────────────────────────

    private async Task CreateSlideSegment(string ffmpegPath, string? imagePath, string audioPath,
        string outputPath, SlideContent? content = null, int slideNum = 0, int totalSlides = 0)
    {
        string args;
        if (imagePath != null && File.Exists(imagePath) && content != null &&
            (!string.IsNullOrEmpty(content.Title) || content.Bullets.Count > 0))
        {
            // BMP background image + drawtext overlays for title/bullets
            var filter = BuildDrawTextFilter(content, slideNum, totalSlides);
            args = $"-y -loop 1 -i \"{imagePath}\" -i \"{audioPath}\" " +
                   $"-vf \"{filter}\" " +
                   $"-c:v libx264 -preset ultrafast -tune stillimage -pix_fmt yuv420p " +
                   $"-c:a aac -b:a 192k -shortest -movflags +faststart \"{outputPath}\"";
        }
        else if (imagePath != null && File.Exists(imagePath))
        {
            // BMP background with no text overlay
            args = $"-y -loop 1 -i \"{imagePath}\" -i \"{audioPath}\" " +
                   $"-c:v libx264 -preset ultrafast -tune stillimage -pix_fmt yuv420p " +
                   $"-c:a aac -b:a 192k -shortest -movflags +faststart \"{outputPath}\"";
        }
        else
        {
            // Plain dark background fallback
            args = $"-y -f lavfi -i \"color=c=0x1a1a2e:s=1280x720:r=1\" -i \"{audioPath}\" " +
                   $"-c:v libx264 -preset ultrafast -tune stillimage -pix_fmt yuv420p " +
                   $"-c:a aac -b:a 192k -shortest -movflags +faststart \"{outputPath}\"";
        }

        await RunFFmpeg(ffmpegPath, args, $"segment for {Path.GetFileName(audioPath)}");
    }

    private static string BuildDrawTextFilter(SlideContent content, int slideNum, int totalSlides)
    {
        // Escape special characters for FFmpeg drawtext
        static string Esc(string s) => s
            .Replace("\\", "\\\\\\\\")
            .Replace(":", "\\\\:")
            .Replace("'", "\\\\'")
            .Replace("%", "%%");

        var filters = new List<string>();

        // Title — centered, large white text
        if (!string.IsNullOrEmpty(content.Title))
        {
            filters.Add(
                $"drawtext=text='{Esc(content.Title)}'" +
                $":fontcolor=white:fontsize=48:x=(w-tw)/2:y=80" +
                $":fontfile='C\\:/Windows/Fonts/segoeui.ttf'");
        }

        // Bullet points
        int yPos = 220;
        foreach (var bullet in content.Bullets)
        {
            filters.Add(
                $"drawtext=text='   {Esc(bullet)}'" +
                $":fontcolor=0xE0E0E0:fontsize=32:x=120:y={yPos}" +
                $":fontfile='C\\:/Windows/Fonts/segoeui.ttf'");
            yPos += 70;
        }

        // Slide number
        if (slideNum > 0)
        {
            filters.Add(
                $"drawtext=text='{slideNum}/{totalSlides}'" +
                $":fontcolor=0x555555:fontsize=18:x=w-tw-30:y=h-40" +
                $":fontfile='C\\:/Windows/Fonts/segoeui.ttf'");
        }

        return string.Join(",", filters);
    }

    private async Task ConcatenateSegments(string ffmpegPath, List<string> segments, string tempDir, string outputPath)
    {
        // Write concat list file
        var concatFile = Path.Combine(tempDir, "concat.txt");
        var lines = segments.Select(s => $"file '{s.Replace("'", "'\\''").Replace("\\", "/")}'");
        File.WriteAllLines(concatFile, lines);

        var args = $"-y -f concat -safe 0 -i \"{concatFile}\" -c copy -movflags +faststart \"{outputPath}\"";
        await RunFFmpeg(ffmpegPath, args, "concatenate segments");
    }

    private async Task RunFFmpeg(string ffmpegPath, string args, string description)
    {
        _logger.LogInformation("FFmpeg [{Desc}]: {Args}", description, args);

        var psi = new ProcessStartInfo(ffmpegPath, args)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi)!;
        var stderr = await proc.StandardError.ReadToEndAsync();
        await proc.WaitForExitAsync();

        if (proc.ExitCode != 0)
        {
            _logger.LogError("FFmpeg failed [{Desc}] (exit {Code}): {Stderr}", description, proc.ExitCode, stderr);
        }
    }

    // ─── WAV concat (fallback) ────────────────────────────────────────

    private static void ConcatenateWavFiles(List<string> wavFiles, string outputPath)
    {
        byte[]? fmtChunk = null;
        int totalDataSize = 0;
        var allData = new List<byte[]>();

        foreach (var wavFile in wavFiles)
        {
            var bytes = File.ReadAllBytes(wavFile);
            if (bytes.Length < 12) continue;

            int pos = 12;
            while (pos + 8 <= bytes.Length)
            {
                var chunkId = System.Text.Encoding.ASCII.GetString(bytes, pos, 4);
                int chunkSize = BitConverter.ToInt32(bytes, pos + 4);

                if (chunkId == "fmt " && fmtChunk == null)
                {
                    fmtChunk = new byte[8 + chunkSize];
                    Array.Copy(bytes, pos, fmtChunk, 0, fmtChunk.Length);
                }
                else if (chunkId == "data")
                {
                    var actualDataSize = Math.Min(chunkSize, bytes.Length - pos - 8);
                    var data = new byte[actualDataSize];
                    Array.Copy(bytes, pos + 8, data, 0, actualDataSize);
                    allData.Add(data);
                    totalDataSize += actualDataSize;
                    break;
                }

                pos += 8 + chunkSize;
                if (chunkSize % 2 != 0) pos++;
            }
        }

        if (fmtChunk == null || allData.Count == 0) return;

        using var output = File.Create(outputPath);
        output.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        output.Write(BitConverter.GetBytes(4 + fmtChunk.Length + 8 + totalDataSize));
        output.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
        output.Write(fmtChunk);
        output.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        output.Write(BitConverter.GetBytes(totalDataSize));
        foreach (var data in allData)
            output.Write(data, 0, data.Length);
    }

    // ─── FFmpeg discovery ─────────────────────────────────────────────

    private static string? FindFFmpeg()
    {
        var candidates = new[]
        {
            "ffmpeg",
            @"C:\ffmpeg\bin\ffmpeg.exe",
            @"C:\ProgramData\chocolatey\bin\ffmpeg.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Microsoft\WinGet\Links\ffmpeg.exe"),
        };

        var wingetPkgs = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\WinGet\Packages");
        if (Directory.Exists(wingetPkgs))
        {
            try
            {
                var found = Directory.GetFiles(wingetPkgs, "ffmpeg.exe", SearchOption.AllDirectories).FirstOrDefault();
                if (found != null)
                    candidates = candidates.Append(found).ToArray();
            }
            catch { /* ignore */ }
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
            catch { /* not found, try next */ }
        }

        return null;
    }
}
