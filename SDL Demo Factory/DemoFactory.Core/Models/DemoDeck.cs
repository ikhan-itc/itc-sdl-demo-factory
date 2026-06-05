namespace DemoFactory.Core.Models;

public class DemoDeck
{
    public string DeckId { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string PptxPath { get; set; } = string.Empty;
    public List<Slide> Slides { get; set; } = new();
    public string OutputVideoPath { get; set; } = string.Empty;
    public DeckStatus Status { get; set; } = DeckStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum DeckStatus
{
    Pending,
    Processing,
    Completed,
    Failed
}
