namespace PhilosophersWorkerApp;

internal readonly record struct WorkerOptions(
    int PhilosopherId,
    TimeSpan TimeToDie,
    TimeSpan TimeToEat,
    TimeSpan TimeToSleep,
    int? MealsTarget,
    string PipeName);
