using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Philosophers.Core;

namespace Philosophers.Infrastructure.Ipc;

public interface IPhilosopherCommandHandler
{
    Task HandleAcquireAsync(AcquireRequest request, IForkCoordinator coordinator, StreamWriter writer, string connectionId, CancellationToken cancellationToken);
    Task HandleReleaseAsync(ReleaseRequest request, IForkCoordinator coordinator, StreamWriter writer, string connectionId, CancellationToken cancellationToken);
    Task HandlePingAsync(StreamWriter writer, CancellationToken cancellationToken);
}
