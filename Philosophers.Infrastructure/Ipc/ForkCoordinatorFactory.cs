using Philosophers.Core;

namespace Philosophers.Infrastructure.Ipc;

public sealed class ForkCoordinatorFactory : IForkCoordinatorFactory
{
    public IForkCoordinator Create(int philosopherCount, TimeSpan timeToDie)
    {
        return new ForkCoordinator(philosopherCount, timeToDie);
    }
}
