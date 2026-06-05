namespace DemoFactory.Core.Models;

public class Slide
{
    public string SlideId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<string> BulletPoints { get; set; } = new();
    public string Script { get; set; } = string.Empty;
    public int SlideNumber { get; set; }
    public string? SpeakerNotes { get; set; }
}
