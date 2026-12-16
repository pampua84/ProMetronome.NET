using MetronomeApp.Services;

namespace MetronomeApp.Tests.Fakes;

internal sealed class FakeAudioOutput : IAudioOutput
{
    public event Action? Failed;

    public bool IsAvailable { get; set; } = true;

    public bool EnsurePlaying() => IsAvailable;

    public void Fail() => Failed?.Invoke();
}
