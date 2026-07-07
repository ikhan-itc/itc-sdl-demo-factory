namespace DemoFactory.Functions.Models;

public enum DeckStatus { Pending, Processing, Completed, Failed }

public class DemoDeck
{
    public string DeckId { get; set; } = Guid.NewGuid().ToString();
    public string? UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string PptxPath { get; set; } = string.Empty;
    public List<Slide> Slides { get; set; } = [];
    public string? OutputVideoPath { get; set; }
    public DeckStatus Status { get; set; } = DeckStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
