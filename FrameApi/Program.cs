using System.Text.Json;
using FrameApi.Infrastructure;
using FrameApi.Repositories;
using FrameApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(o =>
{
    // camelCase JSON: frameId, frameUrl, detections, ...
    o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

// Config (sane defaults for steady latency)
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));

// In-memory persistence (bounded to keep latency stable under sustained load)
builder.Services.AddSingleton<IDetectionRepository, InMemoryDetectionRepository>();
builder.Services.AddSingleton<IAlertRepository, InMemoryAlertRepository>();

// Business logic
builder.Services.AddSingleton<IFrameProcessor, FrameProcessor>();

var app = builder.Build();

app.MapControllers();

app.Run();

// Required for integration tests (WebApplicationFactory<Program>)
public partial class Program { }
