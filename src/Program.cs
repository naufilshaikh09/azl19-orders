using System.Reflection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks().AddCheck<ReleaseCheck>("release");

var app = builder.Build();

// STEP 7: the build stamps its version into the code, so every copy can say what it runs.
var version = typeof(Program).Assembly
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";

// The slot name comes from configuration. One build, different settings in each place.
app.MapGet("/version", (IConfiguration configuration) =>
    new { version, slot = configuration["Lab:Slot"] ?? "not set" });

// STEP 8: the pipeline lets a build go further only when this answers 200.
app.MapHealthChecks("/health");

app.Run();

sealed class ReleaseCheck(IConfiguration configuration, ILogger<ReleaseCheck> logger) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        // A stand-in for a real startup check, such as "can I reach my database?".
        // The value is in appsettings.json, so it travels with the release.
        if (configuration.GetValue("Lab:Healthy", false))
        {
            return Task.FromResult(HealthCheckResult.Healthy());
        }

        logger.LogWarning("STEP 8: this build reports itself unhealthy");
        return Task.FromResult(HealthCheckResult.Unhealthy());
    }
}
