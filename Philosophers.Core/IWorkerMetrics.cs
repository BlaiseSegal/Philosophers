namespace Philosophers.Core;

public interface IWorkerMetrics
{
    void RecordAcquireAttempt();
    void RecordAcquireSuccess(TimeSpan latency);
    void RecordAcquireTimeout(TimeSpan latency);
    void RecordMeal();
    void RecordThinking();
    void RecordSleeping();
    void RecordCompletion();
    void RecordStarvation();
    IDisposable TrackActiveWorker();
}
