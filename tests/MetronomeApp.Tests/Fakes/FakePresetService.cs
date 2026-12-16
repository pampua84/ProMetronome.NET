using MetronomeApp.Models;
using MetronomeApp.Services;

namespace MetronomeApp.Tests.Fakes;

internal sealed class FakePresetService(params Preset[] stored) : IPresetService
{
    public IReadOnlyList<Preset> Saved { get; private set; } = [];

    public IReadOnlyList<Preset> LoadPresets() => stored;

    public void SavePresets(IEnumerable<Preset> presets) => Saved = presets.ToList();
}
