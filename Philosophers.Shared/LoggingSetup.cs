using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace Philosophers.Shared;

public static class LoggingSetup
{
    public static ILoggerFactory CreateLoggerFactory(string applicationName)
    {
        if (string.IsNullOrWhiteSpace(applicationName))
        {
            throw new ArgumentException("Application name must be provided.", nameof(applicationName));
        }

        return LoggerFactory.Create(builder =>
        {
            builder
                .ClearProviders()
                .SetMinimumLevel(LogLevel.Information)
                .AddSimpleConsole(options =>
                {
                    options.TimestampFormat = "HH:mm:ss.fff ";
                    options.SingleLine = true;
                    options.IncludeScopes = true;
                })
                .AddFilter((category, level) =>
                {
                    if (!string.IsNullOrEmpty(category) && category.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase))
                    {
                        return level >= LogLevel.Warning;
                    }

                    return level >= LogLevel.Information;
                });
        }).WithCorrelationScope(applicationName);
    }

    private static ILoggerFactory WithCorrelationScope(this ILoggerFactory factory, string applicationName)
    {
        var correlationId = Guid.NewGuid().ToString("N");

        var logger = factory.CreateLogger("Startup");
        using (logger.BeginScope("app:{App} correlationId:{CorrelationId}", applicationName, correlationId))
        {
            logger.LogInformation("Structured logging initialized");
        }

        return new ScopedLoggerFactory(factory, applicationName, correlationId);
    }

    private sealed class ScopedLoggerFactory : ILoggerFactory
    {
        private readonly ILoggerFactory _inner;
        private readonly string _applicationName;
        private readonly string _correlationId;

        public ScopedLoggerFactory(ILoggerFactory inner, string applicationName, string correlationId)
        {
            _inner = inner;
            _applicationName = applicationName;
            _correlationId = correlationId;
        }

        public void AddProvider(ILoggerProvider provider) => _inner.AddProvider(provider);

        public ILogger CreateLogger(string categoryName)
        {
            var innerLogger = _inner.CreateLogger(categoryName);
            return new ScopedLogger(innerLogger, _applicationName, _correlationId);
        }

        public void Dispose() => _inner.Dispose();
    }

    private sealed class ScopedLogger : ILogger
    {
        private readonly ILogger _inner;
        private readonly string _applicationName;
        private readonly string _correlationId;

        public ScopedLogger(ILogger inner, string applicationName, string correlationId)
        {
            _inner = inner;
            _applicationName = applicationName;
            _correlationId = correlationId;
        }

        public IDisposable BeginScope<TState>(TState state) where TState : notnull
        {
            var baseScope = _inner.BeginScope("app:{App} correlationId:{CorrelationId}", _applicationName, _correlationId) ?? NoopScope.Instance;
            var stateScope = _inner.BeginScope(state) ?? NoopScope.Instance;
            return new CompositeScope(baseScope, stateScope);
        }

        public bool IsEnabled(LogLevel logLevel) => _inner.IsEnabled(logLevel);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            using var scope = _inner.BeginScope("app:{App} correlationId:{CorrelationId}", _applicationName, _correlationId) ?? NoopScope.Instance;
            {
                _inner.Log(logLevel, eventId, state, exception, formatter);
            }
        }
    }

    private sealed class CompositeScope : IDisposable
    {
        private readonly IDisposable _first;
        private readonly IDisposable _second;
        private bool _disposed;

        public CompositeScope(IDisposable first, IDisposable second)
        {
            _first = first;
            _second = second;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _second.Dispose();
            _first.Dispose();
            _disposed = true;
        }
    }

    private sealed class NoopScope : IDisposable
    {
        public static readonly NoopScope Instance = new();

        private NoopScope()
        {
        }

        public void Dispose()
        {
        }
    }
}
