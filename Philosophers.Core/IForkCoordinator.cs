using System.Threading;
using System.Threading.Tasks;

namespace Philosophers.Core;

public interface IForkCoordinator
{
    int AvailableForks { get; }
    int WaitingClients { get; }
    TimeSpan DefaultTimeout { get; }

    Task<bool> TryAcquireAsync(int requiredForks, TimeSpan timeout, CancellationToken cancellationToken);
    void Release(int releasedForks);
}
