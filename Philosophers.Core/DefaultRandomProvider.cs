using System;

namespace Philosophers.Core;

public sealed class DefaultRandomProvider : IRandomProvider
{
    private readonly Random _random;

    public DefaultRandomProvider(int seed)
    {
        _random = new Random(seed);
    }

    public int Next(int minValue, int maxValue)
    {
        return _random.Next(minValue, maxValue);
    }
}
