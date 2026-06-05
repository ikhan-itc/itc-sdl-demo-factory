namespace DemoFactory.Core.Models;

public class TimingMap
{
    public string SlideId { get; set; } = string.Empty;
    public Dictionary<string, double> CueTimings { get; set; } = new();
    public string? AudioFileReference { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
