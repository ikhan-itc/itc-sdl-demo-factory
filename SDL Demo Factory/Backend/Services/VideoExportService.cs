using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.Extensions.Logging;
using A = DocumentFormat.OpenXml.Drawing;

namespace DemoFactory.Functions.Services;

public record SlideContent(string Title, List<string> Bullets);

public class VideoExportService(ILogger<VideoExportService> logger)
{
    public async Task<string> ExportVideoAsync(string pptxPath, List<string> audioFiles, string outputPath,
        Action<int, string>? onProgress = null)
    {
        void Report(int pct, string msg) => onProgress?.Invoke(pct, msg);
        var ffmpeg = FFmpegHelper.FindFFmpeg()
            ?? throw new InvalidOperationException("FFmpeg not found");

        var tempDir = Path.Combine(Path.GetTempPath(), $"demofactory_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            // Try PowerPoint COM export first
            Report(10, "Exporting slides as PNG...");
            List<string>? slideImages = null;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                slideImages = ExportSlidesAsPng(pptxPath, tempDir);

            // Fallback: extract content + render BMPs
            List<SlideContent>? slideContents = null;
            if (slideImages == null || slideImages.Count == 0)
            {
                Report(20, "Rendering slide images...");
                slideContents = ExtractSlideContents(pptxPath);
                slideImages = RenderSlideImages(slideContents, tempDir);
            }
            else
            {
                slideContents = ExtractSlideContents(pptxPath);
            }
            Report(30, $"Exported {slideImages.Count} slide images");

            // Extract narrations from speaker notes
            var narrations = ExtractNarrations(pptxPath);

            // Build segments
            var totalSegs = Math.Max(slideImages.Count, audioFiles.Count);
            var segments = new List<string>();
            for (int i = 0; i < totalSegs; i++)
            {
                Report(30 + (int)((i + 1.0) / totalSegs * 40), $"Encoding segment {i + 1}/{totalSegs}...");
                var segPath = Path.Combine(tempDir, $"seg_{i}.mp4");
                var audioPath = i < audioFiles.Count && File.Exists(audioFiles[i])
                    ? audioFiles[i]
                    : null;
                var imagePath = i < slideImages.Count ? slideImages[i] : null;
                var content = slideContents != null && i < slideContents.Count ? slideContents[i] : null;

                if (audioPath == null)
                {
                    // Generate narration audio for this slide
                    var narration = i < narrations.Count ? narrations[i] : $"Slide {i + 1}.";
                    audioPath = Path.Combine(tempDir, $"narration_{i}.wav");
                    await GenerateNarrationAudio(narration, audioPath);
                }

                await CreateSlideSegment(ffmpeg, imagePath, audioPath, segPath, content, i + 1,
                    totalSegs);
                if (File.Exists(segPath)) segments.Add(segPath);
            }

            if (segments.Count == 0)
                throw new InvalidOperationException("No video segments were created");

            // Concatenate
            Report(75, "Concatenating segments...");
            await ConcatenateSegments(ffmpeg, segments, tempDir, outputPath);

            // Generate subtitles
            Report(80, "Generating subtitles...");
            await GenerateSubtitles(ffmpeg, audioFiles, narrations, outputPath);

            // Normalize audio
            Report(85, "Normalizing audio levels...");
            var normalizedPath = Path.Combine(tempDir, "normalized.mp4");
            await FFmpegHelper.RunAsync(ffmpeg,
                $"-y -i \"{outputPath}\" -af loudnorm=I=-16:TP=-1.5:LRA=11 -ar 44100 -c:v copy \"{normalizedPath}\"",
                logger, "normalize audio");
            if (File.Exists(normalizedPath) && new FileInfo(normalizedPath).Length > 0)
            {
                File.Copy(normalizedPath, outputPath, true);
            }

            // Burn subtitles
            Report(90, "Burning subtitles into video...");
            var srtPath = Path.ChangeExtension(outputPath, ".srt");
            if (File.Exists(srtPath))
            {
                var burnedPath = Path.Combine(tempDir, "subtitled.mp4");
                var escapedSrt = srtPath.Replace("\\", "/").Replace(":", "\\:");
                await FFmpegHelper.RunAsync(ffmpeg,
                    $"-y -i \"{outputPath}\" -vf \"subtitles='{escapedSrt}':force_style='FontSize=22,PrimaryColour=&HFFFFFF&,OutlineColour=&H000000&,Outline=2'\" -c:a copy \"{burnedPath}\"",
                    logger, "burn subtitles");
                if (File.Exists(burnedPath) && new FileInfo(burnedPath).Length > 0)
                    File.Copy(burnedPath, outputPath, true);
            }

            Report(98, "Finalizing video...");
            logger.LogInformation("Video exported to {Path} ({Size} bytes)", outputPath, new FileInfo(outputPath).Length);
            Report(100, "Video export complete!");
            return outputPath;
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }
    }

    private List<string>? ExportSlidesAsPng(string pptxPath, string tempDir)
    {
        try
        {
            var pptType = Type.GetTypeFromProgID("PowerPoint.Application");
            if (pptType == null) return null;

            dynamic pptApp = Activator.CreateInstance(pptType)!;
            pptApp.Visible = 0;
            try
            {
                dynamic pres = pptApp.Presentations.Open(Path.GetFullPath(pptxPath), ReadOnly: true, WithWindow: false);
                var images = new List<string>();
                int slideCount = pres.Slides.Count;

                for (int i = 1; i <= slideCount; i++)
                {
                    var imgPath = Path.Combine(tempDir, $"slide_{i}.png");
                    pres.Slides[i].Export(imgPath, "PNG", 1920, 1080);
                    if (File.Exists(imgPath)) images.Add(imgPath);
                }

                pres.Close();
                logger.LogInformation("Exported {Count} slides via PowerPoint COM", images.Count);
                return images.Count > 0 ? images : null;
            }
            finally
            {
                pptApp.Quit();
                Marshal.ReleaseComObject(pptApp);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning("PowerPoint COM export failed: {Msg}", ex.Message);
            return null;
        }
    }

    private List<SlideContent> ExtractSlideContents(string pptxPath)
    {
        var result = new List<SlideContent>();
        try
        {
            using var doc = PresentationDocument.Open(pptxPath, false);
            var slideParts = doc.PresentationPart?.SlideParts?.ToList() ?? [];

            foreach (var slidePart in slideParts)
            {
                string title = "";
                var bullets = new List<string>();

                foreach (var shape in slidePart.Slide.Descendants<DocumentFormat.OpenXml.Presentation.Shape>())
                {
                    var name = shape.NonVisualShapeProperties?.NonVisualDrawingProperties?.Name?.Value ?? "";
                    var textBody = shape.TextBody;
                    if (textBody == null) continue;

                    var paragraphs = textBody.Elements<A.Paragraph>()
                        .Select(p => p.InnerText?.Trim())
                        .Where(t => !string.IsNullOrWhiteSpace(t))
                        .ToList();

                    if (paragraphs.Count == 0) continue;

                    if (string.IsNullOrEmpty(title) &&
                        name.Contains("title", StringComparison.OrdinalIgnoreCase))
                    {
                        title = paragraphs[0]!;
                        bullets.AddRange(paragraphs.Skip(1)!);
                    }
                    else
                    {
                        bullets.AddRange(paragraphs!);
                    }
                }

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
            logger.LogWarning("Could not extract slide contents: {Msg}", ex.Message);
        }
        return result;
    }

    private List<string> ExtractNarrations(string pptxPath)
    {
        var narrations = new List<string>();
        try
        {
            using var doc = PresentationDocument.Open(pptxPath, false);
            var slideParts = doc.PresentationPart?.SlideParts?.ToList() ?? [];

            foreach (var slidePart in slideParts)
            {
                var notes = slidePart.NotesSlidePart?.NotesSlide;
                var noteText = notes?.Descendants<A.Paragraph>()
                    .Select(p => p.InnerText?.Trim())
                    .Where(t => !string.IsNullOrWhiteSpace(t) && t.Length > 2)
                    .ToList();

                if (noteText?.Count > 0)
                {
                    narrations.Add(string.Join(" ", noteText));
                }
                else
                {
                    // Auto-generate from slide content
                    var contents = ExtractSlideContents(pptxPath);
                    var idx = narrations.Count;
                    if (idx < contents.Count)
                    {
                        var c = contents[idx];
                        narrations.Add(GenerateNarration(c.Title, c.Bullets));
                    }
                    else
                    {
                        narrations.Add($"Slide {narrations.Count + 1}.");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning("Could not extract narrations: {Msg}", ex.Message);
        }
        return narrations;
    }

    private static string GenerateNarration(string title, List<string> bullets)
    {
        var parts = new List<string>();
        bool hasTitle = !string.IsNullOrWhiteSpace(title) && title.Length > 2;

        if (hasTitle && bullets.Count > 0)
        {
            parts.Add($"Let's look at {title}.");
            parts.Add("The key points are:");
            foreach (var b in bullets.Take(6))
                parts.Add(b.TrimEnd('.') + ".");
        }
        else if (hasTitle)
        {
            parts.Add($"Now, let's discuss {title}.");
        }
        else if (bullets.Count > 0)
        {
            foreach (var b in bullets.Take(6))
                parts.Add(b.TrimEnd('.') + ".");
        }
        else
        {
            parts.Add("Moving on to the next section.");
        }

        return string.Join(" ", parts);
    }

    private async Task GenerateNarrationAudio(string text, string outputPath)
    {
        var edgeTts = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"Python\Python314\Scripts\edge-tts.exe");
        var tempMp3 = Path.ChangeExtension(outputPath, ".mp3");

        if (File.Exists(edgeTts))
        {
            var psi = new ProcessStartInfo(edgeTts,
                $"--text \"{text.Replace("\"", "'")}\" --voice en-US-AriaNeural --write-media \"{tempMp3}\"")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi)!;
            await proc.StandardError.ReadToEndAsync();
            await proc.StandardOutput.ReadToEndAsync();
            await proc.WaitForExitAsync();

            if (File.Exists(tempMp3))
            {
                var ffmpeg = FFmpegHelper.FindFFmpeg();
                if (ffmpeg != null)
                {
                    await FFmpegHelper.RunAsync(ffmpeg,
                        $"-y -i \"{tempMp3}\" -ar 44100 -ac 2 -sample_fmt s16 \"{outputPath}\"",
                        logger, "convert narration to WAV");
                }
                try { File.Delete(tempMp3); } catch { }
                if (File.Exists(outputPath)) return;
            }
        }

        // Fallback: silence
        var ffmpegPath = FFmpegHelper.FindFFmpeg();
        if (ffmpegPath != null)
        {
            await FFmpegHelper.RunAsync(ffmpegPath,
                $"-y -f lavfi -i anullsrc=r=44100:cl=stereo -t 3 \"{outputPath}\"",
                logger, "generate silence");
        }
    }

    private async Task CreateSlideSegment(string ffmpegPath, string? imagePath, string audioPath,
        string outputPath, SlideContent? content, int slideNum, int totalSlides)
    {
        // Force consistent audio: 44100Hz stereo AAC for reliable concat & browser playback
        const string audioEnc = "-c:a aac -b:a 192k -ar 44100 -ac 2";
        string args;
        if (imagePath != null && File.Exists(imagePath) && content != null &&
            (!string.IsNullOrEmpty(content.Title) || content.Bullets.Count > 0))
        {
            var filter = BuildDrawTextFilter(content, slideNum, totalSlides);
            args = $"-y -loop 1 -i \"{imagePath}\" -i \"{audioPath}\" " +
                   $"-vf \"{filter}\" " +
                   $"-c:v libx264 -preset ultrafast -tune stillimage -pix_fmt yuv420p " +
                   $"{audioEnc} -shortest -movflags +faststart \"{outputPath}\"";
        }
        else if (imagePath != null && File.Exists(imagePath))
        {
            args = $"-y -loop 1 -i \"{imagePath}\" -i \"{audioPath}\" " +
                   $"-c:v libx264 -preset ultrafast -tune stillimage -pix_fmt yuv420p " +
                   $"{audioEnc} -shortest -movflags +faststart \"{outputPath}\"";
        }
        else
        {
            args = $"-y -f lavfi -i \"color=c=0x1a1a2e:s=1920x1080:r=1\" -i \"{audioPath}\" " +
                   $"-c:v libx264 -preset ultrafast -tune stillimage -pix_fmt yuv420p " +
                   $"{audioEnc} -shortest -movflags +faststart \"{outputPath}\"";
        }

        await FFmpegHelper.RunAsync(ffmpegPath, args, logger, $"segment slide {slideNum}");
    }

    private static string BuildDrawTextFilter(SlideContent content, int slideNum, int totalSlides)
    {
        static string Esc(string s)
        {
            // Strip emoji and non-ASCII characters that FFmpeg drawtext can't render
            var cleaned = System.Text.RegularExpressions.Regex.Replace(s, @"[^\u0020-\u007E]", "").Trim();
            // Remove ALL characters that break FFmpeg filtergraph / drawtext parsing:
            // () are filtergraph grouping, ; is chain separator, ' wraps text values,
            // : is key-value separator, \ is escape char, % is format specifier
            cleaned = cleaned
                .Replace("(", "")
                .Replace(")", "")
                .Replace(";", " -")
                .Replace("'", "")
                .Replace("\\", " ")
                .Replace(":", " -")
                .Replace("%", " percent");
            return cleaned;
        }

        var filters = new List<string>();

        if (!string.IsNullOrEmpty(content.Title))
        {
            var title = Esc(content.Title);
            if (title.Length > 80) title = title[..(80 - 3)] + "...";
            filters.Add(
                $"drawtext=text='{title}'" +
                $":fontcolor=white:fontsize=48:x=(w-tw)/2:y=80" +
                $":fontfile='C\\:/Windows/Fonts/segoeui.ttf'");
        }

        // Limit bullets to fit within 1080p frame (max ~10 lines)
        const int maxBullets = 10;
        const int maxBulletLen = 90;
        int yPos = 220;
        foreach (var bullet in content.Bullets.Take(maxBullets))
        {
            var text = Esc(bullet);
            if (string.IsNullOrWhiteSpace(text)) continue;
            if (text.Length > maxBulletLen) text = text[..(maxBulletLen - 3)] + "...";
            filters.Add(
                $"drawtext=text='   {text}'" +
                $":fontcolor=0xE0E0E0:fontsize=28:x=120:y={yPos}" +
                $":fontfile='C\\:/Windows/Fonts/segoeui.ttf'");
            yPos += 60;
            if (yPos > 950) break; // Stay within frame
        }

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
        var concatFile = Path.Combine(tempDir, "concat.txt");
        var lines = segments.Select(s => $"file '{s.Replace("'", "'\\''").Replace("\\", "/")}'");
        File.WriteAllLines(concatFile, lines);

        await FFmpegHelper.RunAsync(ffmpegPath,
            $"-y -f concat -safe 0 -i \"{concatFile}\" -c copy -movflags +faststart \"{outputPath}\"",
            logger, "concatenate segments");
    }

    private async Task GenerateSubtitles(string ffmpegPath, List<string> audioFiles, List<string> narrations, string videoPath)
    {
        var srtPath = Path.ChangeExtension(videoPath, ".srt");
        var sb = new StringBuilder();
        double cumulative = 0;

        for (int i = 0; i < narrations.Count; i++)
        {
            double duration = 5.0;
            if (i < audioFiles.Count && File.Exists(audioFiles[i]))
                duration = await FFmpegHelper.GetDurationAsync(ffmpegPath, audioFiles[i]);

            sb.AppendLine($"{i + 1}");
            sb.AppendLine($"{FormatSrtTime(cumulative)} --> {FormatSrtTime(cumulative + duration)}");
            sb.AppendLine(narrations[i]);
            sb.AppendLine();
            cumulative += duration;
        }

        File.WriteAllText(srtPath, sb.ToString());
    }

    private static string FormatSrtTime(double seconds)
    {
        var ts = TimeSpan.FromSeconds(seconds);
        return $"{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2},{ts.Milliseconds:D3}";
    }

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
        const int W = 1920, H = 1080;
        int rowBytes = ((W * 3 + 3) / 4) * 4;
        int pixelDataSize = rowBytes * H;
        int fileSize = 54 + pixelDataSize;
        var pixels = new byte[pixelDataSize];

        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            int offset = y * rowBytes + x * 3;
            pixels[offset] = 0x2e;
            pixels[offset + 1] = 0x1a;
            pixels[offset + 2] = 0x1a;
        }

        for (int y = H - 6; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            int offset = y * rowBytes + x * 3;
            pixels[offset] = 0xD4;
            pixels[offset + 1] = 0x78;
            pixels[offset + 2] = 0x00;
        }

        using var fs = File.Create(outputPath);
        using var bw = new BinaryWriter(fs);
        bw.Write((byte)'B'); bw.Write((byte)'M');
        bw.Write(fileSize);
        bw.Write(0);
        bw.Write(54);
        bw.Write(40);
        bw.Write(W);
        bw.Write(H);
        bw.Write((short)1);
        bw.Write((short)24);
        bw.Write(0);
        bw.Write(pixelDataSize);
        bw.Write(2835);
        bw.Write(2835);
        bw.Write(0);
        bw.Write(0);
        bw.Write(pixels);
    }
}
