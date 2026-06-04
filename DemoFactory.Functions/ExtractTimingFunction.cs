using System.Text.Json;
using DemoFactory.Core.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Functions;

/// <summary>
/// HTTP-triggered Azure Function that receives SSML bookmark events
/// from Azure Speech Service and returns structured cue timings.
/// WBS Phase 4.4 — Timing Extraction Engine
/// </summary>
public class ExtractTimingFunction
{
    private readonly ILogger<ExtractTimingFunction> _logger;

    public ExtractTimingFunction(ILogger<ExtractTimingFunction> logger)
    {
        _logger = logger;
    }

    [Function("ExtractTiming")]
    public async Task<HttpResponseData> RunAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "timing/extract")] HttpRequestData req)
    {
        _logger.LogInformation("ExtractTiming function triggered.");

        string body = await new StreamReader(req.Body).ReadToEndAsync();

        BookmarkPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<BookmarkPayload>(body,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Invalid request body.");
            var bad = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
            await bad.WriteStringAsync("Invalid JSON payload.");
            return bad;
        }

        if (payload == null || string.IsNullOrWhiteSpace(payload.SlideId))
        {
            var bad = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
            await bad.WriteStringAsync("SlideId and BookmarkEvents are required.");
            return bad;
        }

        // Convert bookmark events (offset in ticks) to seconds
        var cueTimings = new Dictionary<string, double>();
        foreach (var evt in payload.BookmarkEvents ?? new List<BookmarkEvent>())
        {
            // Azure Speech SDK offset is in 100-nanosecond ticks; convert to seconds
            double seconds = evt.AudioOffset / 10_000_000.0;
            cueTimings[evt.BookmarkName] = Math.Round(seconds, 3);
        }

        var timingMap = new TimingMap
        {
            SlideId = payload.SlideId,
            CueTimings = cueTimings
        };

        _logger.LogInformation("Extracted {Count} cue timings for slide {SlideId}", cueTimings.Count, payload.SlideId);

        var response = req.CreateResponse(System.Net.HttpStatusCode.OK);
        response.Headers.Add("Content-Type", "application/json");
        await response.WriteStringAsync(JsonSerializer.Serialize(timingMap));
        return response;
    }
}

// ── Request / Response models ─────────────────────────────────────────────────

public class BookmarkPayload
{
    public string SlideId { get; set; } = string.Empty;
    public List<BookmarkEvent>? BookmarkEvents { get; set; }
}

public class BookmarkEvent
{
    public string BookmarkName { get; set; } = string.Empty;
    public long AudioOffset { get; set; }  // 100-nanosecond ticks
}
