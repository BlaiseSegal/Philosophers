using System.Threading;
using System.Threading.Tasks;

namespace PhilosophersDinnerApp;

internal interface IWorkerProcessManager
{
    Task<int> RunAsync(LauncherOptions options, string workerAssemblyPath, CancellationToken cancellationToken);
}
