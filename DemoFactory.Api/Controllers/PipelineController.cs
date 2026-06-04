using DemoFactory.Core.Interfaces;
using DemoFactory.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace DemoFactory.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PipelineController : ControllerBase
{
    private readonly IOrchestrationService _orchestration;
    private readonly ILogger<PipelineController> _logger;
    private readonly IWebHostEnvironment _env;

    public PipelineController(IOrchestrationService orchestration, ILogger<PipelineController> logger, IWebHostEnvironment env)
    {
        _orchestration = orchestration;
        _logger = logger;
        _env = env;
    }

    /// <summary>Runs the full narration pipeline for a deck.</summary>
    [HttpPost("run")]
    [ProducesResponseType(typeof(PipelineResult), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> RunPipeline([FromBody] DemoDeck deck)
    {
        if (deck == null || string.IsNullOrWhiteSpace(deck.PptxPath))
            return BadRequest("DemoDeck with a valid PptxPath is required.");

        _logger.LogInformation("Pipeline requested for deck {DeckId}", deck.DeckId);
        var result = await _orchestration.RunAsync(deck);

        return result.Success ? Ok(result) : StatusCode(500, result);
    }

    /// <summary>Upload a PPTX file for processing.</summary>
    [HttpPost("upload")]
    [DisableRequestSizeLimit]
    public async Task<IActionResult> UploadPptx([FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded.");

        if (!file.FileName.EndsWith(".pptx", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Only .pptx files are supported.");

        var uploadsDir = Path.Combine(_env.WebRootPath, "demo", "uploads");
        Directory.CreateDirectory(uploadsDir);

        var safeFileName = Path.GetFileNameWithoutExtension(file.FileName)
            .Replace(" ", "_") + "_" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".pptx";
        var filePath = Path.Combine(uploadsDir, safeFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        _logger.LogInformation("PPTX uploaded: {Path} ({Size} bytes)", filePath, file.Length);

        return Ok(new { path = filePath, fileName = safeFileName, size = file.Length });
    }
}
