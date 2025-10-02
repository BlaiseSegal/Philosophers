using System;
using PhilosophersDinnerApp;
using Xunit;

namespace Philosophers.Tests;

public sealed class LauncherArgumentParserTests
{
    [Fact]
    public void TryParse_ReturnsSettings_WhenArgumentsValid()
    {
        var args = new[] { "5", "2000", "150", "150" };

        var result = LauncherArgumentParser.TryParse(args, out var settings, out var error);

        Assert.True(result);
        Assert.Equal(string.Empty, error);
        Assert.Equal(5, settings.PhilosopherCount);
        Assert.Equal(2000, settings.TimeToDieMs);
        Assert.Equal(150, settings.TimeToEatMs);
        Assert.Equal(150, settings.TimeToSleepMs);
        Assert.Equal(100, settings.MealsPerPhilosopher);
    }

    [Fact]
    public void TryParse_UsesOverrideMeals_WhenProvided()
    {
        var args = new[] { "3", "1500", "120", "80", "20" };

        var result = LauncherArgumentParser.TryParse(args, out var settings, out var error);

        Assert.True(result);
        Assert.Equal(string.Empty, error);
        Assert.Equal(20, settings.MealsPerPhilosopher);
    }

    [Theory]
    [InlineData(new[] { "-1", "2000", "100", "100" }, "Error: number_of_philosophers must be a positive integer.")]
    [InlineData(new[] { "5", "0", "100", "100" }, "Error: time_to_die_ms must be a positive integer.")]
    [InlineData(new[] { "5", "2000", "abc", "100" }, "Error: time_to_eat_ms must be a positive integer.")]
    [InlineData(new[] { "5", "2000", "100", "100", "0" }, "Error: meals_per_philosopher must be a positive integer.")]
    public void TryParse_ReturnsFalse_WhenArgumentsInvalid(string[] args, string expectedError)
    {
        var result = LauncherArgumentParser.TryParse(args, out _, out var error);

        Assert.False(result);
        Assert.Equal(expectedError, error);
    }

    [Fact]
    public void TryParse_ReturnsUsage_WhenArgumentCountInvalid()
    {
        var args = Array.Empty<string>();

        var result = LauncherArgumentParser.TryParse(args, out _, out var error);

        Assert.False(result);
        Assert.Equal(LauncherSettings.Usage, error);
    }
}
