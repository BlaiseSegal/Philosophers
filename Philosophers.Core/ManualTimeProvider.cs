using System;
using System.Threading;
using System.Threading.Tasks;

namespace Philosophers.Core;

public sealed class ManualTimeProvider : ITimeProvider
{
    private readonly DateTimeOffset _origin;
    private long _elapsedMilliseconds;

    public ManualTimeProvider(DateTimeOffset? origin = null)
    {
        _origin = origin ?? DateTimeOffset.UnixEpoch;
    }

    public DateTimeOffset UtcNow => _origin.AddMilliseconds(_elapsedMilliseconds);

    public long ElapsedMilliseconds => _elapsedMilliseconds;

    public TimeSpan AdvanceBy(TimeSpan delta)
    {
        if (delta < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(delta), "Delta must be positive");
        }

        Interlocked.Add(ref _elapsedMilliseconds, (long)delta.TotalMilliseconds);
        return TimeSpan.FromMilliseconds(_elapsedMilliseconds);
    }

    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        AdvanceBy(delay);
        return Task.CompletedTask;
    }
}
