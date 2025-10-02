using System;
using System.Threading;
using System.Threading.Tasks;

namespace Philosophers.Core;

public interface IAcquisitionRetryPolicy
{
    Task DelayAfterFailureAsync(int attempt, CancellationToken cancellationToken);
}
