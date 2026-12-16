using MetronomeApp.Models;

namespace MetronomeApp.Services;

public interface IAudioService
{
    void PlayClick(ClickType type, SoundProfile sound, double volume);
}
