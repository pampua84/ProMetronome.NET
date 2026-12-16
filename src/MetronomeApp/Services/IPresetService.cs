using MetronomeApp.Models;

namespace MetronomeApp.Services;

public interface IPresetService
{
    IReadOnlyList<Preset> LoadPresets();
    void SavePresets(IEnumerable<Preset> presets);
}
