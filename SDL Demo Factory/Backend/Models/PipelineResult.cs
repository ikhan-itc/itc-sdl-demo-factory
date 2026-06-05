namespace DemoFactory.Functions.Models;

public class PipelineResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? OutputPath { get; set; }
    public string? SubtitlePath { get; set; }
    public List<string> Errors { get; set; } = [];
}
