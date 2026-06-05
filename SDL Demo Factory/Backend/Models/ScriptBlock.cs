namespace DemoFactory.Functions.Models;

public class ScriptBlock
{
    public string SlideId { get; set; } = string.Empty;
    public string TitleText { get; set; } = string.Empty;
    public List<string> BulletPoints { get; set; } = [];
    public List<string> TransitionCues { get; set; } = [];
    public string NarrationText { get; set; } = string.Empty;
}
