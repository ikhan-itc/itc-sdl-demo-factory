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

        var result = await pipeline.RunAsync(deck);
        return new OkObjectResult(result);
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
