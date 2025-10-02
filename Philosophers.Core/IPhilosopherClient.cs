using System;
using System.Threading;
using System.Threading.Tasks;

namespace Philosophers.Core;

public interface IPhilosopherClient
{
    Task<bool> TryAcquireAsync(int forks, TimeSpan timeout, CancellationToken cancellationToken);
    Task ReleaseAsync(int forks, CancellationToken cancellationToken);
}
