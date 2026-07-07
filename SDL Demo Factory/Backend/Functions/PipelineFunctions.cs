using DemoFactory.Functions.Models;
using DemoFactory.Functions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Functions;

public class PipelineFunctions(PipelineService pipeline, ILogger<PipelineFunctions> logger)
{
    [Function("PipelineRun")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "pipeline/run")] HttpRequest req)
    {
        logger.LogInformation("Pipeline run triggered");

        var deck = await req.ReadFromJsonAsync<DemoDeck>();
        if (deck == null)
            return new BadRequestObjectResult(new { error = "Invalid request body" });

        if (string.IsNullOrWhiteSpace(deck.DeckId))
            deck.DeckId = Guid.NewGuid().ToString();

        // Rendering can take several minutes (longer than the platform's HTTP timeout),
        // so run it in the background and let the client poll progress + result.
        ProgressStore.Update(deck.DeckId, 0, "Starting", "Initializing pipeline...");
        _ = Task.Run(async () =>
        {
            try
            {
                var result = await pipeline.RunAsync(deck);
                ProgressStore.SetResult(deck.DeckId, result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Background pipeline failed for {Deck}", deck.DeckId);
                ProgressStore.Update(deck.DeckId, 0, "Failed", ex.Message);
                ProgressStore.SetResult(deck.DeckId, new PipelineResult
                {
                    Success = false,
                    Message = $"Pipeline failed: {ex.Message}",
                    Errors = { ex.ToString() }
                });
            }
        });

        return new AcceptedResult { Value = new { deckId = deck.DeckId, accepted = true } };
    }

    [Function("PipelineResult")]
    public IActionResult Result(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "pipeline/result/{deckId}")] HttpRequest req,
        string deckId)
    {
        var result = ProgressStore.GetResult(deckId);
        if (result == null)
            return new NoContentResult();
        return new OkObjectResult(result);
    }

    [Function("PipelineProgress")]
    public IActionResult Progress(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "pipeline/progress/{deckId}")] HttpRequest req,
        string deckId)
    {
        var progress = ProgressStore.Get(deckId);
        if (progress == null)
            return new OkObjectResult(new { percent = 0, step = "Unknown", message = "No progress data" });

        return new OkObjectResult(new { percent = progress.Percent, step = progress.Step, message = progress.Message });
    }

    [Function("PipelineUpload")]
    public async Task<IActionResult> Upload(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "pipeline/upload")] HttpRequest req)
    {
        logger.LogInformation("File upload triggered");

        var file = req.Form.Files.FirstOrDefault();
        if (file == null || file.Length == 0)
            return new BadRequestObjectResult(new { error = "No file uploaded" });

        var uploadsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DemoFactory", "uploads");
        Directory.CreateDirectory(uploadsDir);

        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var sanitizedName = Path.GetFileName(file.FileName);
        var fileName = $"{timestamp}_{sanitizedName}";
        var filePath = Path.Combine(uploadsDir, fileName);

        using (var stream = File.Create(filePath))
        {
            await file.CopyToAsync(stream);
        }

        logger.LogInformation("Uploaded {File} ({Size} bytes)", fileName, file.Length);
        return new OkObjectResult(new { path = filePath, fileName, size = file.Length });
    }
}
