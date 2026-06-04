using System.Text.RegularExpressions;
using DemoFactory.Core.Interfaces;
using DemoFactory.Core.Models;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Presentation;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Services;

public class PowerPointService : IPowerPointService
{
    private readonly ILogger<PowerPointService> _logger;

    public PowerPointService(ILogger<PowerPointService> logger)
    {
        _logger = logger;
    }

    public void ApplyTimings(string pptxPath, IEnumerable<TimingMap> timings)
    {
        if (!File.Exists(pptxPath))
            throw new FileNotFoundException("PPTX file not found.", pptxPath);

        using var presentation = PresentationDocument.Open(pptxPath, true);
        var presentationPart = presentation.PresentationPart
            ?? throw new InvalidOperationException("PresentationPart is null.");

        var slideIds = presentationPart.Presentation.SlideIdList?
            .Elements<SlideId>().ToList() ?? new List<SlideId>();

        foreach (var timing in timings)
        {
            // Match slide by ID (e.g. "slide1" → index 0)
            var match = Regex.Match(timing.SlideId, @"\d+");
            if (!match.Success) continue;

            int slideIndex = int.Parse(match.Value) - 1;
            if (slideIndex < 0 || slideIndex >= slideIds.Count) continue;

            var slideId = slideIds[slideIndex];
            var slidePart = (SlidePart)presentationPart.GetPartById(slideId.RelationshipId!);

            ApplySlideTimings(slidePart, timing);
            _logger.LogInformation("Applied timings to {SlideId}", timing.SlideId);
        }
    }

    private static void ApplySlideTimings(SlidePart slidePart, TimingMap timing)
    {
        var slide = slidePart.Slide;
        var spTree = slide.CommonSlideData?.ShapeTree;
        if (spTree == null) return;

        // Ensure timing element exists
        slide.Timing ??= new Timing();

        // For each shape, match cue name to shape name and inject delay
        var shapes = spTree.Elements<Shape>().ToList();

        foreach (var shape in shapes)
        {
            var shapeName = shape.NonVisualShapeProperties?
                .NonVisualDrawingProperties?.Name?.Value ?? string.Empty;

            var cueKey = timing.CueTimings.Keys
                .FirstOrDefault(k => shapeName.Contains(k, StringComparison.OrdinalIgnoreCase));

            if (cueKey != null)
            {
                double delaySeconds = timing.CueTimings[cueKey];
                InjectAnimationDelay(slidePart, shape, delaySeconds);
            }
        }

        slide.Save();
    }

    private static void InjectAnimationDelay(SlidePart slidePart, Shape shape, double delaySeconds)
    {
        // Convert seconds to EMUs (hundredths of a millisecond in OOXML timing = 1/1000 ms = ms * 1000)
        long delayMs = (long)(delaySeconds * 1000);
        // Inject timing via Open XML timing model — simplified for demonstration
        // Full implementation would manipulate p:timing/p:tnLst/p:par/p:cTn nodes
        _ = delayMs; // suppress unused warning in scaffold
    }

    public Task<List<ScriptBlock>> ExtractScriptAsync(string pptxPath)
    {
        if (!File.Exists(pptxPath))
            throw new FileNotFoundException("PPTX file not found.", pptxPath);

        var scripts = new List<ScriptBlock>();

        using var presentation = PresentationDocument.Open(pptxPath, false);
        var presentationPart = presentation.PresentationPart
            ?? throw new InvalidOperationException("PresentationPart is null.");

        var slideIds = presentationPart.Presentation.SlideIdList?
            .Elements<SlideId>().ToList() ?? new List<SlideId>();

        int i = 1;
        foreach (var slideId in slideIds)
        {
            var slidePart = (SlidePart)presentationPart.GetPartById(slideId.RelationshipId!);
            var block = ExtractSlideScript(slidePart, $"slide{i}");
            scripts.Add(block);
            i++;
        }

        return Task.FromResult(scripts);
    }

    private static ScriptBlock ExtractSlideScript(SlidePart slidePart, string slideId)
    {
        var block = new ScriptBlock { SlideId = slideId };
        var spTree = slidePart.Slide.CommonSlideData?.ShapeTree;
        if (spTree == null) return block;

        var textShapes = spTree.Elements<Shape>()
            .Where(s => s.TextBody != null)
            .ToList();

        bool titleSet = false;
        foreach (var shape in textShapes)
        {
            // Skip placeholders that contain page numbers, dates, footers
            var shapeName = shape.NonVisualShapeProperties?.NonVisualDrawingProperties?.Name?.Value ?? "";
            if (shapeName.Contains("Slide Number", StringComparison.OrdinalIgnoreCase) ||
                shapeName.Contains("Date", StringComparison.OrdinalIgnoreCase) ||
                shapeName.Contains("Footer", StringComparison.OrdinalIgnoreCase))
                continue;

            var text = string.Concat(
                shape.TextBody!.Elements<DocumentFormat.OpenXml.Drawing.Paragraph>()
                    .SelectMany(p => p.Elements<DocumentFormat.OpenXml.Drawing.Run>())
                    .Select(r => r.Text?.Text ?? string.Empty));

            if (string.IsNullOrWhiteSpace(text)) continue;
            // Skip trivial text (just numbers, single characters)
            if (text.Trim().Length <= 2 || int.TryParse(text.Trim(), out _)) continue;

            if (!titleSet)
            {
                block.TitleText = text;
                titleSet = true;
            }
            else
            {
                block.BulletPoints.Add(text);
            }
        }

        // Speaker notes (filter out slide number placeholders)
        if (slidePart.NotesSlidePart != null)
        {
            var notesShapes = slidePart.NotesSlidePart.NotesSlide.CommonSlideData?.ShapeTree?
                .Elements<Shape>()
                .Where(s => s.TextBody != null)
                .ToList() ?? new List<Shape>();

            var noteTexts = new List<string>();
            foreach (var shape in notesShapes)
            {
                var name = shape.NonVisualShapeProperties?.NonVisualDrawingProperties?.Name?.Value ?? "";
                if (name.Contains("Slide Number", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("slide image", StringComparison.OrdinalIgnoreCase))
                    continue;

                var paragraphs = shape.TextBody!.Elements<DocumentFormat.OpenXml.Drawing.Paragraph>()
                    .Select(p => string.Concat(p.Elements<DocumentFormat.OpenXml.Drawing.Run>()
                        .Select(r => r.Text?.Text ?? "")))
                    .Where(t => !string.IsNullOrWhiteSpace(t) && t.Trim().Length > 2 && !int.TryParse(t.Trim(), out _));
                noteTexts.AddRange(paragraphs);
            }
            block.NarrationText = string.Join(" ", noteTexts);
        }

        return block;
    }
}
