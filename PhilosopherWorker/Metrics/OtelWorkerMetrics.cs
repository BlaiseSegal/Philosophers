using System;
using System.Diagnostics.Metrics;
using Philosophers.Core;

namespace PhilosophersWorkerApp.Metrics;

public sealed class OtelWorkerMetrics : IWorkerMetrics
{
    private static readonly Meter Meter = new(PhiloWorkerMetrics.MeterName, PhiloWorkerMetrics.MeterVersion);
    private static readonly Histogram<double> AcquireLatency = Meter.CreateHistogram<double>("philo_acquire_latency_ms");
    private static readonly Counter<long> AcquireAttempts = Meter.CreateCounter<long>("philo_acquire_attempts_total");
    private static readonly Counter<long> AcquireTimeouts = Meter.CreateCounter<long>("philo_acquire_timeouts_total");
    private static readonly Counter<long> Meals = Meter.CreateCounter<long>("meals_total");
    private static readonly Counter<long> Thinking = Meter.CreateCounter<long>("philo_thinking_transitions_total");
    private static readonly Counter<long> Sleeping = Meter.CreateCounter<long>("philo_sleep_transitions_total");
    private static readonly Counter<long> Completions = Meter.CreateCounter<long>("philo_completion_total");
    private static readonly Counter<long> Starvations = Meter.CreateCounter<long>("philo_starvation_total");
    private static readonly UpDownCounter<long> ActiveWorkers = Meter.CreateUpDownCounter<long>("philo_active_workers");

    public void RecordAcquireAttempt() => AcquireAttempts.Add(1);

    public void RecordAcquireSuccess(TimeSpan latency) => AcquireLatency.Record(latency.TotalMilliseconds);

    public void RecordAcquireTimeout(TimeSpan latency)
    {
        AcquireTimeouts.Add(1);
        AcquireLatency.Record(latency.TotalMilliseconds);
    }

    public void RecordMeal() => Meals.Add(1);

    public void RecordThinking() => Thinking.Add(1);

    public void RecordSleeping() => Sleeping.Add(1);

    public void RecordCompletion() => Completions.Add(1);

    public void RecordStarvation() => Starvations.Add(1);

    public IDisposable TrackActiveWorker() => new WorkerScope();

    private sealed class WorkerScope : IDisposable
    {
        private bool _disposed;

        public WorkerScope()
        {
            ActiveWorkers.Add(1);
        }

        public void Dispose()
        {
            if (_disposed) return;
            ActiveWorkers.Add(-1);
            _disposed = true;
        }
    }
}
