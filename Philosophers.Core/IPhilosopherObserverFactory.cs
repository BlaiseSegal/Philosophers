using Microsoft.Extensions.Logging;

namespace Philosophers.Core;

public interface IPhilosopherObserverFactory
{
    IPhilosopherObserver Create(int philosopherId, ILogger logger);
}
