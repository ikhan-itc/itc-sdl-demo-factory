using DemoFactory.Functions.Models;
using DemoFactory.Functions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Functions;

public class SlideFunctions(PipelineService pipeline, ILogger<SlideFunctions> logger)
{
    [Function("ExtractScript")]
    public IActionResult ExtractScript(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "slides/extract-script")] HttpRequest req)
    {
        logger.LogInformation("Extract script triggered");

        var body = req.ReadFromJsonAsync<ExtractScriptRequest>().Result;
        if (body == null || string.IsNullOrWhiteSpace(body.PptxPath))
            return new BadRequestObjectResult(new { error = "pptxPath is required" });

        if (!System.IO.File.Exists(body.PptxPath))
            return new NotFoundObjectResult(new { error = $"File not found: {body.PptxPath}" });

        var scripts = pipeline.ExtractScript(body.PptxPath);
        return new OkObjectResult(scripts);
    }

    [Function("GenerateSsml")]
    public IActionResult GenerateSsml(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "slides/generate-ssml")] HttpRequest req)
    {
        logger.LogInformation("Generate SSML triggered");

        var slide = req.ReadFromJsonAsync<Slide>().Result;
        if (slide == null)
            return new BadRequestObjectResult(new { error = "Invalid slide data" });

        var ssml = PipelineService.GenerateSsml(slide);
        return new OkObjectResult(new { ssml });
    }
}

public record ExtractScriptRequest(string PptxPath);
