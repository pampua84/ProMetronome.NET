using MetronomeApp.Models;
using MetronomeApp.Services;

namespace MetronomeApp.Tests.Fakes;

internal sealed class FakePresetService(params Preset[] stored) : IPresetService
{
    public IReadOnlyList<Preset> Saved { get; private set; } = [];

    public bool FailLoad { get; set; }

    public bool TryLoadPresets(out IReadOnlyList<Preset> presets)
    {
        presets = FailLoad ? [] : stored;
        return !FailLoad;
    }

    public bool FailSave { get; set; }

    public bool SavePresets(IEnumerable<Preset> presets)
    {
        if (FailSave)
        {
            return false;
        }

        Saved = presets.ToList();
        return true;
    }
}
