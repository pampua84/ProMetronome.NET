using MetronomeApp.Models;

namespace MetronomeApp.Engine;

/// <summary>Estimates a tempo from the average of the latest tap intervals.</summary>
public sealed class TapTempo(TimeProvider timeProvider)
{
    private const int MaxIntervals = 4;
    private static readonly TimeSpan ResetAfter = TimeSpan.FromSeconds(2);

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

        _intervalsMs.Enqueue(elapsed.TotalMilliseconds);
        if (_intervalsMs.Count > MaxIntervals)
        {
            _intervalsMs.Dequeue();
        }

        var bpm = 60000 / _intervalsMs.Average();
        return (int)Math.Clamp(bpm, TempoRange.Minimum, TempoRange.Maximum);
    }
}
