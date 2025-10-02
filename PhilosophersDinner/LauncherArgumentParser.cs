using System;

namespace PhilosophersDinnerApp;

internal static class LauncherArgumentParser
{
    private const int DefaultMealsPerPhilosopher = 100;

    internal static bool TryParse(
        string[] args,
        out LauncherSettings settings,
        out string errorMessage)
    {
        settings = default;

        if (args.Length < 4 || args.Length > 5)
        {
            errorMessage = LauncherSettings.Usage;
            return false;
        }

        if (!TryParsePositive(args[0], "number_of_philosophers", out var philosopherCount, out errorMessage))
        {
            return false;
        }

        if (!TryParsePositive(args[1], "time_to_die_ms", out var timeToDieMs, out errorMessage))
        {
            return false;
        }

        if (!TryParsePositive(args[2], "time_to_eat_ms", out var timeToEatMs, out errorMessage))
        {
            return false;
        }

        if (!TryParsePositive(args[3], "time_to_sleep_ms", out var timeToSleepMs, out errorMessage))
        {
            return false;
        }

        var meals = DefaultMealsPerPhilosopher;
        if (args.Length == 5)
        {
            if (!TryParsePositive(args[4], "meals_per_philosopher", out meals, out errorMessage))
            {
                return false;
            }
        }

        settings = new LauncherSettings(
            philosopherCount,
            timeToDieMs,
            timeToEatMs,
            timeToSleepMs,
            meals);

        errorMessage = string.Empty;
        return true;
    }

    private static bool TryParsePositive(string value, string argName, out int result, out string errorMessage)
    {
        if (!int.TryParse(value, out result) || result <= 0)
        {
            errorMessage = $"Error: {argName} must be a positive integer.";
            result = 0;
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }
}

internal readonly record struct LauncherSettings(
    int PhilosopherCount,
    int TimeToDieMs,
    int TimeToEatMs,
    int TimeToSleepMs,
    int MealsPerPhilosopher)
{
    public static string Usage =>
        "Usage: PhilosophersDinner <number_of_philosophers> <time_to_die_ms> <time_to_eat_ms> <time_to_sleep_ms> [meals_per_philosopher]";
}
