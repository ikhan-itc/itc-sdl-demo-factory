using System.Text;
using DemoFactory.Functions.Models;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.Extensions.Logging;
using A = DocumentFormat.OpenXml.Drawing;

namespace DemoFactory.Functions.Services;

public class PipelineService(
    SpeechService speech,
    VideoExportService videoExport,
    StorageService storage,
    ILogger<PipelineService> logger)
{
    public async Task<PipelineResult> RunAsync(DemoDeck deck)
    {
        var result = new PipelineResult();
        var id = deck.DeckId;
        logger.LogInformation("Starting pipeline for deck: {Name}", deck.Name);

        void Report(int pct, string step, string msg)
        {
            ProgressStore.Update(id, pct, step, msg);
            logger.LogInformation("[{Pct}%] {Step}: {Msg}", pct, step, msg);
        }

        try
        {
            // Resolve the source PPTX to a local file (download from the Data Lake if needed).
            string localPptx;
            bool cleanupPptx = false;
            if (File.Exists(deck.PptxPath))
            {
                localPptx = deck.PptxPath;
            }
            else if (!string.IsNullOrWhiteSpace(deck.UserId) && storage.IsConfigured)
            {
                Report(3, "Script", "Fetching uploaded deck...");
                localPptx = await storage.DownloadToTempAsync(deck.PptxPath);
                cleanupPptx = true;
            }
            else
            {
                throw new FileNotFoundException($"PPTX not found: {deck.PptxPath}");
            }

            try
            {
                // Step 1: Extract scripts from PPTX (0-15%)
                Report(5, "Script", "Extracting scripts from PPTX...");
                var scripts = ExtractScript(localPptx);
                Report(15, "Script", $"Extracted {scripts.Count} slides");

                var slides = deck.Slides.Count > 0
                    ? deck.Slides
                    : scripts.Select(s => new Slide
                    {
                        SlideId = s.SlideId,
                        Title = s.TitleText,
                        BulletPoints = s.BulletPoints,
                        Script = s.NarrationText
                    }).ToList();

                // Step 2: Generate SSML (15-25%)
                Report(18, "SSML", "Generating SSML markup...");
                var ssmlList = slides.Select(GenerateSsml).ToList();
                Report(25, "SSML", $"Generated SSML for {ssmlList.Count} slides");

                // Step 3: Generate speech for each slide (25-60%)
                Report(25, "TTS", $"Generating speech for {slides.Count} slides...");
                var tempDir = Path.Combine(Path.GetTempPath(), $"demofactory_{Guid.NewGuid():N}");
                Directory.CreateDirectory(tempDir);
                var audioFiles = new List<string>();

                for (int i = 0; i < slides.Count; i++)
                {
                    var slide = slides[i];
                    var pct = 25 + (int)((i + 1.0) / slides.Count * 35);
                    Report(pct, "TTS", $"Generating audio for slide {i + 1}/{slides.Count}...");

                    var ssml = GenerateSsml(slide);
                    var plainText = StripSsmlToText(ssml);
                    var audioData = await speech.GenerateSpeechAsync(plainText);

                    var audioPath = Path.Combine(tempDir, $"{slide.SlideId}.wav");
                    await File.WriteAllBytesAsync(audioPath, audioData);
                    audioFiles.Add(audioPath);
                }

                // Step 4: Export video (60-95%)
                Report(62, "PPT", "Exporting slide images...");
                var outputPath = Path.ChangeExtension(localPptx, ".mp4");

                Report(70, "Video", "Rendering video segments...");
                var videoPath = await videoExport.ExportVideoAsync(localPptx, audioFiles, outputPath,
                    (pct, msg) => Report(60 + (int)(pct * 0.35), pct < 50 ? "PPT" : "Video", msg));

                var srtPath = Path.ChangeExtension(videoPath, ".srt");

                // Step 5: Publish to the user's Data Lake folder (SAS URLs for playback/download)
                result.OutputPath = videoPath;
                if (File.Exists(srtPath)) result.SubtitlePath = srtPath;

                if (!string.IsNullOrWhiteSpace(deck.UserId) && storage.IsConfigured && File.Exists(videoPath))
                {
                    Report(97, "Video", "Saving to your library...");
                    var videoBlob = await storage.UploadLocalAsync(deck.UserId, "videos", videoPath);
                    result.OutputPath = storage.GetSasUrl(videoBlob, TimeSpan.FromDays(7));
                    if (File.Exists(srtPath))
                    {
                        var srtBlob = await storage.UploadLocalAsync(deck.UserId, "videos", srtPath);
                        result.SubtitlePath = storage.GetSasUrl(srtBlob, TimeSpan.FromDays(7));
                    }
                }

                Report(100, "Done", "Pipeline complete!");
                result.Success = true;
                result.Message = $"Pipeline completed for '{deck.Name}'. {slides.Count} slides processed.";
            }
            finally
            {
                if (cleanupPptx) { try { File.Delete(localPptx); } catch { /* best effort */ } }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Pipeline failed for deck {Name}", deck.Name);
            Report(0, "Failed", ex.Message);
            result.Success = false;
            result.Message = $"Pipeline failed: {ex.Message}";
            result.Errors.Add(ex.ToString());
        }

        return result;
    }

    public List<ScriptBlock> ExtractScript(string pptxPath)
    {
        var scripts = new List<ScriptBlock>();
        using var doc = PresentationDocument.Open(pptxPath, false);
        var slideParts = doc.PresentationPart?.SlideParts?.ToList() ?? [];
        int slideNum = 0;

        foreach (var slidePart in slideParts)
        {
            slideNum++;
            var block = new ScriptBlock { SlideId = $"slide_{slideNum}" };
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

                if (string.IsNullOrEmpty(block.TitleText) &&
                    name.Contains("title", StringComparison.OrdinalIgnoreCase))
                {
                    block.TitleText = paragraphs[0]!;
                    bullets.AddRange(paragraphs.Skip(1)!);
                }
                else
                {
                    bullets.AddRange(paragraphs!);
                }
            }

            block.BulletPoints = bullets;

            // Speaker notes → narration
            var notes = slidePart.NotesSlidePart?.NotesSlide;
            var noteText = notes?.Descendants<A.Paragraph>()
                .Select(p => p.InnerText?.Trim())
                .Where(t => !string.IsNullOrWhiteSpace(t) && t.Length > 2)
                .ToList();

            block.NarrationText = noteText?.Count > 0
                ? string.Join(" ", noteText)
                : GenerateNarration(block.TitleText, block.BulletPoints);

            scripts.Add(block);
        }

        return scripts;
    }

    public static string GenerateSsml(Slide slide)
    {
        var sb = new StringBuilder();
        sb.Append("<speak version=\"1.0\" xmlns=\"http://www.w3.org/2001/10/synthesis\" xml:lang=\"en-US\">");
        sb.Append("<voice name=\"en-US-AriaNeural\">");
        sb.Append($"<bookmark mark=\"{slide.SlideId}_title\"/>");
        sb.Append(EscapeXml(GeneratePresenterNarration(slide)));
        sb.Append("</voice></speak>");
        return sb.ToString();
    }

    public static string GeneratePresenterNarration(Slide slide)
    {
        if (!string.IsNullOrWhiteSpace(slide.Script) && slide.Script.Length > 20)
            return slide.Script;
        if (!string.IsNullOrWhiteSpace(slide.SpeakerNotes) && slide.SpeakerNotes.Length > 20)
            return slide.SpeakerNotes;

        return GenerateNarration(slide.Title ?? "", slide.BulletPoints ?? []);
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

    private static string StripSsmlToText(string ssml) =>
        System.Text.RegularExpressions.Regex.Replace(ssml, "<[^>]+>", " ").Trim();

    private static string EscapeXml(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
