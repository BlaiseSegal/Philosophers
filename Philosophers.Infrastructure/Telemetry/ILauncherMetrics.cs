namespace Philosophers.Infrastructure.Telemetry;

public interface ILauncherMetrics
{
    IDisposable TrackClientConnection();
    void PublishForkState(Func<int> getForks, Func<int> getWaiting);
    void RecordAcquireResult(bool success);
    void RecordRelease(int forks);
    void RecordError(string category);
}
