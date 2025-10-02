using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Philosophers.Core;
using Philosophers.Infrastructure.Ipc;
using Philosophers.Shared;

namespace PhilosophersDinnerApp;

internal sealed class LauncherRuntime
{
    private readonly IForkCoordinatorFactory _coordinatorFactory;
    private readonly NamedPipeServer _pipeServer;
    private readonly IMetricsHost _metricsHost;
    private readonly IWorkerProcessManager _processManager;
    private readonly IWorkerPathResolver _pathResolver;
    private readonly ILogger<LauncherRuntime> _logger;

    public LauncherRuntime(
        IForkCoordinatorFactory coordinatorFactory,
        NamedPipeServer pipeServer,
        IMetricsHost metricsHost,
        IWorkerProcessManager processManager,
        IWorkerPathResolver pathResolver,
        ILogger<LauncherRuntime> logger)
    {
        _coordinatorFactory = coordinatorFactory;
        _pipeServer = pipeServer;
        _metricsHost = metricsHost;
        _processManager = processManager;
        _pathResolver = pathResolver;
        _logger = logger;
    }

    public async Task<int> RunAsync(LauncherOptions options, CancellationToken cancellationToken)
    {
        var coordinator = _coordinatorFactory.Create(options.PhilosopherCount, options.TimeToDie);

        using var metricsCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var metricsTask = _metricsHost.RunAsync(options.MetricsPort, metricsCts.Token);

        using var serverCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var serverTask = _pipeServer.RunAsync(options.PipeName, coordinator, serverCts.Token);

        var (workerPath, triedPaths) = _pathResolver.Resolve();
        if (workerPath is null)
        {
            foreach (var path in triedPaths)
            {
                _logger.LogCritical("Unable to locate PhilosopherWorker.dll in {Path}", path);
            }

            await ShutdownAsync(serverCts, metricsCts, serverTask, metricsTask).ConfigureAwait(false);
            return ExitCodes.MissingDependency;
        }

        var result = await _processManager.RunAsync(options, workerPath, cancellationToken).ConfigureAwait(false);
        await ShutdownAsync(serverCts, metricsCts, serverTask, metricsTask).ConfigureAwait(false);
        return result;
    }

    private static async Task ShutdownAsync(
        CancellationTokenSource serverCts,
        CancellationTokenSource metricsCts,
        Task serverTask,
        Task metricsTask)
    {
        serverCts.Cancel();
        metricsCts.Cancel();

        try { await serverTask.ConfigureAwait(false); } catch { }
        try { await metricsTask.ConfigureAwait(false); } catch { }
    }
}
