using System;

namespace MetronomeApp.Services;

public interface IMetronomeTimer
{
    event Action<int, int> Tick; // beat, subdivision
    void Start(double intervalMs);
    void Stop();
    bool IsRunning { get; }
    void UpdateInterval(double intervalMs);
}
