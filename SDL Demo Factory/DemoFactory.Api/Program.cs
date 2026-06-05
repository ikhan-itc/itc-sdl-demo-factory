using DemoFactory.Api;
using DemoFactory.Core.Interfaces;
using DemoFactory.Data;
using DemoFactory.Infrastructure;
using DemoFactory.Services;
using Microsoft.PowerPlatform.Dataverse.Client;

var builder = WebApplication.CreateBuilder(args);

// ── Configuration ─────────────────────────────────────────────────────────────
var config = builder.Configuration;
var speechKey     = config["Azure:SpeechKey"]    ?? string.Empty;
var speechRegion  = config["Azure:SpeechRegion"] ?? "eastus";
var keyVaultUri   = config["Azure:KeyVaultUri"]  ?? string.Empty;
var blobConnStr   = config["Azure:StorageConnectionString"] ?? string.Empty;
var blobContainer = config["Azure:AudioContainer"] ?? "demo-audio";
var dataverseConn = config["Dataverse:ConnectionString"] ?? string.Empty;

bool isLocalDev = speechKey.Contains("__SET_") || string.IsNullOrWhiteSpace(speechKey);

// ── Services ──────────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 50_000_000; // 50 MB
});
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 50_000_000; // 50 MB
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Demo Factory API", Version = "v1" });
});

// Core services
builder.Services.AddSingleton<ISsmlService, SsmlService>();
builder.Services.AddSingleton<ITimingService>(sp =>
    new TimingService(sp.GetRequiredService<ILogger<TimingService>>()));

// Speech service — real or stub
if (isLocalDev)
{
    builder.Services.AddSingleton<ISpeechService>(sp =>
        new StubSpeechService(sp.GetRequiredService<ILogger<StubSpeechService>>()));
}
else
{
    builder.Services.AddSingleton<ISpeechService>(sp =>
        new SpeechService(speechKey, speechRegion, sp.GetRequiredService<ILogger<SpeechService>>()));
}

builder.Services.AddSingleton<IPowerPointService>(sp =>
    new PowerPointService(sp.GetRequiredService<ILogger<PowerPointService>>()));

// Audio storage — real or stub
if (isLocalDev || string.IsNullOrWhiteSpace(blobConnStr) || blobConnStr.Contains("__SET_"))
{
    var localAudioPath = Path.Combine(builder.Environment.ContentRootPath, "wwwroot", "demo");
    builder.Services.AddSingleton<IAudioStorageService>(sp =>
        new StubAudioStorageService(localAudioPath, sp.GetRequiredService<ILogger<StubAudioStorageService>>()));
}
else
{
    builder.Services.AddSingleton<IAudioStorageService>(sp =>
        new BlobAudioStorageService(blobConnStr, blobContainer, sp.GetRequiredService<ILogger<BlobAudioStorageService>>()));
}

// Dataverse — real or stub
if (!string.IsNullOrWhiteSpace(dataverseConn) && !dataverseConn.Contains("__SET_"))
{
    builder.Services.AddSingleton<IDataverseService>(sp =>
    {
        var client = new ServiceClient(dataverseConn);
        return new DataverseService(client, sp.GetRequiredService<ILogger<DataverseService>>());
    });
}
else
{
    builder.Services.AddSingleton<IDataverseService>(sp =>
        new StubDataverseService(sp.GetRequiredService<ILogger<StubDataverseService>>()));
}

// Key Vault
if (!string.IsNullOrWhiteSpace(keyVaultUri) && !keyVaultUri.Contains("<your-vault>"))
{
    builder.Services.AddSingleton<ISecretProvider>(sp =>
        new KeyVaultSecretProvider(keyVaultUri, sp.GetRequiredService<ILogger<KeyVaultSecretProvider>>()));
}

// Video export — stub for local dev (production would use FFmpeg or PPT COM automation)
builder.Services.AddSingleton<IVideoExportService>(sp =>
    new StubVideoExportService(sp.GetRequiredService<ILogger<StubVideoExportService>>()));

builder.Services.AddScoped<IOrchestrationService, OrchestrationService>();

// ── App Pipeline ──────────────────────────────────────────────────────────────
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// app.UseHttpsRedirection(); // disabled — dev server is HTTP only
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    ServeUnknownFileTypes = false,
    ContentTypeProvider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider(
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".mp4", "video/mp4" },
            { ".wav", "audio/wav" },
            { ".mp3", "audio/mpeg" },
            { ".srt", "text/plain" },
            { ".vtt", "text/vtt" },
            { ".pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation" },
            { ".html", "text/html" },
            { ".css", "text/css" },
            { ".js", "application/javascript" },
            { ".json", "application/json" },
            { ".png", "image/png" },
            { ".jpg", "image/jpeg" },
            { ".ico", "image/x-icon" },
            { ".svg", "image/svg+xml" },
        })
});
app.UseAuthorization();
app.MapControllers();

app.Run();
