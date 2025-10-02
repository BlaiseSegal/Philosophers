using System;
using System.Globalization;

namespace Philosophers.Infrastructure.Ipc;

public static class IpcMessageParser
{
    public static bool TryParse(string? line, out IpcMessage? message)
    {
        message = null;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        var span = line.AsSpan().Trim();
        var command = ReadToken(ref span);
        if (command.IsEmpty)
        {
            return false;
        }

        if (command.Equals("ACQUIRE", StringComparison.OrdinalIgnoreCase))
        {
            return TryParseAcquire(span, out message);
        }

        if (command.Equals("RELEASE", StringComparison.OrdinalIgnoreCase))
        {
            return TryParseRelease(span, out message);
        }

        if (command.Equals("PING", StringComparison.OrdinalIgnoreCase))
        {
            message = new PingRequest();
            return true;
        }

        return false;
    }

    private static bool TryParseAcquire(ReadOnlySpan<char> remainder, out IpcMessage? message)
    {
        message = null;
        var forksToken = ReadToken(ref remainder);
        if (forksToken.IsEmpty || !int.TryParse(forksToken, NumberStyles.Integer, CultureInfo.InvariantCulture, out var forks))
        {
            return false;
        }

        TimeSpan timeout = TimeSpan.Zero;
        while (!remainder.IsEmpty)
        {
            var token = ReadToken(ref remainder);
            if (token.IsEmpty)
            {
                break;
            }

            if (token.Equals("DEADLINE", StringComparison.OrdinalIgnoreCase))
            {
                var value = ReadToken(ref remainder);
                if (!value.IsEmpty && long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var deadlineMs))
                {
                    var deadline = DateTimeOffset.FromUnixTimeMilliseconds(deadlineMs);
                    var remaining = deadline - DateTimeOffset.UtcNow;
                    timeout = remaining <= TimeSpan.Zero ? TimeSpan.Zero : remaining;
                }
                break;
            }
        }

        message = new AcquireRequest(forks, timeout);
        return true;
    }

    private static bool TryParseRelease(ReadOnlySpan<char> remainder, out IpcMessage? message)
    {
        message = null;
        var forksToken = ReadToken(ref remainder);
        if (forksToken.IsEmpty || !int.TryParse(forksToken, NumberStyles.Integer, CultureInfo.InvariantCulture, out var forks))
        {
            return false;
        }

        message = new ReleaseRequest(forks);
        return true;
    }

    private static ReadOnlySpan<char> ReadToken(ref ReadOnlySpan<char> span)
    {
        span = span.TrimStart();
        if (span.IsEmpty)
        {
            return ReadOnlySpan<char>.Empty;
        }

        var index = span.IndexOfAny(' ', '\t');
        if (index < 0)
        {
            var token = span;
            span = ReadOnlySpan<char>.Empty;
            return token;
        }

        var result = span[..index];
        span = span[(index + 1)..];
        return result;
    }
}
