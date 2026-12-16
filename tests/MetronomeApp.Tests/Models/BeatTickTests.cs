using MetronomeApp.Models;

namespace MetronomeApp.Tests.Models;

public class BeatTickTests
{
    [Theory]
    [InlineData(0, 0, ClickType.Accent)]
    [InlineData(2, 0, ClickType.Beat)]
    [InlineData(0, 1, ClickType.Subdivision)]
    [InlineData(2, 3, ClickType.Subdivision)]
    public void ClickType_depends_on_position(int beat, int subdivision, ClickType expected)
    {
        Assert.Equal(expected, new BeatTick(beat, subdivision, false).ClickType);
    }
}
