using System;
using System.Threading;
using System.Threading.Tasks;
using Philosophers.Infrastructure.Ipc;
using Xunit;

namespace Philosophers.Tests;

public sealed class ForkCoordinatorTests
{
    [Fact]
    public async Task TryAcquireAsync_ReturnsTrue_WhenForksAvailable()
    {
        var coordinator = new ForkCoordinator(5, TimeSpan.FromMilliseconds(1000));

        var acquired = await coordinator.TryAcquireAsync(requiredForks: 2, TimeSpan.FromMilliseconds(500), CancellationToken.None);

        Assert.True(acquired);
        Assert.Equal(3, coordinator.AvailableForks);
    }

    [Fact]
    public async Task TryAcquireAsync_ReturnsFalse_WhenTimeoutExpired()
    {
        var coordinator = new ForkCoordinator(1, TimeSpan.FromMilliseconds(50));

        var acquired = await coordinator.TryAcquireAsync(1, TimeSpan.FromMilliseconds(10), CancellationToken.None);

        Assert.True(acquired);

        var secondAttempt = await coordinator.TryAcquireAsync(1, TimeSpan.FromMilliseconds(20), CancellationToken.None);

        Assert.False(secondAttempt);

        coordinator.Release(1);
    }

    [Fact]
    public async Task Release_RestoresAvailability()
    {
        var coordinator = new ForkCoordinator(3, TimeSpan.FromMilliseconds(1000));

        Assert.True(await coordinator.TryAcquireAsync(2, TimeSpan.FromMilliseconds(500), CancellationToken.None));
        coordinator.Release(2);

        Assert.Equal(3, coordinator.AvailableForks);
    }

    [Fact]
    public async Task TryAcquireAsync_WaitsUntilForksReleased()
    {
        var coordinator = new ForkCoordinator(2, TimeSpan.FromMilliseconds(5000));

        Assert.True(await coordinator.TryAcquireAsync(2, TimeSpan.FromSeconds(1), CancellationToken.None));

        var acquireTask = coordinator.TryAcquireAsync(2, TimeSpan.FromMilliseconds(250), CancellationToken.None);
        await Task.Delay(50);

        Assert.False(acquireTask.IsCompleted);

        coordinator.Release(2);

        var result = await acquireTask;
        Assert.True(result);
    }
}
