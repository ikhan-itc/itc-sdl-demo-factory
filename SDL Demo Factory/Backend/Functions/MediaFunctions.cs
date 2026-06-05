using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Functions;

public class MediaFunctions(ILogger<MediaFunctions> logger)
{
    [Function("ServeMedia")]
    public IActionResult ServeMedia(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "media/{*filePath}")] HttpRequest req,
        string filePath)
    {
        // Serve output files (MP4, SRT, WAV) from the uploads/output directory
        var baseDirs = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DemoFactory"),
            Path.GetTempPath()
        };

        foreach (var baseDir in baseDirs)
        {
            var fullPath = Path.GetFullPath(Path.Combine(baseDir, filePath));
            // Prevent path traversal
            if (!fullPath.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase))
                continue;

            if (File.Exists(fullPath))
            {
                var contentType = Path.GetExtension(fullPath).ToLowerInvariant() switch
                {
                    ".mp4" => "video/mp4",
                    ".wav" => "audio/wav",
                    ".mp3" => "audio/mpeg",
                    ".srt" => "text/plain",
                    ".vtt" => "text/vtt",
                    ".png" => "image/png",
                    _ => "application/octet-stream"
                };

                logger.LogInformation("Serving media: {Path}", fullPath);
                var stream = File.OpenRead(fullPath);
                return new FileStreamResult(stream, contentType)
                {
                    FileDownloadName = Path.GetFileName(fullPath),
                    EnableRangeProcessing = true
                };
            }
        }

        return new NotFoundResult();
    }
}
