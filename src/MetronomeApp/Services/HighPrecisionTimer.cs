namespace MetronomeApp.Services;

/// <summary>Advances on the output device's frame clock, not a separate polling thread.</summary>
public sealed class HighPrecisionTimer : IMetronomeTimer
{
    internal const int SampleRate = 44100;
    private volatile Run? _currentRun;

    private sealed class Run(Action? tick, double interval)
    {
        public readonly Action? Tick = tick;
        public double Interval = interval;
        public double NextFrame;
        public long Position;
    }

    public event Action? Tick;

    public void Start(double intervalMs)
    {
        _currentRun ??= new Run(Tick, Frames(intervalMs));
    }

    public void Stop() => _currentRun = null;

    public void UpdateInterval(double intervalMs)
    {
        if (_currentRun is { } run)
        {
            Volatile.Write(ref run.Interval, Frames(intervalMs));
        }
    }

    private static double Frames(double ms) => Math.Clamp(double.IsFinite(ms) ? ms : 1000, 1, 60000) * SampleRate / 1000;

    // Only the audio reader advances Position. Round the absolute deadline, never the interval.
    internal int NextBlock(int available)
    {
        var run = _currentRun;
        if (run is null)
        {
            return available;
        }

        if (run.Position == (long)Math.Round(run.NextFrame))
        {
            run.Tick?.Invoke();
            run.NextFrame += Volatile.Read(ref run.Interval);
        }

        var frames = (int)Math.Min(available, (long)Math.Round(run.NextFrame) - run.Position);
        run.Position += frames;
        return frames;
    }
}
