using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Philosophers.Core;
using PhilosophersWorkerApp.Metrics;
using Xunit;

namespace Philosophers.Tests;

public sealed class PhilosopherSimulatorTests
{
    [Fact]
    public async Task RunAsync_Completes_WhenMealsTargetReached()
    {
        var timeProvider = new ManualTimeProvider();
        var client = new StubClient(successSequence: new[] { true, true });
        var observer = new RecordingObserver();
        var random = new FixedRandomProvider(200);
        var options = new PhilosopherSimulationOptions(
            TimeToDie: TimeSpan.FromMilliseconds(1_000),
            TimeToEat: TimeSpan.FromMilliseconds(100),
            TimeToSleep: TimeSpan.FromMilliseconds(100),
            MealsTarget: 2,
            ThinkingDelayMinMilliseconds: 50,
            ThinkingDelayMaxMilliseconds: 50);

        var metrics = new OtelWorkerMetrics();
        var retryPolicy = new BackoffRetryPolicy(50, 500, random);
        var simulator = new PhilosopherSimulator(client, observer, timeProvider, random, metrics, retryPolicy, options);

        var result = await simulator.RunAsync(CancellationToken.None);

        Assert.Equal(PhilosopherResult.Completed, result);
        Assert.Contains("Finished", observer.Events.Last());
        Assert.Equal(2, observer.MealsCompleted.Count);
        Assert.All(observer.AcquireLatencies, latency => Assert.Equal(TimeSpan.FromMilliseconds(0), latency));
    }

    [Fact]
    public async Task RunAsync_Starves_WhenAcquireNeverSucceeds()
    {
        var timeProvider = new ManualTimeProvider();
        var client = new StubClient(successSequence: new[] { false, false, false });
        var observer = new RecordingObserver();
        var random = new FixedRandomProvider(300);
        var options = new PhilosopherSimulationOptions(
            TimeToDie: TimeSpan.FromMilliseconds(300),
            TimeToEat: TimeSpan.FromMilliseconds(100),
            TimeToSleep: TimeSpan.FromMilliseconds(100),
            MealsTarget: null,
            ThinkingDelayMinMilliseconds: 150,
            ThinkingDelayMaxMilliseconds: 150);

        var metrics = new OtelWorkerMetrics();
        var retryPolicy = new BackoffRetryPolicy(50, 500, random);
        var simulator = new PhilosopherSimulator(client, observer, timeProvider, random, metrics, retryPolicy, options);

        var result = await simulator.RunAsync(CancellationToken.None);

        Assert.Equal(PhilosopherResult.Starved, result);
        Assert.Contains(observer.Events, e => e.Contains("Starved"));
        Assert.True(observer.AcquireLatencies.Count > 0);
    }

    private sealed class StubClient : IPhilosopherClient
    {
        private readonly Queue<bool> _results;

        public StubClient(IEnumerable<bool> successSequence)
        {
            _results = new Queue<bool>(successSequence);
        }

        public Task<bool> TryAcquireAsync(int forks, TimeSpan timeout, CancellationToken cancellationToken)
        {
            if (_results.Count == 0)
            {
                return Task.FromResult(false);
            }

            return Task.FromResult(_results.Dequeue());
        }

        public Task ReleaseAsync(int forks, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FixedRandomProvider : IRandomProvider
    {
        private readonly int _value;

        public FixedRandomProvider(int value)
        {
            _value = value;
        }

        public int Next(int minValue, int maxValue)
        {
            return Math.Clamp(_value, minValue, maxValue);
        }
    }

    private sealed class RecordingObserver : IPhilosopherObserver
    {
        public List<string> Events { get; } = new();
        public List<int> MealsCompleted { get; } = new();
        public List<TimeSpan> AcquireLatencies { get; } = new();

        public void OnThinking(TimeSpan elapsed) => Events.Add($"Thinking at {elapsed.TotalMilliseconds}");
        public void OnHungry(TimeSpan elapsed) => Events.Add($"Hungry at {elapsed.TotalMilliseconds}");
        public void OnAcquireResult(bool success, TimeSpan latency, TimeSpan elapsed)
        {
            Events.Add(success ? $"AcquireSuccess at {elapsed.TotalMilliseconds}" : $"AcquireFail at {elapsed.TotalMilliseconds}");
            AcquireLatencies.Add(latency);
        }
        public void OnEating(TimeSpan elapsed) => Events.Add($"Eating at {elapsed.TotalMilliseconds}");
        public void OnMealCompleted(int mealsCompleted, TimeSpan elapsed)
        {
            Events.Add($"Meal {mealsCompleted} at {elapsed.TotalMilliseconds}");
            MealsCompleted.Add(mealsCompleted);
        }
        public void OnSleeping(TimeSpan elapsed) => Events.Add($"Sleeping at {elapsed.TotalMilliseconds}");
        public void OnFinished(TimeSpan elapsed) => Events.Add($"Finished at {elapsed.TotalMilliseconds}");
        public void OnStarved(TimeSpan elapsed) => Events.Add($"Starved at {elapsed.TotalMilliseconds}");
    }
}
