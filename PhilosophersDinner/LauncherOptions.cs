namespace PhilosophersDinnerApp;

internal readonly record struct LauncherOptions(
    int PhilosopherCount,
    TimeSpan TimeToDie,
    TimeSpan TimeToEat,
    TimeSpan TimeToSleep,
    int MealsPerPhilosopher,
    string PipeName,
    int MetricsPort);
