using System.Collections.Generic;
using System.Diagnostics.Metrics;

namespace Philosophers.Infrastructure.Telemetry;

public sealed class LauncherMetricsPublisher : ILauncherMetrics
{
    private static readonly Meter s_meter = new("Philosophers.Launcher", "1.0.2");

    private readonly ObservableGauge<int> _forksGauge;
    private readonly ObservableGauge<int> _waitingGauge;
    private readonly Counter<long> _acquireGranted;
    private readonly Counter<long> _acquireTimeout;
    private readonly Counter<long> _releaseTotal;
    private readonly Counter<long> _ipcErrors;
    private readonly UpDownCounter<long> _activeClients;

    private Func<int>? _getForks;
    private Func<int>? _getWaiting;

    public LauncherMetricsPublisher()
    {
        _forksGauge = s_meter.CreateObservableGauge("forks_available", ObserveForks);
        _waitingGauge = s_meter.CreateObservableGauge("waiting_clients", ObserveWaiting);
        _acquireGranted = s_meter.CreateCounter<long>("launcher_acquire_granted_total");
        _acquireTimeout = s_meter.CreateCounter<long>("launcher_acquire_timeout_total");
        _releaseTotal = s_meter.CreateCounter<long>("launcher_release_total");
        _ipcErrors = s_meter.CreateCounter<long>("launcher_ipc_errors_total");
        _activeClients = s_meter.CreateUpDownCounter<long>("launcher_active_clients");
    }

    public void PublishForkState(Func<int> getForks, Func<int> getWaiting)
    {
        _getForks = getForks ?? throw new ArgumentNullException(nameof(getForks));
        _getWaiting = getWaiting ?? throw new ArgumentNullException(nameof(getWaiting));
    }

    public IDisposable TrackClientConnection()
    {
        _activeClients.Add(1);
        return new ActiveClientScope(_activeClients);
    }

    public void RecordAcquireResult(bool success)
    {
        if (success) _acquireGranted.Add(1);
        else _acquireTimeout.Add(1);
    }

    public void RecordRelease(int forks)
    {
        _releaseTotal.Add(forks);
    }

    public void RecordError(string category)
    {
        _ipcErrors.Add(1, new KeyValuePair<string, object?>("category", category));
    }

    private Measurement<int> ObserveForks()
    {
        return new Measurement<int>(_getForks?.Invoke() ?? 0);
    }

    private Measurement<int> ObserveWaiting()
    {
        return new Measurement<int>(_getWaiting?.Invoke() ?? 0);
    }

    private sealed class ActiveClientScope : IDisposable
    {
        private readonly UpDownCounter<long> _counter;
        private bool _disposed;

        public ActiveClientScope(UpDownCounter<long> counter)
        {
            _counter = counter;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _counter.Add(-1);
            _disposed = true;
        }
    }
}
