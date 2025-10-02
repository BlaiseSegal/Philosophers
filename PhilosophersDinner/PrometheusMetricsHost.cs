using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace PhilosophersDinnerApp;

internal sealed class PrometheusMetricsHost : IMetricsHost
{
    public async Task RunAsync(int port, CancellationToken cancellationToken)
    {
        var builder = WebApplication.CreateBuilder(Array.Empty<string>());
        builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
        builder.Services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("PhilosophersDinner"))
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation();
                metrics.AddRuntimeInstrumentation();
                metrics.AddMeter("Philosophers.Launcher", "Philosophers.Worker");
                metrics.AddPrometheusExporter();
            });

        var app = builder.Build();
        app.MapPrometheusScrapingEndpoint("/metrics");

        var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
        using var registration = cancellationToken.Register(() => lifetime.StopApplication());

        try { await app.RunAsync(cancellationToken).ConfigureAwait(false); }
        catch (OperationCanceledException) { }
    }
}
