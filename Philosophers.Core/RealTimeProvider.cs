using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Philosophers.Core;

public sealed class RealTimeProvider : ITimeProvider
{
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();

    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public long ElapsedMilliseconds => _stopwatch.ElapsedMilliseconds;

    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        return Task.Delay(delay, cancellationToken);
    }
}
