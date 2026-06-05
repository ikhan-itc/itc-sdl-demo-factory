using DemoFactory.Core.Models;
using DemoFactory.Services;
using Microsoft.Extensions.Logging;

// ── Bootstrap ─────────────────────────────────────────────────────────────────
using var loggerFactory = LoggerFactory.Create(b => b.AddConsole().SetMinimumLevel(LogLevel.Information));

var speechKey    = Environment.GetEnvironmentVariable("AZURE_SPEECH_KEY")    ?? "YOUR_KEY_HERE";
var speechRegion = Environment.GetEnvironmentVariable("AZURE_SPEECH_REGION") ?? "eastus";

var ssmlSvc      = new SsmlService();
var speechSvc    = new SpeechService(speechKey, speechRegion, loggerFactory.CreateLogger<SpeechService>());
var timingSvc    = new TimingService(loggerFactory.CreateLogger<TimingService>());
var pptSvc       = new PowerPointService(loggerFactory.CreateLogger<PowerPointService>());

// ── Build a sample deck ───────────────────────────────────────────────────────
var deck = new DemoDeck
{
    Name = "Demo Factory Overview",
    PptxPath = args.Length > 0 ? args[0] : "sample.pptx",
    Slides = new List<Slide>
    {
        new()
        {
            SlideId     = "slide1",
            SlideNumber = 1,
            Title       = "Demo Factory — Automated Narration Pipeline",
            BulletPoints = new List<string>
            {
                "Script → SSML → Azure TTS",
                "Cue-based animation sync",
                "Dataverse timing storage",
                "MP4 video export"
            }
        },
        new()
        {
            SlideId     = "slide2",
            SlideNumber = 2,
            Title       = "Architecture",
            BulletPoints = new List<string>
            {
                "Power Automate orchestration",
                "Azure Speech Service",
                "Azure Functions (Python timing extractor)",
                "Open XML PowerPoint automation"
            }
        }
    }
};

Console.WriteLine("╔══════════════════════════════════════════╗");
Console.WriteLine("║   ITC Demo Factory — CLI Runner          ║");
Console.WriteLine("╚══════════════════════════════════════════╝");
Console.WriteLine();

// ── Run per-slide SSML generation (TTS skipped without real key) ──────────────
foreach (var slide in deck.Slides)
{
    Console.WriteLine($"[Slide {slide.SlideNumber}] Generating SSML for '{slide.Title}'...");
    var ssml = ssmlSvc.GenerateSsml(slide);
    Console.WriteLine($"  SSML length: {ssml.Length} chars");

    // Simulate timing extraction (replace with real Azure Function call)
    var timingJson = $@"{{ ""{slide.SlideId}"": {{ ""{slide.SlideId}_title"": 0.5, ""{slide.SlideId}_point1"": 2.0 }} }}";
    var timing = timingSvc.ExtractTimings(timingJson);
    Console.WriteLine($"  Extracted {timing.CueTimings.Count} cue timings.");
}

Console.WriteLine();
Console.WriteLine("Pipeline simulation complete.");
Console.WriteLine("To run with real TTS: set AZURE_SPEECH_KEY and AZURE_SPEECH_REGION env vars.");
Console.WriteLine("To apply timings to a PPTX: pass the path as the first argument.");

