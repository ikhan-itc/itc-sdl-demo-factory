using DemoFactory.Functions.Services;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services.AddSingleton<SpeechService>();
builder.Services.AddSingleton<VideoExportService>();
builder.Services.AddSingleton<PipelineService>();

builder.Build().Run();
