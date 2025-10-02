using Microsoft.Extensions.Logging;

namespace Philosophers.Core;

public interface IPhilosopherClientFactory
{
    Task<IPhilosopherClient> CreateAsync(string pipeName, ITimeProvider timeProvider, ILogger logger, CancellationToken cancellationToken);
}
