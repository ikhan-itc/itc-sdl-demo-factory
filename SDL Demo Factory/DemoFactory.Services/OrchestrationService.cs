using DemoFactory.Core.Interfaces;
using DemoFactory.Core.Models;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Services;

public class OrchestrationService : IOrchestrationService
{
    private readonly ISsmlService _ssml;
    private readonly ISpeechService _speech;
    private readonly ITimingService _timing;
    private readonly IDataverseService _dataverse;
    private readonly IPowerPointService _powerPoint;
    private readonly IAudioStorageService _storage;
    private readonly IVideoExportService _videoExport;
    private readonly ILogger<OrchestrationService> _logger;

    public OrchestrationService(
        ISsmlService ssml,
        ISpeechService speech,
        ITimingService timing,
        IDataverseService dataverse,
        IPowerPointService powerPoint,
        IAudioStorageService storage,
        IVideoExportService videoExport,
        ILogger<OrchestrationService> logger)
    {
        _ssml = ssml;
        _speech = speech;
        _timing = timing;
        _dataverse = dataverse;
        _powerPoint = powerPoint;
        _storage = storage;
        _videoExport = videoExport;
        _logger = logger;
    }

    public async Task<PipelineResult> RunAsync(DemoDeck deck)
    {
        var result = new PipelineResult();
        var timings = new List<TimingMap>();

        _logger.LogInformation("Starting Demo Factory pipeline for deck: {DeckId}", deck.DeckId);

        try
        {
            // Step 1: Extract scripts from PPTX
            _logger.LogInformation("[1/6] Extracting scripts from PPTX...");
            var scripts = await _powerPoint.ExtractScriptAsync(deck.PptxPath);

            // Merge extracted scripts into deck slides (or use deck slides as-is)
            var slides = deck.Slides.Count > 0
                ? deck.Slides
                : scripts.Select(s => new Slide
                {
                    SlideId = s.SlideId,
                    Title = s.TitleText,
                    BulletPoints = s.BulletPoints,
                    Script = s.NarrationText
                }).ToList();

            // Step 2-4: Per-slide: SSML → TTS → Timing → Store
            foreach (var slide in slides)
            {
                _logger.LogInformation("[2/6] Generating SSML for {SlideId}...", slide.SlideId);
                var ssml = _ssml.GenerateSsml(slide);

                _logger.LogInformation("[3/6] Synthesizing speech for {SlideId}...", slide.SlideId);
                var audio = await _speech.GenerateSpeechAsync(ssml);

                // Upload audio to blob storage
                var audioRef = await _storage.UploadAudioAsync(slide.SlideId, audio);

                // Simulate Azure Function timing extraction
                // In production this calls the Azure Function endpoint
                var timingMap = SimulateTimingExtraction(slide);
                timingMap.AudioFileReference = audioRef;
                timings.Add(timingMap);

                _logger.LogInformation("[4/6] Storing timing for {SlideId} in Dataverse...", slide.SlideId);
                await _dataverse.SaveTimingAsync(timingMap);
            }

            // Step 5: Apply all timings to PPTX
            _logger.LogInformation("[5/6] Applying timings to PPTX...");
            _powerPoint.ApplyTimings(deck.PptxPath, timings);

            // Step 6: Export to MP4 video
            _logger.LogInformation("[6/6] Exporting to MP4 video...");
            var audioFiles = timings.Where(t => t.AudioFileReference != null).Select(t => t.AudioFileReference!).ToList();
            var videoOutputPath = !string.IsNullOrWhiteSpace(deck.OutputVideoPath)
                ? deck.OutputVideoPath
                : Path.ChangeExtension(deck.PptxPath, ".mp4");
            var videoPath = await _videoExport.ExportVideoAsync(deck.PptxPath, audioFiles, videoOutputPath);

            result.Success = true;
            result.Message = $"Pipeline completed for deck '{deck.Name}'. {slides.Count} slides processed. Video: {Path.GetFileName(videoPath)}";
            result.Timings = timings;
            result.OutputPath = videoPath;
            // Set subtitle path (SRT file alongside the MP4)
            var srtPath = Path.ChangeExtension(videoPath, ".srt");
            if (File.Exists(srtPath)) result.SubtitlePath = srtPath;

            _logger.LogInformation("Pipeline complete for deck {DeckId}", deck.DeckId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Pipeline failed for deck {DeckId}", deck.DeckId);
            result.Success = false;
            result.Message = $"Pipeline failed: {ex.Message}";
            result.Errors.Add(ex.ToString());
        }

        return result;
    }

    /// <summary>
    /// Simulates the Azure Function timing extraction output.
    /// Replace with an actual HTTP call to the Azure Function endpoint in production.
    /// </summary>
    private static TimingMap SimulateTimingExtraction(Slide slide)
    {
        var cues = new Dictionary<string, double>
        {
            [$"{slide.SlideId}_title"] = 0.5
        };

        double offset = 2.0;
        for (int i = 1; i <= slide.BulletPoints.Count; i++)
        {
            cues[$"{slide.SlideId}_point{i}"] = offset;
            offset += 2.5;
        }

        return new TimingMap
        {
            SlideId = slide.SlideId,
            CueTimings = cues
        };
    }
}
