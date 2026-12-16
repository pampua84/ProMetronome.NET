using MetronomeApp.Models;

namespace MetronomeApp.Tests.Models;

public class SoundProfileTests
{
    [Theory]
    [InlineData(ClickType.Accent, 1200)]
    [InlineData(ClickType.Beat, 800)]
    [InlineData(ClickType.Subdivision, 600)]
    public void FrequencyFor_returns_the_frequency_of_the_click_type(ClickType type, double expected)
    {
        Assert.Equal(expected, SoundProfile.Classic.FrequencyFor(type));
    }

    [Fact]
    public void All_lists_every_sound_by_name()
    {
        Assert.Equal(["Classic", "Woodblock", "Digital"], SoundProfile.All.Select(sound => sound.ToString()));
    }
}
