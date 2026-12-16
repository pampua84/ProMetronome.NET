namespace MetronomeApp.Tests.Fakes;

/// <summary>A clock that only moves when the test says so.</summary>
internal sealed class FakeTimeProvider : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public int TimestampReads { get; private set; }

    public override long GetTimestamp()
    {
        TimestampReads++;
        return _ticks;
    }

    public void Advance(TimeSpan by) => _ticks += by.Ticks;
}
