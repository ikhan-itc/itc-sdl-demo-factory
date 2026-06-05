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

        ProgressStore.Update(deck.DeckId, 0, "Starting", "Initializing pipeline...");
        var result = await pipeline.RunAsync(deck);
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
