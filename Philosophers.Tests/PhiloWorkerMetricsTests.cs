using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using Philosophers.Core;
using PhilosophersWorkerApp.Metrics;
using Xunit;

namespace Philosophers.Tests;

public sealed class PhiloWorkerMetricsTests
{
    [Fact]
    public void AcquireLatencyHistogram_RecordsMeasurement()
    {
        using var listener = new MeterListener();
        var measurements = new List<double>();

        listener.InstrumentPublished = (instrument, thisListener) =>
        {
            if (instrument.Name == "philo_acquire_latency_ms")
            {
                thisListener.EnableMeasurementEvents(instrument);
            }
        };

        listener.SetMeasurementEventCallback<double>((instrument, value, tags, state) =>
        {
            measurements.Add(value);
        });

        listener.Start();

        IWorkerMetrics metrics = new OtelWorkerMetrics();
        metrics.RecordAcquireSuccess(TimeSpan.FromMilliseconds(42.5));
        listener.RecordObservableInstruments();

        Assert.Contains(42.5, measurements);
    }

    [Fact]
    public void MealsTotalCounter_Increments()
    {
        using var listener = new MeterListener();
        var totals = new List<long>();

        listener.InstrumentPublished = (instrument, thisListener) =>
        {
            if (instrument.Name == "meals_total")
            {
                thisListener.EnableMeasurementEvents(instrument);
            }
        };

        listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) =>
        {
            totals.Add(value);
        });

        listener.Start();

        IWorkerMetrics metrics = new OtelWorkerMetrics();
        metrics.RecordMeal();
        listener.RecordObservableInstruments();

        Assert.Contains(1L, totals);
    }
}
