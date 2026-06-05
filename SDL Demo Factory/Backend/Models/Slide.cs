namespace DemoFactory.Functions.Models;

public class Slide
{
    public string SlideId { get; set; } = string.Empty;
    public string? Title { get; set; }
    public List<string> BulletPoints { get; set; } = [];
    public string? Script { get; set; }
    public int SlideNumber { get; set; }
    public string? SpeakerNotes { get; set; }
}
