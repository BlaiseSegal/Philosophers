using System;

namespace Philosophers.Core;

public interface IPhilosopherObserver
{
    void OnThinking(TimeSpan elapsed);
    void OnHungry(TimeSpan elapsed);
    void OnAcquireResult(bool success, TimeSpan latency, TimeSpan elapsed);
    void OnEating(TimeSpan elapsed);
    void OnMealCompleted(int mealsCompleted, TimeSpan elapsed);
    void OnSleeping(TimeSpan elapsed);
    void OnFinished(TimeSpan elapsed);
    void OnStarved(TimeSpan elapsed);
}
