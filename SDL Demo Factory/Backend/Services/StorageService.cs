using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Functions.Services;

/// <summary>
/// Stores uploaded decks and generated videos in the Data Lake / blob account under a
/// per-user folder structure: {userId}/uploads/... and {userId}/videos/...
/// </summary>
public class StorageService(ILogger<StorageService> logger)
{
    private const string Container = "media";

    private BlobContainerClient GetContainer()
    {
        var conn = Environment.GetEnvironmentVariable("AzureWebJobsStorage")
                   ?? throw new InvalidOperationException("AzureWebJobsStorage is not configured");
        var client = new BlobContainerClient(conn, Container);
        client.CreateIfNotExists();
        return client;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AzureWebJobsStorage"));

    public async Task<string> UploadAsync(string userId, string subfolder, string fileName, Stream content)
    {
        var blobPath = $"{userId}/{subfolder}/{fileName}";
        var blob = GetContainer().GetBlobClient(blobPath);
        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = ContentType(fileName) }
        });
        logger.LogInformation("Uploaded blob {Path}", blobPath);
        return blobPath;
    }

    public async Task<string> UploadLocalAsync(string userId, string subfolder, string localPath)
    {
        await using var fs = File.OpenRead(localPath);
        return await UploadAsync(userId, subfolder, Path.GetFileName(localPath), fs);
    }

    public async Task<string> DownloadToTempAsync(string blobPath)
    {
        var local = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}_{Path.GetFileName(blobPath)}");
        var blob = GetContainer().GetBlobClient(blobPath);
        await blob.DownloadToAsync(local);
        return local;
    }

    /// <summary>Returns a read-only SAS URL for the blob (usable directly in a &lt;video&gt; tag).</summary>
    public string GetSasUrl(string blobPath, TimeSpan ttl)
    {
        var blob = GetContainer().GetBlobClient(blobPath);
        if (blob.CanGenerateSasUri)
        {
            var builder = new BlobSasBuilder(BlobSasPermissions.Read, DateTimeOffset.UtcNow.Add(ttl))
            {
                BlobContainerName = Container,
                BlobName = blobPath,
                Resource = "b"
            };
            return blob.GenerateSasUri(builder).ToString();
        }
        return blob.Uri.ToString();
    }

    /// <summary>
    /// Returns a write SAS URL so large files can be uploaded straight to storage
    /// from the browser, bypassing the Function's HTTP request-size limit.
    /// </summary>
    public (string blobPath, string uploadUrl) GetUploadSasUrl(string userId, string subfolder, string fileName, TimeSpan ttl)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var safeName = Path.GetFileName(fileName);
        var blobPath = $"{userId}/{subfolder}/{timestamp}_{safeName}";
        var blob = GetContainer().GetBlobClient(blobPath);
        if (blob.CanGenerateSasUri)
        {
            var builder = new BlobSasBuilder(
                BlobSasPermissions.Write | BlobSasPermissions.Create, DateTimeOffset.UtcNow.Add(ttl))
            {
                BlobContainerName = Container,
                BlobName = blobPath,
                Resource = "b"
            };
            return (blobPath, blob.GenerateSasUri(builder).ToString());
        }
        return (blobPath, blob.Uri.ToString());
    }

    public async Task<Stream?> OpenReadAsync(string blobPath)
    {
        var blob = GetContainer().GetBlobClient(blobPath);
        if (!await blob.ExistsAsync()) return null;
        return await blob.OpenReadAsync();
    }

    public static string ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".mp4" => "video/mp4",
        ".wav" => "audio/wav",
        ".mp3" => "audio/mpeg",
        ".srt" => "text/plain",
        ".vtt" => "text/vtt",
        ".png" => "image/png",
        ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        _ => "application/octet-stream"
    };
}
