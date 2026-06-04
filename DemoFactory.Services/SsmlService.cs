using System.Text;
using DemoFactory.Core.Interfaces;
using DemoFactory.Core.Models;

namespace DemoFactory.Services;

public class SsmlService : ISsmlService
{
    public string GenerateSsml(Slide slide)
    {
        var sb = new StringBuilder();
        sb.Append("<speak version=\"1.0\" xmlns=\"http://www.w3.org/2001/10/synthesis\" xml:lang=\"en-US\">");
        sb.Append("<voice name=\"en-US-JennyNeural\">");

        // Generate natural presenter narration
        var narration = GeneratePresenterNarration(slide);
        sb.Append($"<bookmark mark=\"{slide.SlideId}_title\"/>");
        sb.Append(EscapeXml(narration));

        sb.Append("</voice>");
        sb.Append("</speak>");
        return sb.ToString();
    }

    /// <summary>
    /// Generates a natural presenter-style narration from slide content.
    /// If speaker notes exist, use those directly. Otherwise, build narration from title + bullets.
    /// </summary>
    public static string GeneratePresenterNarration(Slide slide)
    {
        // If the slide has explicit speaker notes/script, prefer that
        if (!string.IsNullOrWhiteSpace(slide.Script) && slide.Script.Length > 20)
            return slide.Script;
        if (!string.IsNullOrWhiteSpace(slide.SpeakerNotes) && slide.SpeakerNotes.Length > 20)
            return slide.SpeakerNotes;

        var parts = new List<string>();
        var title = slide.Title?.Trim() ?? "";
        var bullets = slide.BulletPoints?.Where(b => !string.IsNullOrWhiteSpace(b) && b.Trim().Length > 2).ToList()
                      ?? new List<string>();

        // Skip trivial titles (numbers, single chars)
        bool hasTitle = title.Length > 2 && !int.TryParse(title, out _);

        if (hasTitle && bullets.Count > 0)
        {
            // Title + bullets → conversational narration
            parts.Add($"Let's look at {title}.");
            if (bullets.Count == 1)
            {
                parts.Add(bullets[0].TrimEnd('.') + ".");
            }
            else
            {
                parts.Add("The key points are:");
                foreach (var b in bullets.Take(6))
                {
                    parts.Add(b.TrimEnd('.') + ".");
                }
            }
        }
        else if (hasTitle)
        {
            // Title only — introduce it
            parts.Add($"Now, let's discuss {title}.");
        }
        else if (bullets.Count > 0)
        {
            // No usable title, just bullets
            foreach (var b in bullets.Take(6))
            {
                parts.Add(b.TrimEnd('.') + ".");
            }
        }
        else
        {
            // Nothing usable — generate a brief transition
            parts.Add("Moving on to the next section.");
        }

        return string.Join(" ", parts);
    }

    private static string EscapeXml(string input) =>
        input.Replace("&", "&amp;")
             .Replace("<", "&lt;")
             .Replace(">", "&gt;")
             .Replace("\"", "&quot;")
             .Replace("'", "&apos;");
}
