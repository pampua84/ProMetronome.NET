using NAudio.Wave;

namespace MetronomeApp.Tests.Fakes;

internal sealed class FakeWavePlayer : IWavePlayer
{
    public event EventHandler<StoppedEventArgs>? PlaybackStopped;

    public bool IsDisposed { get; private set; }
    public bool StopDuringPlay { get; set; }
    public float Volume { get; set; } = 1;
    public PlaybackState PlaybackState { get; private set; }
    public WaveFormat OutputWaveFormat { get; private set; } = new();

    public void Init(IWaveProvider waveProvider) => OutputWaveFormat = waveProvider.WaveFormat;

    public void Play()
    {
        PlaybackState = PlaybackState.Playing;
        if (StopDuringPlay)
        {
            Stop();
            PlaybackStopped?.Invoke(this, new StoppedEventArgs(new InvalidOperationException("Device stopped during startup")));
        }
    }

    public void Pause() => PlaybackState = PlaybackState.Paused;

    public void Stop() => PlaybackState = PlaybackState.Stopped;

    public void Dispose() => IsDisposed = true;

    public void Fail()
    {
        Stop();
        PlaybackStopped?.Invoke(this, new StoppedEventArgs(new InvalidOperationException("Device lost")));
    }
}
