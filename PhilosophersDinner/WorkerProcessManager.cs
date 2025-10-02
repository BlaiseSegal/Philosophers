using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Philosophers.Shared;

namespace PhilosophersDinnerApp;

internal sealed class WorkerProcessManager : IWorkerProcessManager
{
    private readonly ILogger<WorkerProcessManager> _logger;
    private readonly ILoggerFactory _loggerFactory;

    public WorkerProcessManager(ILogger<WorkerProcessManager> logger, ILoggerFactory loggerFactory)
    {
        _logger = logger;
        _loggerFactory = loggerFactory;
    }

    public async Task<int> RunAsync(LauncherOptions options, string workerAssemblyPath, CancellationToken cancellationToken)
    {
        var processes = new List<Process>();
        try
        {
            for (int i = 0; i < options.PhilosopherCount; i++)
            {
                var philosopherId = i + 1;
                var processArgs = BuildWorkerArguments(options, philosopherId);

                var psi = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = $"\"{workerAssemblyPath}\" {processArgs}",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                ConfigureWorkerEnvironment(psi, options, philosopherId);

                var process = Process.Start(psi);
                if (process is null)
                {
                    _logger.LogError("Failed to start worker process {PhilosopherId}", philosopherId);
                    continue;
                }

                AttachLogging(process, philosopherId);
                processes.Add(process);
            }

            _logger.LogInformation("Waiting for {Count} philosopher processes", processes.Count);
            await Task.WhenAll(processes.Select(p => p.WaitForExitAsync(cancellationToken))).ConfigureAwait(false);
            return ExitCodes.Success;
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Cancellation requested, terminating worker processes");
            return ExitCodes.Success;
        }
        finally
        {
            foreach (var process in processes)
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                    }
                    process.CancelErrorRead();
                    process.CancelOutputRead();
                    process.Dispose();
                }
                catch { }
            }
        }
    }

    private static string BuildWorkerArguments(LauncherOptions options, int philosopherId)
    {
        return string.Join(' ', new[]
        {
            philosopherId.ToString(),
            options.TimeToDie.TotalMilliseconds.ToString("F0"),
            options.TimeToEat.TotalMilliseconds.ToString("F0"),
            options.TimeToSleep.TotalMilliseconds.ToString("F0"),
            options.MealsPerPhilosopher.ToString()
        });
    }

    private static void ConfigureWorkerEnvironment(ProcessStartInfo psi, LauncherOptions options, int philosopherId)
    {
        psi.Environment["PHILO_PIPE_NAME"] = options.PipeName;
        psi.Environment["PHILO_WORKER_METRICS"] = "1";
        psi.Environment["PHILO_WORKER_METRICS_PORT"] = (9100 + philosopherId).ToString();
    }

    private void AttachLogging(Process process, int philosopherId)
    {
        var logger = _loggerFactory.CreateLogger($"WorkerProcess{philosopherId}");
        process.OutputDataReceived += (_, e) => { if (e.Data != null) logger.LogInformation(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) logger.LogWarning(e.Data); };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }
}
