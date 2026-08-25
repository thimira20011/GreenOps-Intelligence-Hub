using GreenOps.CodeAnalyzer;
using GreenOps.ResourceMonitor;
using GreenOps.SciCalculator;
using GreenOps.Shared.Data;
using GreenOps.Shared.Interfaces;
using GreenOps.Api;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Prometheus;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ── Serilog structured logging ─────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
    .Enrich.FromLogContext()
    .CreateLogger();
builder.Host.UseSerilog();

// ── Configuration ──────────────────────────────────────────────────────────
var isDemo = string.Equals(
    builder.Configuration["GREENOPS_MODE"] ?? Environment.GetEnvironmentVariable("GREENOPS_MODE"),
    "demo", StringComparison.OrdinalIgnoreCase);

// ── Database ───────────────────────────────────────────────────────────────
var dbPath = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=greenops.db";
builder.Services.AddDbContext<GreenOpsDbContext>(opt => opt.UseSqlite(dbPath));

// ── Services ───────────────────────────────────────────────────────────────
if (isDemo)
{
    Log.Information("🌿 GreenOps starting in DEMO mode — no Azure subscription required");
    builder.Services.AddScoped<IResourceMonitorService, DemoResourceMonitorService>();
}
else
{
    Log.Information("☁️  GreenOps starting in AZURE mode");
    builder.Services.AddScoped<IResourceMonitorService, AzureResourceMonitorService>();
}

builder.Services.AddScoped<ISciCalculatorService, SciCalculatorService>();
builder.Services.AddScoped<ICodeAnalyzerService, CodeAnalyzerService>();
builder.Services.AddScoped<OllamaAiAdvisor>();

// Ollama HTTP client — points to local Ollama or configured URL
var ollamaUrl = builder.Configuration["Ollama:BaseUrl"] ?? "http://localhost:11434/";
builder.Services.AddHttpClient<OllamaAiAdvisor>(c =>
{
    c.BaseAddress = new Uri(ollamaUrl);
    c.Timeout = TimeSpan.FromSeconds(30);
});

// Background polling service
builder.Services.AddHostedService<ResourcePollingBackgroundService>();

// ── OpenTelemetry ──────────────────────────────────────────────────────────
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("GreenOps.Api"))
    .WithTracing(t => t.AddAspNetCoreInstrumentation());

// ── Swagger / OpenAPI ──────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

// ── DB migration on startup ────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var ctx = scope.ServiceProvider.GetRequiredService<GreenOpsDbContext>();
    await ctx.Database.EnsureCreatedAsync();
}

// ── Prometheus metrics endpoint ────────────────────────────────────────────
app.UseMetricServer();          // exposes /metrics for Prometheus scraping
app.UseHttpMetrics();           // tracks request count, duration, status codes

// ── Health check ───────────────────────────────────────────────────────────
app.MapGet("/health", () => new
{
    status = "healthy",
    mode = isDemo ? "demo" : "azure",
    timestamp = DateTimeOffset.UtcNow,
    version = "1.0.0"
}).WithTags("Health");

// ── Register endpoint groups ───────────────────────────────────────────────
app.MapResourceEndpoints();
app.MapSciEndpoints();
app.MapAnalyzerEndpoints();

app.Run();
