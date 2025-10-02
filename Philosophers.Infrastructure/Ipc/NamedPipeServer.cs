using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Philosophers.Core;
using Philosophers.Infrastructure.Telemetry;

namespace Philosophers.Infrastructure.Ipc;

public sealed class NamedPipeServer
{
    private readonly ILogger<NamedPipeServer> _logger;
    private readonly IPhilosopherCommandHandler _handler;
    private readonly ILauncherMetrics _metrics;

    public NamedPipeServer(ILogger<NamedPipeServer> logger, IPhilosopherCommandHandler handler, ILauncherMetrics metrics)
    {
        _logger = logger;
        _handler = handler;
        _metrics = metrics;
    }

    public async Task RunAsync(string pipeName, IForkCoordinator coordinator, CancellationToken cancellationToken)
    {
        _metrics.PublishForkState(() => coordinator.AvailableForks, () => coordinator.WaitingClients);

        var clientTasks = new ConcurrentDictionary<Task, byte>();

        while (!cancellationToken.IsCancellationRequested)
        {
            var server = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 50, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
            try
            {
                await server.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);

                var connectionId = Guid.NewGuid().ToString("N");
                var metricsScope = _metrics.TrackClientConnection();
                var task = HandleClientAsync(server, coordinator, connectionId, metricsScope, cancellationToken);
                clientTasks.TryAdd(task, 0);

                _ = task.ContinueWith(t =>
                {
                    clientTasks.TryRemove(t, out _);
                    if (t.IsFaulted && t.Exception is not null)
                    {
                        _logger.LogError(t.Exception.GetBaseException(), "Unhandled client task error");
                    }
                }, TaskScheduler.Default);
            }
            catch (OperationCanceledException)
            {
                server.Dispose();
                break;
            }
            catch (Exception ex)
            {
                _metrics.RecordError("accept_exception");
                _logger.LogError(ex, "Named pipe accept error");
                server.Dispose();
            }
        }

        try
        {
            await Task.WhenAll(clientTasks.Keys.ToArray()).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while awaiting outstanding client tasks");
        }
    }

    private async Task HandleClientAsync(
        NamedPipeServerStream pipe,
        IForkCoordinator coordinator,
        string connectionId,
        IDisposable metricsScope,
        CancellationToken cancellationToken)
    {
        using var _ = pipe;
        using var reader = new StreamReader(pipe, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);
        using var writer = new StreamWriter(pipe, Encoding.UTF8, bufferSize: 1024, leaveOpen: true) { AutoFlush = true };
        using (metricsScope)
        {
            using var scope = _logger.BeginScope("connectionId:{ConnectionId}", connectionId);

            try
            {
                while (!cancellationToken.IsCancellationRequested && pipe.IsConnected)
                {
                    var line = await reader.ReadLineAsync().ConfigureAwait(false);
                    if (line is null)
                    {
                        break;
                    }

                    if (!IpcMessageParser.TryParse(line, out var message))
                    {
                        _metrics.RecordError("parse_error");
                        _logger.LogWarning("Unable to parse IPC command: {Line}", line);
                        await writer.WriteLineAsync("ERR invalid").ConfigureAwait(false);
                        continue;
                    }

                    switch (message)
                    {
                        case AcquireRequest acquire:
                            await _handler.HandleAcquireAsync(acquire, coordinator, writer, connectionId, cancellationToken).ConfigureAwait(false);
                            break;
                        case ReleaseRequest release:
                            await _handler.HandleReleaseAsync(release, coordinator, writer, connectionId, cancellationToken).ConfigureAwait(false);
                            break;
                        case PingRequest:
                            await _handler.HandlePingAsync(writer, cancellationToken).ConfigureAwait(false);
                            break;
                        default:
                            _metrics.RecordError("unknown_command");
                            _logger.LogWarning("Received unknown command: {Line}", line);
                            await writer.WriteLineAsync("ERR unknown").ConfigureAwait(false);
                            break;
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (Exception ex)
            {
                _metrics.RecordError("client_exception");
                _logger.LogError(ex, "Named pipe client error");
            }
        }
    }
}
