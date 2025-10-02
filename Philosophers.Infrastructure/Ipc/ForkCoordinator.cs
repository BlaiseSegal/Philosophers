using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Philosophers.Core;

namespace Philosophers.Infrastructure.Ipc;

public sealed class ForkCoordinator : IForkCoordinator
{
    private readonly SemaphoreSlim _forkSemaphore;
    private readonly int _maxForks;
    private readonly TimeSpan _defaultTimeout;
    private int _waitingClients;

    public ForkCoordinator(int philosopherCount, TimeSpan timeToDie)
    {
        if (philosopherCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(philosopherCount), philosopherCount, "Must be a positive integer.");
        }

        if (timeToDie <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeToDie), timeToDie, "Must be a positive duration.");
        }

        _maxForks = philosopherCount;
        _defaultTimeout = timeToDie;
        _forkSemaphore = new SemaphoreSlim(philosopherCount, philosopherCount);
    }

    public int AvailableForks => _forkSemaphore.CurrentCount;

    public int WaitingClients => Volatile.Read(ref _waitingClients);

    public TimeSpan DefaultTimeout => _defaultTimeout;

    public async Task<bool> TryAcquireAsync(int requiredForks, TimeSpan timeout, CancellationToken cancellationToken)
    {
        if (requiredForks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(requiredForks), requiredForks, "Must be a positive integer.");
        }

        if (timeout <= TimeSpan.Zero)
        {
            return false;
        }

        Interlocked.Increment(ref _waitingClients);
        var waitTasks = new Task<bool>[requiredForks];
        try
        {
            for (int i = 0; i < requiredForks; i++)
            {
                waitTasks[i] = _forkSemaphore.WaitAsync(timeout, cancellationToken);
            }

            bool[] results;
            try
            {
                results = await Task.WhenAll(waitTasks).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                var acquiredCount = waitTasks.Count(t => t.IsCompletedSuccessfully && t.Result);
                if (acquiredCount > 0)
                {
                    _forkSemaphore.Release(acquiredCount);
                }

                return false;
            }

            if (results.All(r => r))
            {
                return true;
            }

            var successes = results.Count(r => r);
            if (successes > 0)
            {
                _forkSemaphore.Release(successes);
            }

            return false;
        }
        finally
        {
            Interlocked.Decrement(ref _waitingClients);
        }
    }

    public void Release(int releasedForks)
    {
        if (releasedForks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(releasedForks), releasedForks, "Must be a positive integer.");
        }

        if (releasedForks > _maxForks)
        {
            releasedForks = _maxForks;
        }

        try
        {
            _forkSemaphore.Release(releasedForks);
        }
        catch (SemaphoreFullException)
        {
            var current = _forkSemaphore.CurrentCount;
            var allowed = Math.Max(0, _maxForks - current);
            if (allowed > 0)
            {
                _forkSemaphore.Release(allowed);
            }
        }
    }
}
