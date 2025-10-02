using System;
using Philosophers.Infrastructure.Ipc;
using Xunit;

namespace Philosophers.Tests;

public sealed class IpcMessageParserTests
{
    [Theory]
    [InlineData("ACQUIRE 2 DEADLINE 32503680000000", 2)]
    [InlineData("acquire 1", 1)]
    public void TryParseAcquire_ReturnsMessage(string line, int expectedForks)
    {
        Assert.True(IpcMessageParser.TryParse(line, out var message));
        var acquire = Assert.IsType<AcquireRequest>(message);
        Assert.Equal(expectedForks, acquire.Forks);
    }

    [Fact]
    public void TryParseRelease_ReturnsMessage()
    {
        Assert.True(IpcMessageParser.TryParse("RELEASE 3", out var message));
        var release = Assert.IsType<ReleaseRequest>(message);
        Assert.Equal(3, release.Forks);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ACQUIRE")]
    [InlineData("RELEASE")]
    [InlineData("UNKNOWN 1")]
    public void TryParse_InvalidLines_ReturnFalse(string line)
    {
        Assert.False(IpcMessageParser.TryParse(line, out _));
    }
}
