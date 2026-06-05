using DemoFactory.Core.Interfaces;
using DemoFactory.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace DemoFactory.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SlidesController : ControllerBase
{
    private readonly IPowerPointService _powerPoint;
    private readonly ISsmlService _ssml;
    private readonly ILogger<SlidesController> _logger;

    public SlidesController(IPowerPointService powerPoint, ISsmlService ssml, ILogger<SlidesController> logger)
    {
        _powerPoint = powerPoint;
        _ssml = ssml;
        _logger = logger;
    }

    /// <summary>Extracts scripts from a PPTX file.</summary>
    [HttpPost("extract-script")]
    [ProducesResponseType(typeof(List<ScriptBlock>), 200)]
    public async Task<IActionResult> ExtractScript([FromBody] ExtractScriptRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.PptxPath))
            return BadRequest("PptxPath is required.");

        var scripts = await _powerPoint.ExtractScriptAsync(request.PptxPath);
        return Ok(scripts);
    }

    /// <summary>Generates SSML markup for a single slide.</summary>
    [HttpPost("generate-ssml")]
    [ProducesResponseType(typeof(string), 200)]
    public IActionResult GenerateSsml([FromBody] Slide slide)
    {
        var ssml = _ssml.GenerateSsml(slide);
        return Content(ssml, "application/xml");
    }
}

public class ExtractScriptRequest
{
    public string PptxPath { get; set; } = string.Empty;
}
