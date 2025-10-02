using System;
using System.Threading;
using System.Threading.Tasks;

namespace Philosophers.Core;

public interface ITimeProvider
{
    DateTimeOffset UtcNow { get; }
    long ElapsedMilliseconds { get; }
    Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken);
}
