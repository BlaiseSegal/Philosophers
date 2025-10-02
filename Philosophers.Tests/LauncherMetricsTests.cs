using System.Collections.Generic;
using System.Diagnostics.Metrics;
using Philosophers.Infrastructure.Telemetry;
using Xunit;

namespace Philosophers.Tests;

public sealed class LauncherMetricsTests
{
    [Fact]
    public void Gauges_ReflectPublishedState()
    {
        var forks = 4;
        var waiting = 2;
        var metrics = new LauncherMetricsPublisher();
        metrics.PublishForkState(() => forks, () => waiting);

        using var listener = new MeterListener();
        var observed = new Dictionary<string, int>();

        listener.InstrumentPublished = (instrument, thisListener) =>
        {
            if (instrument.Meter.Name == "Philosophers.Launcher")
            {
                thisListener.EnableMeasurementEvents(instrument);
            }
        };

        listener.SetMeasurementEventCallback<int>((instrument, measurement, tags, state) =>
        {
            observed[instrument.Name] = measurement;
        });

        listener.Start();
        listener.RecordObservableInstruments();

        Assert.True(observed.TryGetValue("forks_available", out var forksValue));
        Assert.True(observed.TryGetValue("waiting_clients", out var waitingValue));
        Assert.Equal(4, forksValue);
        Assert.Equal(2, waitingValue);
    }
}
