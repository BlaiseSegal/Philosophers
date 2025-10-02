using System;
using System.Collections.Generic;
using System.IO;

namespace PhilosophersDinnerApp;

internal sealed class WorkerPathResolver : IWorkerPathResolver
{
    public (string? Path, IReadOnlyList<string> TriedPaths) Resolve()
    {
        var tried = new List<string>();
        string Try(string candidate)
        {
            tried.Add(candidate);
            return candidate;
        }

        var baseDir = AppContext.BaseDirectory;

        var candidate = Try(Path.Combine(baseDir, "worker", "PhilosopherWorker.dll"));
        if (File.Exists(candidate)) return (candidate, tried);

        foreach (var cfg in new[] { "Debug", "Release" })
        {
            candidate = Try(Path.GetFullPath(Path.Combine(baseDir, "../../../../PhilosopherWorker/bin", cfg, "net9.0", "PhilosopherWorker.dll")));
            if (File.Exists(candidate)) return (candidate, tried);
        }

        candidate = Try(Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "PhilosopherWorker/bin/Debug/net9.0/PhilosopherWorker.dll")));
        if (File.Exists(candidate)) return (candidate, tried);

        candidate = Try(Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "PhilosopherWorker/bin/Release/net9.0/PhilosopherWorker.dll")));
        if (File.Exists(candidate)) return (candidate, tried);

        candidate = Try(Path.Combine(baseDir, "../worker/PhilosopherWorker.dll"));
        if (File.Exists(candidate)) return (Path.GetFullPath(candidate), tried);

        return (null, tried);
    }
}
