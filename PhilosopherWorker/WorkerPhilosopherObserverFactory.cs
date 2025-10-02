using Microsoft.Extensions.Logging;
using Philosophers.Core;

namespace PhilosophersWorkerApp;

internal sealed class WorkerPhilosopherObserverFactory : IPhilosopherObserverFactory
{
    public IPhilosopherObserver Create(int philosopherId, ILogger logger)
    {
        return new WorkerPhilosopherObserver(logger, philosopherId);
    }
}
