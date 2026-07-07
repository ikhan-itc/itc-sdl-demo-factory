using DemoFactory.Functions.Services;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services.AddSingleton<SpeechService>();
builder.Services.AddSingleton<VideoExportService>();
builder.Services.AddSingleton<StorageService>();
builder.Services.AddSingleton<PipelineService>();
builder.Services.AddSingleton<UserStore>();
builder.Services.AddSingleton<EmailService>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<AuthService>();

builder.Build().Run();
