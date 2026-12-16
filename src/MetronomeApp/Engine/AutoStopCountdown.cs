namespace MetronomeApp.Engine;

/// <summary>Counts down to the automatic stop, using a clock that ignores wall-time changes.</summary>
public sealed class AutoStopCountdown(TimeProvider timeProvider)
{
    private TimeSpan _duration;
    private long _startedAt;

    public TimeSpan Remaining
    {
        get
        {
            var remaining = _duration - timeProvider.GetElapsedTime(_startedAt);
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }

    public bool IsExpired => Remaining == TimeSpan.Zero;

    public void Start(TimeSpan duration)
    {
        _duration = duration;
        _startedAt = timeProvider.GetTimestamp();
    }
}
