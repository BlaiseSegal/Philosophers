using System.Threading;
using System.Threading.Tasks;

namespace PhilosophersDinnerApp;

internal interface IMetricsHost
{
    Task RunAsync(int port, CancellationToken cancellationToken);
}
