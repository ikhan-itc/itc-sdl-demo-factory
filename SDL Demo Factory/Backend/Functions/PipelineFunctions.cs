using DemoFactory.Functions.Models;
using DemoFactory.Functions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Functions;

public class PipelineFunctions(PipelineService pipeline, StorageService storage, TokenService tokens, ILogger<PipelineFunctions> logger)
{
    [Function("PipelineRun")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "pipeline/run")] HttpRequest req)
    {
        var userId = AuthHelper.GetUserId(req, tokens);
        if (userId == null) return new UnauthorizedResult();
        logger.LogInformation("Pipeline run triggered for user {User}", userId);

        var deck = await req.ReadFromJsonAsync<DemoDeck>();
        if (deck == null)
            return new BadRequestObjectResult(new { error = "Invalid request body" });

        deck.UserId = userId;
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
        var userId = AuthHelper.GetUserId(req, tokens);
        if (userId == null) return new UnauthorizedResult();
        logger.LogInformation("File upload triggered for user {User}", userId);

        var file = req.Form.Files.FirstOrDefault();
        if (file == null || file.Length == 0)
            return new BadRequestObjectResult(new { error = "No file uploaded" });

        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var fileName = $"{timestamp}_{Path.GetFileName(file.FileName)}";
        await using var stream = file.OpenReadStream();
        var blobPath = await storage.UploadAsync(userId, "uploads", fileName, stream);

        logger.LogInformation("Uploaded {File} ({Size} bytes) to {Blob}", fileName, file.Length, blobPath);
        return new OkObjectResult(new { path = blobPath, fileName, size = file.Length });
    }

    [Function("PipelineUploadUrl")]
    public async Task<IActionResult> UploadUrl(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "pipeline/upload-url")] HttpRequest req)
    {
        var userId = AuthHelper.GetUserId(req, tokens);
        if (userId == null) return new UnauthorizedResult();

        var body = await req.ReadFromJsonAsync<UploadUrlRequest>();
        var fileName = string.IsNullOrWhiteSpace(body?.FileName) ? "upload.pptx" : body!.FileName;

        // Issue a short-lived write SAS so the browser uploads large files straight to
        // the Data Lake (avoids the Function HTTP request-size limit).
        var (blobPath, uploadUrl) = storage.GetUploadSasUrl(userId, "uploads", fileName, TimeSpan.FromMinutes(30));
        logger.LogInformation("Issued upload URL for user {User}: {Blob}", userId, blobPath);
        return new OkObjectResult(new { uploadUrl, path = blobPath });
    }
}

public class UploadUrlRequest
{
    public string? FileName { get; set; }
}
