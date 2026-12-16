using System;
using System.IO;
using System.Linq;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MetronomeApp.Services;

public enum ClickType
{
    Accent,
    Beat,
    Subdivision
}

public interface IAudioService
{
    void PlayClick(ClickType type, double volume);
    void SetSoundType(string soundType);
}

public class AudioService : IAudioService
{
    private WaveOutEvent _waveOut;
    private MixingSampleProvider _mixer;
    
    private double _accentFreq = 1200;
    private double _beatFreq = 800;
    private double _subdivisionFreq = 600;

    public AudioService()
    {
        _waveOut = new WaveOutEvent { DesiredLatency = 60 };
        _mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(44100, 2));
        _mixer.ReadFully = true;
        _waveOut.Init(_mixer);
        _waveOut.Play();
    }

    public void PlayClick(ClickType type, double volume)
    {
        double freq = type switch
        {
            ClickType.Accent => _accentFreq,
            ClickType.Beat => _beatFreq,
            ClickType.Subdivision => _subdivisionFreq,
            _ => _beatFreq
        };

        double gain = type == ClickType.Subdivision ? 0.3 : 0.5;
        var source = CreateClick(freq, 0.05, gain);
        var volumeProvider = new VolumeSampleProvider(source) { Volume = (float)volume };
        _mixer.AddMixerInput(volumeProvider);
    }

    public void SetSoundType(string soundType)
    {
        switch (soundType)
        {
            case "Woodblock":
                _accentFreq = 900;
                _beatFreq = 600;
                _subdivisionFreq = 450;
                break;
            case "Digital":
                _accentFreq = 2000;
                _beatFreq = 1000;
                _subdivisionFreq = 800;
                break;
            default: // Classic
                _accentFreq = 1200;
                _beatFreq = 800;
                _subdivisionFreq = 600;
                break;
        }
    }

    private ISampleProvider CreateClick(double frequency, double durationSeconds, double gain)
    {
        var signal = new SignalGenerator(44100, 2)
        {
            Type = SignalGeneratorType.Sin,
            Frequency = frequency,
            Gain = gain
        }.Take(TimeSpan.FromSeconds(durationSeconds));
        
        return signal;
    }
}
