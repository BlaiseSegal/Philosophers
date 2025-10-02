using System;

namespace Philosophers.Core;

public sealed record PhilosopherSimulationOptions(
    TimeSpan TimeToDie,
    TimeSpan TimeToEat,
    TimeSpan TimeToSleep,
    int ForksToAcquire = 2,
    int? MealsTarget = null,
    int ThinkingDelayMinMilliseconds = 100,
    int ThinkingDelayMaxMilliseconds = 500)
{
    public void Validate()
    {
        if (TimeToDie <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(TimeToDie));
        if (TimeToEat <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(TimeToEat));
        if (TimeToSleep <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(TimeToSleep));
        if (ForksToAcquire <= 0)
            throw new ArgumentOutOfRangeException(nameof(ForksToAcquire));
        if (ThinkingDelayMinMilliseconds < 0 || ThinkingDelayMaxMilliseconds < ThinkingDelayMinMilliseconds)
            throw new ArgumentOutOfRangeException(nameof(ThinkingDelayMinMilliseconds));
    }
}
