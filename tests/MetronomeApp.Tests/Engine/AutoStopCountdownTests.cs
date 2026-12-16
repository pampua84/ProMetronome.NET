using MetronomeApp.Engine;
using MetronomeApp.Tests.Fakes;

namespace MetronomeApp.Tests.Engine;

public class AutoStopCountdownTests
{
    private readonly FakeTimeProvider _time = new();

    [Fact]
    public void Remaining_counts_down_and_never_goes_negative()
    {
        var countdown = new AutoStopCountdown(_time);
        countdown.Start(TimeSpan.FromMinutes(1));

        _time.Advance(TimeSpan.FromSeconds(20));
        Assert.Equal(TimeSpan.FromSeconds(40), countdown.Remaining);
        Assert.False(countdown.IsExpired);

        _time.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(TimeSpan.Zero, countdown.Remaining);
        Assert.True(countdown.IsExpired);
    }
}
