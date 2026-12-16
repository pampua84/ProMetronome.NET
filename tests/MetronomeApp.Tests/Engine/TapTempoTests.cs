using MetronomeApp.Engine;
using MetronomeApp.Tests.Fakes;

namespace MetronomeApp.Tests.Engine;

public class TapTempoTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly TapTempo _tapTempo;

    public TapTempoTests() => _tapTempo = new TapTempo(_time);

    private int? TapAfter(int milliseconds)
    {
        _time.Advance(TimeSpan.FromMilliseconds(milliseconds));
        return _tapTempo.Tap();
    }

    [Fact]
    public void First_tap_gives_no_tempo()
    {
        Assert.Null(_tapTempo.Tap());
    }

    [Fact]
    public void Tempo_is_the_average_of_the_last_four_intervals()
    {
        _tapTempo.Tap();
        Assert.Equal(60, TapAfter(1000));

        for (var i = 0; i < 3; i++)
        {
            TapAfter(500);
        }

        Assert.Equal(120, TapAfter(500)); // the 1000 ms interval has dropped out
    }

    [Fact]
    public void A_long_pause_starts_over()
    {
        _tapTempo.Tap();
        TapAfter(1000);

        Assert.Null(TapAfter(2001));
        Assert.Equal(120, TapAfter(500));
    }

    [Theory]
    [InlineData(100, 240)]
    [InlineData(2000, 30)]
    [InlineData(0, 240)]
    public void Tempo_stays_within_the_supported_range(int interval, int expected)
    {
        _tapTempo.Tap();

        Assert.Equal(expected, TapAfter(interval));
    }
}
