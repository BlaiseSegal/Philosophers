using System;
using Microsoft.Extensions.Logging;
using Philosophers.Core;

namespace PhilosophersWorkerApp;

internal sealed class WorkerPhilosopherObserver : IPhilosopherObserver
{
    private readonly ILogger _logger;
    private readonly int _philosopherId;

    public WorkerPhilosopherObserver(ILogger logger, int philosopherId)
    {
        _logger = logger;
        _philosopherId = philosopherId;
    }

    public void OnThinking(TimeSpan elapsed) =>
        _logger.LogInformation("[{Elapsed}] Philosopher {Id}: is thinking.", elapsed.TotalMilliseconds, _philosopherId);

    public void OnHungry(TimeSpan elapsed)
    {
        _logger.LogInformation("[{Elapsed}] Philosopher {Id}: is hungry, requesting forks.", elapsed.TotalMilliseconds, _philosopherId);
    }

    public void OnAcquireResult(bool success, TimeSpan latency, TimeSpan elapsed)
    {
        if (success)
        {
            _logger.LogInformation("[{Elapsed}] Philosopher {Id}: acquired forks in {Latency} ms.", elapsed.TotalMilliseconds, _philosopherId, latency.TotalMilliseconds);
        }
        else
        {
            _logger.LogWarning("[{Elapsed}] Philosopher {Id}: acquire failed after {Latency} ms.", elapsed.TotalMilliseconds, _philosopherId, latency.TotalMilliseconds);
        }
    }

    public void OnEating(TimeSpan elapsed)
    {
        _logger.LogInformation("[{Elapsed}] Philosopher {Id}: is eating.", elapsed.TotalMilliseconds, _philosopherId);
    }

    public void OnMealCompleted(int mealsCompleted, TimeSpan elapsed)
    {
        _logger.LogInformation("[{Elapsed}] Philosopher {Id}: finished meal #{Meal}.", elapsed.TotalMilliseconds, _philosopherId, mealsCompleted);
    }

    public void OnSleeping(TimeSpan elapsed) =>
        _logger.LogInformation("[{Elapsed}] Philosopher {Id}: is sleeping.", elapsed.TotalMilliseconds, _philosopherId);

    public void OnFinished(TimeSpan elapsed) =>
        _logger.LogInformation("[{Elapsed}] Philosopher {Id}: finished required meals, leaving the table.", elapsed.TotalMilliseconds, _philosopherId);

    public void OnStarved(TimeSpan elapsed) =>
        _logger.LogError("[{Elapsed}] Philosopher {Id}: died (starvation).", elapsed.TotalMilliseconds, _philosopherId);
}
