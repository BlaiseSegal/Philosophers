namespace Philosophers.Core;

public sealed class BackoffRetryPolicy : IAcquisitionRetryPolicy
{
    private readonly int _baseDelayMs;
    private readonly int _maxDelayMs;
    private readonly IRandomProvider _random;

    public BackoffRetryPolicy(int baseDelayMs, int maxDelayMs, IRandomProvider random)
    {
        _baseDelayMs = Math.Max(10, baseDelayMs);
        _maxDelayMs = Math.Max(_baseDelayMs, maxDelayMs);
        _random = random;
    }

    public Task DelayAfterFailureAsync(int attempt, CancellationToken cancellationToken)
    {
        var exponential = Math.Min(_maxDelayMs, _baseDelayMs * (1 << Math.Min(attempt, 10)));
        var jitter = _random.Next(_baseDelayMs, exponential + 1);
        return Task.Delay(TimeSpan.FromMilliseconds(jitter), cancellationToken);
    }
}
