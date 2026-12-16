using MetronomeApp.Models;

namespace MetronomeApp.Engine;

/// <summary>Estimates a tempo from the average of the latest tap intervals.</summary>
public sealed class TapTempo(TimeProvider timeProvider)
{
    private const int MaxIntervals = 4;
    private static readonly TimeSpan ResetAfter = TimeSpan.FromSeconds(60.0 / TempoRange.Minimum * 1.05);

    // A new interval this many times longer or shorter than the average starts a new tempo.
    private const double TempoChangeRatio = 1.8;

    private readonly Queue<double> _intervalsMs = new();
    private long? _lastTap;

    /// <summary>Registers a tap and returns the estimated tempo, or null if there are not enough taps yet.</summary>
    public int? Tap()
    {
        var now = timeProvider.GetTimestamp();
        var previous = _lastTap;
        _lastTap = now;

        if (previous is null)
        {
            return null;
        }

        var elapsed = timeProvider.GetElapsedTime(previous.Value, now);
        if (elapsed > ResetAfter)
        {
            _intervalsMs.Clear();
            return null;
        }

        var interval = elapsed.TotalMilliseconds;
        if (_intervalsMs.Count > 0 && IsTempoChange(interval, _intervalsMs.Average()))
        {
            _intervalsMs.Clear();
        }

        _intervalsMs.Enqueue(interval);
        if (_intervalsMs.Count > MaxIntervals)
        {
            _intervalsMs.Dequeue();
        }

        var bpm = 60000 / _intervalsMs.Average();
        return (int)Math.Clamp(bpm, TempoRange.Minimum, TempoRange.Maximum);
    }

    private static bool IsTempoChange(double interval, double average) =>
        Math.Max(interval, average) > TempoChangeRatio * Math.Min(interval, average);
}
