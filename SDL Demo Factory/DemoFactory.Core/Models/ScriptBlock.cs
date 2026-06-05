namespace DemoFactory.Core.Models;

public class ScriptBlock
{
    public string SlideId { get; set; } = string.Empty;
    public string TitleText { get; set; } = string.Empty;
    public List<string> BulletPoints { get; set; } = new();
    public List<string> TransitionCues { get; set; } = new();
    public string NarrationText { get; set; } = string.Empty;
}
