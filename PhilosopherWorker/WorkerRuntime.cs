using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Philosophers.Core;
using Philosophers.Shared;
using PhilosophersWorkerApp.Metrics;

namespace PhilosophersWorkerApp;

internal sealed class WorkerRuntime
{
    private readonly IPhilosopherClientFactory _clientFactory;
    private readonly IPhilosopherObserverFactory _observerFactory;
    private readonly IWorkerMetrics _metrics;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<WorkerRuntime> _logger;

    public WorkerRuntime(
        IPhilosopherClientFactory clientFactory,
        IPhilosopherObserverFactory observerFactory,
        IWorkerMetrics metrics,
        ILoggerFactory loggerFactory,
        ILogger<WorkerRuntime> logger)
    {
        _clientFactory = clientFactory;
        _observerFactory = observerFactory;
        _metrics = metrics;
        _loggerFactory = loggerFactory;
        _logger = logger;
    }

    public async Task<int> RunAsync(WorkerOptions options, CancellationToken cancellationToken)
    {
        using var activeScope = _metrics.TrackActiveWorker();

        var timeProvider = new RealTimeProvider();
        var random = new DefaultRandomProvider(options.PhilosopherId ^ Environment.TickCount);
        var retryPolicy = new BackoffRetryPolicy(baseDelayMs: 40, maxDelayMs: 600, random);

        var observerLogger = _loggerFactory.CreateLogger("PhilosopherObserver" + options.PhilosopherId);
        var observer = _observerFactory.Create(options.PhilosopherId, observerLogger);
        var clientLogger = _loggerFactory.CreateLogger("PhilosopherClient" + options.PhilosopherId);
        var client = await _clientFactory.CreateAsync(options.PipeName, timeProvider, clientLogger, cancellationToken).ConfigureAwait(false);

        try
        {
            _logger.LogInformation("Worker {WorkerId} starting with TTD={TimeToDie} eat={TimeToEat} sleep={TimeToSleep} target={Target}",
                options.PhilosopherId,
                options.TimeToDie,
                options.TimeToEat,
                options.TimeToSleep,
                options.MealsTarget);

            var simulator = new PhilosopherSimulator(
                client,
                observer,
                timeProvider,
                random,
                _metrics,
                retryPolicy,
                new PhilosopherSimulationOptions(
                    TimeToDie: options.TimeToDie,
                    TimeToEat: options.TimeToEat,
                    TimeToSleep: options.TimeToSleep,
                    MealsTarget: options.MealsTarget));

            var result = await simulator.RunAsync(cancellationToken).ConfigureAwait(false);

            return result switch
            {
                PhilosopherResult.Completed => ExitCodes.Success,
                PhilosopherResult.Starved => ExitCodes.StarvationDetected,
                PhilosopherResult.Cancelled => ExitCodes.Success,
                _ => ExitCodes.Success
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error for worker {WorkerId}", options.PhilosopherId);
            await Task.Delay(TimeSpan.FromMilliseconds(100), CancellationToken.None).ConfigureAwait(false);
            return ExitCodes.UnexpectedError;
        }
        finally
        {
            switch (client)
            {
                case IAsyncDisposable asyncDisposable:
                    await asyncDisposable.DisposeAsync().ConfigureAwait(false);
                    break;
                case IDisposable disposable:
                    disposable.Dispose();
                    break;
            }
        }
    }
}
