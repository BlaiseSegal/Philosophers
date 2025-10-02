using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Philosophers.Core;
using Philosophers.Infrastructure.Telemetry;

namespace Philosophers.Infrastructure.Ipc;

public sealed class PhilosopherCommandHandler : IPhilosopherCommandHandler
{
    private static readonly TimeSpan TimeoutEpsilon = TimeSpan.FromMilliseconds(1);

    private readonly ILauncherMetrics _metrics;
    private readonly ILogger<PhilosopherCommandHandler> _logger;

    public PhilosopherCommandHandler(ILauncherMetrics metrics, ILogger<PhilosopherCommandHandler> logger)
    {
        _metrics = metrics;
        _logger = logger;
    }

    public async Task HandleAcquireAsync(AcquireRequest request, IForkCoordinator coordinator, StreamWriter writer, string connectionId, CancellationToken cancellationToken)
    {
        using var scope = _logger.BeginScope("connection:{ConnectionId}", connectionId);

        if (request.Forks <= 0)
        {
            _metrics.RecordError("invalid_acquire");
            await writer.WriteLineAsync("ERR invalid").ConfigureAwait(false);
            return;
        }

        var timeout = request.Timeout <= TimeoutEpsilon ? TimeoutEpsilon : request.Timeout;
        var acquired = await coordinator.TryAcquireAsync(request.Forks, timeout, cancellationToken).ConfigureAwait(false);

        _metrics.RecordAcquireResult(acquired);
        await writer.WriteLineAsync(acquired ? "OK" : "TIMEOUT").ConfigureAwait(false);

        if (!acquired)
        {
            _logger.LogDebug("Acquire timeout for {ConnectionId} after {Timeout} (forks {Forks})", connectionId, timeout, request.Forks);
        }
    }

    public async Task HandleReleaseAsync(ReleaseRequest request, IForkCoordinator coordinator, StreamWriter writer, string connectionId, CancellationToken cancellationToken)
    {
        using var scope = _logger.BeginScope("connection:{ConnectionId}", connectionId);

        if (request.Forks <= 0)
        {
            _metrics.RecordError("invalid_release");
            await writer.WriteLineAsync("ERR invalid").ConfigureAwait(false);
            return;
        }

        coordinator.Release(request.Forks);
        _metrics.RecordRelease(request.Forks);
        await writer.WriteLineAsync("OK").ConfigureAwait(false);
    }

    public Task HandlePingAsync(StreamWriter writer, CancellationToken cancellationToken)
    {
        return writer.WriteLineAsync("PONG");
    }
}
