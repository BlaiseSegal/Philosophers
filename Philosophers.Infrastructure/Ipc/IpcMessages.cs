using System;

namespace Philosophers.Infrastructure.Ipc;

public abstract record IpcMessage;

public sealed record AcquireRequest(int Forks, TimeSpan Timeout) : IpcMessage;

public sealed record ReleaseRequest(int Forks) : IpcMessage;

public sealed record PingRequest() : IpcMessage;
