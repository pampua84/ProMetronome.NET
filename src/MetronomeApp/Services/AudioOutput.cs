using System.Diagnostics;
using NAudio;
using NAudio.Wave;

namespace MetronomeApp.Services;

/// <summary>Keeps the source playing and replaces the player after a device failure.</summary>
public sealed class AudioOutput(ISampleProvider source, Func<IWavePlayer> createPlayer) : IAudioOutput, IDisposable
{
    private IWavePlayer? _player;
    private volatile bool _hasStopped;

    public event Action? Failed;

    public bool EnsurePlaying()
    {
        if (_player is not null && !_hasStopped)
        {
            return true;
        }

        Dispose();
        _hasStopped = false;
        _player = createPlayer();
        _player.PlaybackStopped += OnPlaybackStopped;
        try
        {
            _player.Init(source);
            _player.Play();
            return !_hasStopped;
        }
        catch (MmException exception)
        {
            Trace.TraceWarning($"Could not open the audio device: {exception.Message}");
            Dispose();
            return false;
        }
    }

    public void Dispose()
    {
        if (_player is null)
        {
            return;
        }

        _player.PlaybackStopped -= OnPlaybackStopped;
        _player.Dispose();
        _player = null;
    }

    // The source never ends, so any stop is a failure. The player is replaced later, in EnsurePlaying,
    // because this can run on the player's own thread.
    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        if (sender != _player)
        {
            return;
        }

        Trace.TraceWarning($"Audio output stopped: {e.Exception?.Message}");
        _hasStopped = true;
        Failed?.Invoke();
    }
}
