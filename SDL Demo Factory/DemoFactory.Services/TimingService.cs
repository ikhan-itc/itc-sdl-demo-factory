using System.Text.Json;
using DemoFactory.Core.Interfaces;
using DemoFactory.Core.Models;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Services;

public class TimingService : ITimingService
{
    private readonly ILogger<TimingService> _logger;

    public TimingService(ILogger<TimingService> logger)
    {
        _logger = logger;
    }

    public TimingMap ExtractTimings(string json)
    {
        var data = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, double>>>(json)
            ?? throw new ArgumentException("Invalid timing JSON payload.");

        return ExtractTimings(data);
    }

    public TimingMap ExtractTimings(Dictionary<string, Dictionary<string, double>> data)
    {
        var slideId = data.Keys.First();
        var cues = data.Values.First();

        _logger.LogInformation("Extracted {Count} cue timings for slide {SlideId}", cues.Count, slideId);

        return new TimingMap
        {
            SlideId = slideId,
            CueTimings = cues
        };
    }

    /// <summary>
    /// Extracts timings from a flat list (e.g. multi-slide batch).
    /// Each key in the JSON is a slideId.
    /// </summary>
    public List<TimingMap> ExtractAllTimings(string json)
    {
        var data = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, double>>>(json)
            ?? throw new ArgumentException("Invalid batch timing JSON payload.");

        return data
            .Select(kvp => new TimingMap { SlideId = kvp.Key, CueTimings = kvp.Value })
            .ToList();
    }
}
