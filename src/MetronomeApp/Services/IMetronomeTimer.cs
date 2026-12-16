namespace MetronomeApp.Services;

public interface IMetronomeTimer
{
    /// <summary>Raised once per interval, on a background thread.</summary>
    event Action? Tick;

    void Start(double intervalMs);
    void Stop();
    void UpdateInterval(double intervalMs);
}
