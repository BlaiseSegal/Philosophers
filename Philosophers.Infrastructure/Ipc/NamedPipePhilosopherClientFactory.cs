using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Philosophers.Core;

namespace Philosophers.Infrastructure.Ipc;

public sealed class NamedPipePhilosopherClientFactory : IPhilosopherClientFactory
{
    public async Task<IPhilosopherClient> CreateAsync(string pipeName, ITimeProvider timeProvider, ILogger logger, CancellationToken cancellationToken)
    {
        var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));
        await pipe.ConnectAsync(timeoutCts.Token).ConfigureAwait(false);

        var reader = new StreamReader(pipe, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);
        var writer = new StreamWriter(pipe, Encoding.UTF8, bufferSize: 1024, leaveOpen: true) { AutoFlush = true };

        return new NamedPipePhilosopherClient(reader, writer, pipe, timeProvider, logger);
    }

    private sealed class NamedPipePhilosopherClient : IPhilosopherClient, IAsyncDisposable, IDisposable
    {
        private readonly StreamReader _reader;
        private readonly StreamWriter _writer;
        private readonly NamedPipeClientStream _pipe;
        private readonly ITimeProvider _timeProvider;
        private readonly ILogger _logger;
        private bool _disposed;

        public NamedPipePhilosopherClient(StreamReader reader, StreamWriter writer, NamedPipeClientStream pipe, ITimeProvider timeProvider, ILogger logger)
        {
            _reader = reader;
            _writer = writer;
            _pipe = pipe;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<bool> TryAcquireAsync(int forks, TimeSpan timeout, CancellationToken cancellationToken)
        {
            var deadline = (_timeProvider.UtcNow + timeout).ToUnixTimeMilliseconds();
            using var scope = _logger.BeginScope("operation:acquire forks:{Forks} deadline:{Deadline}", forks, deadline);

            await _writer.WriteLineAsync($"ACQUIRE {forks} DEADLINE {deadline}").ConfigureAwait(false);

            var (completed, line) = await TryReadLineAsync(timeout, cancellationToken).ConfigureAwait(false);
            if (!completed)
            {
                _logger.LogWarning("Acquire command timed out waiting for launcher response");
                return false;
            }

            if (string.Equals(line, "OK", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.Equals(line, "TIMEOUT", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            _logger.LogWarning("Unexpected ACQUIRE reply: {Reply}", line);
            return false;
        }

        public async Task ReleaseAsync(int forks, CancellationToken cancellationToken)
        {
            using var scope = _logger.BeginScope("operation:release forks:{Forks}", forks);

            await _writer.WriteLineAsync($"RELEASE {forks}").ConfigureAwait(false);
            var (completed, line) = await TryReadLineAsync(TimeSpan.FromMilliseconds(500), cancellationToken).ConfigureAwait(false);

            if (!completed)
            {
                _logger.LogWarning("Timed out waiting for RELEASE acknowledgement");
                return;
            }

            if (!string.Equals(line, "OK", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Unexpected RELEASE reply: {Reply}", line);
            }
        }

        private async Task<(bool Completed, string? Line)> TryReadLineAsync(TimeSpan timeout, CancellationToken cancellationToken)
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(timeout);

            try
            {
                var line = await _reader.ReadLineAsync(timeoutCts.Token).ConfigureAwait(false);
                return (true, line);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return (false, null);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _reader.Dispose();
            _writer.Dispose();
            _pipe.Dispose();
            _disposed = true;
        }
    }
}
