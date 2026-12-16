using MetronomeApp.Models;
using MetronomeApp.Services;

namespace MetronomeApp.Tests.Fakes;

internal sealed class FakeAudioService : IAudioService
{
    public List<(ClickType Type, SoundProfile Sound, double Volume)> Clicks { get; } = [];

    public IEnumerable<ClickType> ClickTypes => Clicks.Select(click => click.Type);

    public void PlayClick(ClickType type, SoundProfile sound, double volume) => Clicks.Add((type, sound, volume));
}
