using MetronomeApp.Models;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MetronomeApp.Services;

/// <summary>Synthesizes clicks into a single, always-playing mixer.</summary>
public sealed class AudioService : IAudioService, IDisposable
{
    private const int SampleRate = 44100;
    private const int Channels = 2;
    private const double BeatGain = 0.5;
    private const double SubdivisionGain = 0.3;
    private static readonly TimeSpan ClickDuration = TimeSpan.FromMilliseconds(50);

    private readonly MixingSampleProvider _mixer;
    private readonly WaveOut _output;

    public AudioService()
    {
        _mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, Channels))
        {
            ReadFully = true
        };

        // Two 30 ms buffers: the same 60 ms total latency as before the NAudio 3 upgrade.
        _output = new WaveOut { BufferMilliseconds = 30, NumberOfBuffers = 2 };
        _output.Init(_mixer);
        _output.Play();
    }

    public void PlayClick(ClickType type, SoundProfile sound, double volume)
    {
        var click = new SignalGenerator(SampleRate, Channels)
            {
                Type = SignalGeneratorType.Sin,
                Frequency = sound.FrequencyFor(type),
                Gain = type == ClickType.Subdivision ? SubdivisionGain : BeatGain
            }
            .Take(ClickDuration);

        _mixer.AddMixerInput(new VolumeSampleProvider(click) { Volume = (float)volume });
    }

    public void Dispose() => _output.Dispose();
}
