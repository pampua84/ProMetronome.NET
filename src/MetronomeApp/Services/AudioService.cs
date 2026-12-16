using MetronomeApp.Models;
using NAudio.Wave;

namespace MetronomeApp.Services;

/// <summary>Renders stereo clicks at the exact frame where the timer fires.</summary>
public sealed class AudioService(HighPrecisionTimer timer) : IAudioService, ISampleProvider
{
    private const int SampleRate = HighPrecisionTimer.SampleRate;
    private const int Channels = 2;
    private readonly Dictionary<(SoundProfile, ClickType), float[]> _sounds =
        (from sound in SoundProfile.All
         from type in Enum.GetValues<ClickType>()
         select (sound, type)).ToDictionary(key => key, key => Synthesize(key.sound, key.type));

    private ReadOnlyMemory<float> _remaining;
    private float _volume;

    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, Channels);

    private static float[] Synthesize(SoundProfile sound, ClickType type)
    {
        var samples = new float[SampleRate / 20]; // 50 ms, shorter than the fastest subdivision
        var step = Math.Tau * sound.FrequencyFor(type) / SampleRate;
        var gain = type == ClickType.Subdivision ? 0.3 : 0.5;
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = (float)(gain * Math.Sin(step * i));
        }

        return samples;
    }

    public void PlayClick(ClickType type, SoundProfile sound, double volume)
    {
        _remaining = _sounds.TryGetValue((sound, type), out var samples) ? samples : Synthesize(sound, type);
        _volume = (float)volume;
    }

    public int Read(Span<float> buffer)
    {
        var length = buffer.Length - buffer.Length % Channels;
        while (buffer.Length >= Channels)
        {
            var frames = timer.NextBlock(buffer.Length / Channels);
            var count = Math.Min(frames, _remaining.Length);
            var samples = _remaining.Span;
            for (var i = 0; i < count; i++)
            {
                buffer[2 * i] = buffer[2 * i + 1] = samples[i] * _volume;
            }

            _remaining = _remaining[count..];
            buffer[(count * Channels)..(frames * Channels)].Clear();
            buffer = buffer[(frames * Channels)..];
        }

        return length;
    }
}
