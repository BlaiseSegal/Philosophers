using System.Collections.Generic;

namespace PhilosophersDinnerApp;

internal interface IWorkerPathResolver
{
    (string? Path, IReadOnlyList<string> TriedPaths) Resolve();
}
