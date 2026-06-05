using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Azure.Storage.Blobs;
using DemoFactory.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Infrastructure;

/// <summary>Azure Key Vault secret provider using DefaultAzureCredential (Managed Identity / local dev).</summary>
public class KeyVaultSecretProvider : ISecretProvider
{
    private readonly SecretClient _client;
    private readonly ILogger<KeyVaultSecretProvider> _logger;

    public KeyVaultSecretProvider(string vaultUri, ILogger<KeyVaultSecretProvider> logger)
    {
        _client = new SecretClient(new Uri(vaultUri), new DefaultAzureCredential());
        _logger = logger;
    }

    public async Task<string> GetSecretAsync(string secretName)
    {
        _logger.LogInformation("Retrieving secret: {SecretName}", secretName);
        var secret = await _client.GetSecretAsync(secretName);
        return secret.Value.Value;
    }
}

/// <summary>Azure Blob Storage service for audio file persistence.</summary>
public class BlobAudioStorageService : IAudioStorageService
{
    private readonly BlobContainerClient _containerClient;
    private readonly ILogger<BlobAudioStorageService> _logger;

    public BlobAudioStorageService(string connectionString, string containerName, ILogger<BlobAudioStorageService> logger)
    {
        _containerClient = new BlobContainerClient(connectionString, containerName);
        _logger = logger;
    }

    public async Task<string> UploadAudioAsync(string slideId, byte[] audioData)
    {
        await _containerClient.CreateIfNotExistsAsync();

        var blobName = $"audio/{slideId}/{DateTime.UtcNow:yyyyMMddHHmmss}.mp3";
        var blobClient = _containerClient.GetBlobClient(blobName);

        using var stream = new MemoryStream(audioData);
        await blobClient.UploadAsync(stream, overwrite: true);

        _logger.LogInformation("Uploaded audio for {SlideId} to {BlobUri}", slideId, blobClient.Uri);
        return blobClient.Uri.ToString();
    }

    public async Task<byte[]> DownloadAudioAsync(string blobUri)
    {
        var blobClient = new BlobClient(new Uri(blobUri), new DefaultAzureCredential());
        var response = await blobClient.DownloadContentAsync();
        return response.Value.Content.ToArray();
    }
}
