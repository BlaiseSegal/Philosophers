using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Philosophers.Infrastructure.Ipc;
using Philosophers.Infrastructure.Telemetry;
using Philosophers.Shared;

namespace PhilosophersDinnerApp;

public static class Program
{
    private const string PipeNameEnv = "PHILO_PIPE_NAME";
    private const string PipeNameDefault = "philosophers-ipc";
    private const string MetricsPortEnv = "LAUNCHER_METRICS_PORT";

    public static async Task<int> Main(string[] args)
    {
        using var loggerFactory = LoggingSetup.CreateLoggerFactory("PhilosophersDinner");
        var logger = loggerFactory.CreateLogger("PhilosophersDinner");

        if (!LauncherArgumentParser.TryParse(args, out var settings, out var parseError))
        {
            logger.LogError("Invalid CLI arguments: {Error}", parseError);
            Console.Error.WriteLine(parseError);
            return ExitCodes.InvalidArguments;
        }

        var pipeName = Environment.GetEnvironmentVariable(PipeNameEnv) ?? PipeNameDefault;
        var metricsPort = TryReadPort(Environment.GetEnvironmentVariable(MetricsPortEnv), 9090);

        var options = new LauncherOptions(
            PhilosopherCount: settings.PhilosopherCount,
            TimeToDie: TimeSpan.FromMilliseconds(settings.TimeToDieMs),
            TimeToEat: TimeSpan.FromMilliseconds(settings.TimeToEatMs),
            TimeToSleep: TimeSpan.FromMilliseconds(settings.TimeToSleepMs),
            MealsPerPhilosopher: settings.MealsPerPhilosopher,
            PipeName: pipeName,
            MetricsPort: metricsPort);

        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(loggerFactory);
        services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
        services.AddSingleton<ILauncherMetrics, LauncherMetricsPublisher>();
        services.AddSingleton<IForkCoordinatorFactory, ForkCoordinatorFactory>();
        services.AddSingleton<IPhilosopherCommandHandler, PhilosopherCommandHandler>();
        services.AddSingleton<NamedPipeServer>();
        services.AddSingleton<IMetricsHost, PrometheusMetricsHost>();
        services.AddSingleton<IWorkerProcessManager, WorkerProcessManager>();
        services.AddSingleton<IWorkerPathResolver, WorkerPathResolver>();
        services.AddSingleton<LauncherRuntime>();

        await using var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<LauncherRuntime>();
        using var runScope = logger.BeginScope("pipe:{Pipe} launcherInstanceId:{Instance}", options.PipeName, Guid.NewGuid().ToString("N"));

        try
        {
            return await runtime.RunAsync(options, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Launcher failed unexpectedly");
            return ExitCodes.UnexpectedError;
        }
    }

    private static int TryReadPort(string? value, int fallback)
    {
        return int.TryParse(value, out var port) && port > 0 ? port : fallback;
    }
}
