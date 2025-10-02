using System;
using System.Threading;
using System.Threading.Tasks;

namespace Philosophers.Core;

public sealed class PhilosopherSimulator
{
    private readonly IPhilosopherClient _client;
    private readonly IPhilosopherObserver _observer;
    private readonly ITimeProvider _timeProvider;
    private readonly IRandomProvider _random;
    private readonly IWorkerMetrics _metrics;
    private readonly IAcquisitionRetryPolicy _retryPolicy;
    private readonly PhilosopherSimulationOptions _options;

    public PhilosopherSimulator(
        IPhilosopherClient client,
        IPhilosopherObserver observer,
        ITimeProvider timeProvider,
        IRandomProvider random,
        IWorkerMetrics metrics,
        IAcquisitionRetryPolicy retryPolicy,
        PhilosopherSimulationOptions options)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _observer = observer ?? throw new ArgumentNullException(nameof(observer));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
        _retryPolicy = retryPolicy ?? throw new ArgumentNullException(nameof(retryPolicy));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _options.Validate();
    }

    public async Task<PhilosopherResult> RunAsync(CancellationToken cancellationToken)
    {
        var lastMealMs = _timeProvider.ElapsedMilliseconds;
        int meals = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            if (IsStarved(lastMealMs))
            {
                _metrics.RecordStarvation();
                _observer.OnStarved(CurrentElapsed());
                return PhilosopherResult.Starved;
            }

            _metrics.RecordThinking();
            _observer.OnThinking(CurrentElapsed());
            var thinkDelay = TimeSpan.FromMilliseconds(_random.Next(_options.ThinkingDelayMinMilliseconds, _options.ThinkingDelayMaxMilliseconds + 1));
            await _timeProvider.DelayAsync(thinkDelay, cancellationToken).ConfigureAwait(false);

            if (IsStarved(lastMealMs))
            {
                _metrics.RecordStarvation();
                _observer.OnStarved(CurrentElapsed());
                return PhilosopherResult.Starved;
            }

            _observer.OnHungry(CurrentElapsed());
            _metrics.RecordAcquireAttempt();
            var acquireStart = _timeProvider.ElapsedMilliseconds;
            var acquired = await _client.TryAcquireAsync(_options.ForksToAcquire, _options.TimeToDie, cancellationToken).ConfigureAwait(false);
            var acquireLatency = TimeSpan.FromMilliseconds(_timeProvider.ElapsedMilliseconds - acquireStart);
            if (acquired)
            {
                _metrics.RecordAcquireSuccess(acquireLatency);
            }
            else
            {
                _metrics.RecordAcquireTimeout(acquireLatency);
            }
            _observer.OnAcquireResult(acquired, acquireLatency, CurrentElapsed());

            if (!acquired)
            {
                await _retryPolicy.DelayAfterFailureAsync(attempt: meals + 1, cancellationToken).ConfigureAwait(false);

                if (IsStarved(lastMealMs))
                {
                    _metrics.RecordStarvation();
                    _observer.OnStarved(CurrentElapsed());
                    return PhilosopherResult.Starved;
                }

                continue;
            }

            _observer.OnEating(CurrentElapsed());
            await _timeProvider.DelayAsync(_options.TimeToEat, cancellationToken).ConfigureAwait(false);
            lastMealMs = _timeProvider.ElapsedMilliseconds;

            await _client.ReleaseAsync(_options.ForksToAcquire, cancellationToken).ConfigureAwait(false);
            meals++;
            _metrics.RecordMeal();
            _observer.OnMealCompleted(meals, CurrentElapsed());

            if (_options.MealsTarget.HasValue && meals >= _options.MealsTarget.Value)
            {
                _metrics.RecordCompletion();
                _observer.OnFinished(CurrentElapsed());
                return PhilosopherResult.Completed;
            }

            _metrics.RecordSleeping();
            _observer.OnSleeping(CurrentElapsed());
            await _timeProvider.DelayAsync(_options.TimeToSleep, cancellationToken).ConfigureAwait(false);
        }

        _observer.OnFinished(CurrentElapsed());
        return PhilosopherResult.Cancelled;
    }

    private bool IsStarved(long lastMealMs)
    {
        return (_timeProvider.ElapsedMilliseconds - lastMealMs) >= _options.TimeToDie.TotalMilliseconds;
    }

    private TimeSpan CurrentElapsed() => TimeSpan.FromMilliseconds(_timeProvider.ElapsedMilliseconds);
}
