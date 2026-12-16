using MetronomeApp.Models;

namespace MetronomeApp.Services;

public interface IPresetService
{
    /// <summary>Returns false if stored presets may exist but couldn't be read; saving would then lose them.</summary>
    bool TryLoadPresets(out IReadOnlyList<Preset> presets);

    bool SavePresets(IEnumerable<Preset> presets);
}
