# 🍽️ Philosophers 

This project turns the classic Dining Philosophers problem using C#/.NET 9. It demonstrates how to combine concurrency patterns, observability tooling, and architectural practices in a measurable, testable solution.

Highlights:
- **Concurrency & IPC**: multi-process orchestration via typed named pipes, coordination policies, backoff strategies.
- **Observability**: OpenTelemetry instrumentation (Prometheus, Grafana), business metrics (p95/p99 acquisition latency, starvation, active workers), structured logging with correlation IDs.
- **Modular Architecture**: separation between core domain logic (`Philosophers.Core`), infrastructure (`Philosophers.Infrastructure`), application runtimes (`PhilosophersDinner`, `PhilosopherWorker`), and shared utilities (`Philosophers.Shared`).
- **Performance Engineering**: automated load scenarios, CPU/memory tracking, retry policies that tame tail latencies.



---

## 🧩 Solution Layout

```
Philosophers.sln
├── Philosophers.Core           # Domain: simulator, retry policies, abstract metrics
├── Philosophers.Infrastructure # Typed IPC, fork coordinator, launcher telemetry, path resolver
├── Philosophers.Shared         # Structured logging, exit codes, shared utilities
├── PhilosophersDinner          # Launcher host: pipes, worker manager, Prometheus host
├── PhilosopherWorker           # Worker host: DI runtime, IPC client, observer, retry policy
└── Philosophers.Tests          # Unit tests (IPC parser, retry, metrics, simulator) + load scenarios
```

Key components:
- `NamedPipeServer` consumes a strongly-typed contract (`AcquireRequest`, `ReleaseRequest`, `PingRequest`) and delegates validation / metrics to `PhilosopherCommandHandler`.
- `WorkerRuntime` provisions a buffered pipe client, injects a configurable backoff policy (`BackoffRetryPolicy`), and pushes metrics via `IWorkerMetrics`.
- `LauncherRuntime` orchestrates `IWorkerPathResolver`, `IMetricsHost` (Prometheus endpoint), `IWorkerProcessManager` (worker lifecycle), and the named pipe server.
- `PhilosopherSimulator` combines `IPhilosopherClient`, `IPhilosopherObserver`, `IWorkerMetrics`, and `IAcquisitionRetryPolicy` to monitor every stage of a philosopher’s lifecycle.

---

## 🛠️ Getting Started

1. **Configure environment**
   ```bash
   cp .env.example .env
   # Adjust variables (ports, Grafana credentials, number of philosophers, ...)
   ```

2. **Launch full stack (observability + app)**
   ```bash
   docker compose up -d --build
   docker compose ps
   ```
   - Launcher metrics: http://localhost:${LAUNCHER_METRICS_PORT:-9090}/metrics
   - dotnet-monitor (optional): http://localhost:${MONITOR_PORT:-52324}/metrics
   - Prometheus: http://localhost:${PROM_PORT:-9099}/targets
   - Grafana: http://localhost:${GRAFANA_PORT:-3000} (credentials from `.env`)

3. **Explore Grafana dashboard**
   `Philosophers – Observability` includes:
   - p95 / p99 acquisition latency
   - Meals throughput
   - Acquisitions vs timeouts
   - Starvations (5m) & active IPC clients
   - CPU usage, GC pauses, .NET heap size

4. **Shutdown & cleanup**
   ```bash
   docker compose down -v
   ```

---

## 📦 Software Stack

| Component                 | Responsibility                                                   |
|---------------------------|------------------------------------------------------------------|
| `PhilosophersDinner`      | Launcher: arbitration, IPC server, worker processes, metrics     |
| `PhilosopherWorker`       | Philosopher runtime: simulation, retry policy, worker metrics    |
| `Philosophers.Core`       | Domain: simulator, backoff policies, metric abstractions         |
| `Philosophers.Infrastructure` | Typed IPC, fork coordinator, launcher telemetry, path resolver |
| `Prometheus`              | Metric scraping & storage                                        |
| `Grafana`                 | Visualization (pre-provisioned dashboards)                       |
| `dotnet-monitor` (optional) | Runtime diagnostics (dumps, traces, metrics)                  |

---

## 🧪 Tests & Load Scenarios

- **Unit tests** (`dotnet test --configuration Release`) cover:
  - Exponential backoff (`BackoffRetryPolicyTests`)
  - Typed IPC parser (`IpcMessageParserTests`)
  - OTEL worker metrics (`PhiloWorkerMetricsTests`)
  - Deterministic simulator behaviour (`PhilosopherSimulatorTests`)
  - Optional load scenario (`CoordinatorLoadTests`, marked `Skip` to avoid CI overhead)

- **Performance benchmarks**
  - Run the full Docker stack and observe p95/p99 under sustained load.
  - Prometheus alerts monitor timeout bursts and starvation events.

---

## ⚙️ Useful Commands

```bash
# Build the full solution
dotnet build --configuration Release

# Run unit tests
dotnet test --configuration Release

# Launch the launcher locally without Docker
dotnet run --project PhilosophersDinner -- 5 2000 100 100 20

# Run a worker standalone
dotnet run --project PhilosopherWorker -- 1 2000 100 100 20
```

---

## 🧠 Concepts & Practices Showcased

- **Responsibility separation** between domain, infrastructure, and app hosts.
- **Explicit DI scoping**: root providers per executable, explicit injection of `ILoggerFactory`, `IWorkerMetrics`, `IAcquisitionRetryPolicy`.
- **Resilience engineering**: configurable backoff, cancellation support, metrics for critical sections.
- **Structured logging** with minimal allocations (scopes with correlation IDs on every request/connection).
- **Allocation tuning**: `ReadOnlySpan` parsing, buffered streams, pooled tasks around `SemaphoreSlim`.
- **Complete observability**: native OTEL instrumentation, dashboards, and Prometheus alerts ready out-of-the-box.

---
