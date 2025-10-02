using System.Diagnostics.Metrics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using Philosophers.Core;
using Philosophers.Infrastructure.Ipc;
using Philosophers.Shared;
using PhilosophersWorkerApp.Metrics;

namespace PhilosophersWorkerApp
{
    internal static class PhiloWorkerMetrics
    {
        public const string MeterName = "Philosophers.Worker";
        public const string MeterVersion = "1.0.2";
    }

    public class PhilosopherProcess
    {
        private const string PipeNameEnv = "PHILO_PIPE_NAME";
        private const string PipeNameDefault = "philosophers-ipc";

        private const string MetricsToggleEnv = "PHILO_WORKER_METRICS";       
        private const string MetricsPortEnv   = "PHILO_WORKER_METRICS_PORT";  

        public static async Task<int> Main(string[] args)
        {
            using var loggerFactory = LoggingSetup.CreateLoggerFactory("PhilosopherWorker");
            var startupLogger = loggerFactory.CreateLogger("PhilosopherWorker");

            if (args.Length < 4)
            {
                startupLogger.LogError("Invalid argument count: {Count}", args.Length);
                return ExitCodes.InvalidArguments;
            }

            if (!int.TryParse(args[0], out var id) ||
                !int.TryParse(args[1], out var timeToDie) ||
                !int.TryParse(args[2], out var timeToEat) ||
                !int.TryParse(args[3], out var timeToSleep))
            {
                startupLogger.LogError("Provided arguments are not valid integers: {Args}", args);
                return ExitCodes.InvalidArguments;
            }

            int? mealsTarget = (args.Length >= 5 && int.TryParse(args[4], out var m)) ? m : (int?)null;

            string pipeName = Environment.GetEnvironmentVariable(PipeNameEnv) ?? PipeNameDefault;

            
            string? metricsToggle = Environment.GetEnvironmentVariable(MetricsToggleEnv);
            string? metricsPortStr = Environment.GetEnvironmentVariable(MetricsPortEnv);
            Task? metricsTask = null;
            CancellationTokenSource? metricsCts = null;

            if (metricsToggle == "1")
            {
                int port = 9091; 
                if (int.TryParse(metricsPortStr, out var p) && p > 0) port = p;
                metricsCts = new CancellationTokenSource();
                metricsTask = StartMetricsServer(port, metricsCts.Token);
            }

            var options = new WorkerOptions(
                PhilosopherId: id,
                TimeToDie: TimeSpan.FromMilliseconds(timeToDie),
                TimeToEat: TimeSpan.FromMilliseconds(timeToEat),
                TimeToSleep: TimeSpan.FromMilliseconds(Math.Min(timeToSleep, timeToDie)),
                MealsTarget: mealsTarget,
                PipeName: pipeName);

            var services = new ServiceCollection();
            services.AddSingleton<ILoggerFactory>(loggerFactory);
            services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
            services.AddSingleton<IWorkerMetrics, OtelWorkerMetrics>();
            services.AddSingleton<IPhilosopherClientFactory, NamedPipePhilosopherClientFactory>();
            services.AddSingleton<IPhilosopherObserverFactory, WorkerPhilosopherObserverFactory>();
            services.AddSingleton<WorkerRuntime>();

            await using var provider = services.BuildServiceProvider();

            var runtime = provider.GetRequiredService<WorkerRuntime>();
            int resultCode;
            try
            {
                resultCode = await runtime.RunAsync(options, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                startupLogger.LogError(ex, "Worker {WorkerId} failed unexpectedly", id);
                resultCode = ExitCodes.UnexpectedError;
            }

            if (metricsCts is not null)
            {
                metricsCts.Cancel();
                if (metricsTask is not null)
                {
                    try { await metricsTask.ConfigureAwait(false); } catch { }
                }
                metricsCts.Dispose();
            }

            startupLogger.LogInformation("Worker {WorkerId} shutting down with code {ExitCode}", id, resultCode);
            return resultCode;
        }

        private static async Task StartMetricsServer(int port, CancellationToken ct)
        {
            var builder = WebApplication.CreateBuilder(new string[0]);
            builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
            builder.Services
                .AddOpenTelemetry()
                .ConfigureResource(r => r.AddService("PhilosopherWorker"))
                .WithMetrics(m =>
                {
                    m.AddRuntimeInstrumentation();
                    m.AddMeter("Philosophers.Worker");
                    m.AddPrometheusExporter();
                });

            var app = builder.Build();
            app.MapPrometheusScrapingEndpoint("/metrics");

            var lifetime = app.Services.GetRequiredService<Microsoft.Extensions.Hosting.IHostApplicationLifetime>();
            using var reg = ct.Register(() => lifetime.StopApplication());

            try { await app.RunAsync().ConfigureAwait(false); }
            catch (OperationCanceledException) { }
        }
    }
}
