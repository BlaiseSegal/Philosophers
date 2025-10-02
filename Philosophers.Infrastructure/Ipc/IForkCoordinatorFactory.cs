using Philosophers.Core;

namespace Philosophers.Infrastructure.Ipc;

public interface IForkCoordinatorFactory
{
    IForkCoordinator Create(int philosopherCount, TimeSpan timeToDie);
}
