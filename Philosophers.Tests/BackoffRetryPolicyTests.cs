using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Philosophers.Core;
using Xunit;

namespace Philosophers.Tests;

public sealed class BackoffRetryPolicyTests
{
    [Fact]
    public async Task DelayAfterFailureAsync_ProducesBoundedJitter()
    {
        var random = new DeterministicRandom();
        var policy = new BackoffRetryPolicy(baseDelayMs: 50, maxDelayMs: 400, random);

        for (int attempt = 1; attempt <= 5; attempt++)
        {
            var sw = Stopwatch.StartNew();
            await policy.DelayAfterFailureAsync(attempt, CancellationToken.None);
            sw.Stop();
            Assert.InRange(sw.ElapsedMilliseconds, 50, 400);
        }
    }

    private sealed class DeterministicRandom : IRandomProvider
    {
        private readonly int[] _values = { 60, 80, 120, 200, 350 };
        private int _index;

        public int Next(int minValue, int maxValue)
        {
            var value = _values[_index++ % _values.Length];
            return Math.Clamp(value, minValue, maxValue);
        }
    }
}
