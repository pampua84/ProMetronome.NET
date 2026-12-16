namespace MetronomeApp.Services;

/// <summary>The audio device stream that clocks the metronome.</summary>
public interface IAudioOutput
{
    /// <summary>Raised when the device stops unexpectedly; can arrive on any thread.</summary>
    event Action? Failed;

    /// <summary>Opens the device, or reopens it after a failure. Returns false if that isn't possible.</summary>
    bool EnsurePlaying();
}
