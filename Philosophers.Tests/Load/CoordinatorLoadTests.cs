using System.Diagnostics;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Philosophers.Infrastructure.Ipc;
using Xunit;

namespace Philosophers.Tests.Load;

public sealed class CoordinatorLoadTests
{
    [Fact(Skip = "Manual perf scenario")]
    public async Task MeasureCoordinatorUnderLoad()
    {
        var coordinator = new ForkCoordinator(philosopherCount: 5, timeToDie: TimeSpan.FromMilliseconds(2000));
        var stopwatch = Stopwatch.StartNew();

        var tasks = Enumerable.Range(0, 5).Select(id => Task.Run(async () =>
        {
            for (int i = 0; i < 500; i++)
            {
                var acquired = await coordinator.TryAcquireAsync(2, TimeSpan.FromMilliseconds(500), CancellationToken.None);
                if (acquired)
                {
                    coordinator.Release(2);
                }
                else
                {
                    await Task.Delay(50);
                }
            }
        }));

        await Task.WhenAll(tasks);

        stopwatch.Stop();
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(30));
    }
}
