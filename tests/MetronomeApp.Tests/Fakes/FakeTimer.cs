using MetronomeApp.Services;

namespace MetronomeApp.Tests.Fakes;

internal sealed class FakeTimer : IMetronomeTimer
{
    public event Action? Tick;

    public Action CaptureTick() => Tick!;

    public bool IsRunning { get; private set; }
    public double IntervalMs { get; private set; }

    public void Start(double intervalMs)
    {
        IsRunning = true;
        IntervalMs = intervalMs;
    }

    public void Stop() => IsRunning = false;

    public void UpdateInterval(double intervalMs) => IntervalMs = intervalMs;

    // Fires even when stopped, like a tick that was already in flight.
    public void Fire(int times = 1)
    {
        for (var i = 0; i < times; i++)
        {
            Tick?.Invoke();
        }
    }
}
