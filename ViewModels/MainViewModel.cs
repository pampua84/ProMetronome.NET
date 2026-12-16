using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MetronomeApp.Models;
using MetronomeApp.Services;

namespace MetronomeApp.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IMetronomeTimer _timer;
    private readonly IAudioService _audio;
    private readonly IPresetService _presets;

    [ObservableProperty] private int _bpm = 120;
    [ObservableProperty] private int _beatsPerMeasure = 4;
    [ObservableProperty] private int _beatValue = 4;
    [ObservableProperty] private Subdivision _subdivision = Subdivision.Quarter;
    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private int _currentBeat;
    [ObservableProperty] private int _currentSubdivision;
    [ObservableProperty] private double _volume = 0.8;
    [ObservableProperty] private string _selectedSound = "Classic";
    [ObservableProperty] private bool _isVisualAccent;
    // Flips on every non-accent beat; the view pulses on each change.
    [ObservableProperty] private bool _beatPulseToggle;

    // Position of the next tick. Kept apart from CurrentBeat/CurrentSubdivision so those raise change notifications.
    private int _nextBeat;
    private int _nextSubdivision;

    // Auto-stop Timer Properties
    [ObservableProperty] private bool _isAutoStopEnabled;
    [ObservableProperty] private int _autoStopMinutes = 5;
    [ObservableProperty] private string _timeRemainingDisplay = "00:00";
    private DateTime _stopTime;

    // Tempo Trainer Properties
    [ObservableProperty] private bool _isTrainerEnabled;
    [ObservableProperty] private int _trainerTargetBpm = 160;
    [ObservableProperty] private int _trainerBpmStep = 5;
    [ObservableProperty] private int _trainerMeasureInterval = 4;
    private int _measureCounter = 0;

    public ObservableCollection<string> SoundTypes { get; } = new() { "Classic", "Woodblock", "Digital" };
    public ObservableCollection<Preset> SavedPresets { get; } = new();

    private readonly Stopwatch _tapStopwatch = new();
    private readonly System.Collections.Generic.List<long> _tapIntervals = new();

    public MainViewModel(IMetronomeTimer timer, IAudioService audio, IPresetService presets)
    {
        _timer = timer;
        _audio = audio;
        _presets = presets;

        _timer.Tick += OnTimerTick;
        
        LoadPresets();
    }

    private void OnTimerTick(int beat, int sub)
    {
        // Handle auto-stop timer
        if (IsRunning && IsAutoStopEnabled)
        {
            var remaining = _stopTime - DateTime.Now;
            if (remaining.TotalSeconds <= 0)
            {
                // Stop the timer
                _timer.Stop();
                IsRunning = false;
                ResetBeatPosition();
                TimeRemainingDisplay = "00:00";
                return;
            }
            TimeRemainingDisplay = remaining.ToString(@"mm\:ss");
        }

        // Internal state update
        int subsPerBeat = (int)Subdivision;
        
        CurrentBeat = _nextBeat;
        CurrentSubdivision = _nextSubdivision;

        // Play sound
        ClickType clickType = ClickType.Beat;
        if (CurrentBeat == 0 && CurrentSubdivision == 0)
        {
            clickType = ClickType.Accent;
        }
        else if (CurrentSubdivision != 0)
        {
            clickType = ClickType.Subdivision;
        }
        
        _audio.PlayClick(clickType, Volume);

        // Trigger visual pulse
        bool isAccent = CurrentBeat == 0 && CurrentSubdivision == 0;
        bool isBeat = CurrentSubdivision == 0;
        if (isBeat)
        {
            IsVisualAccent = isAccent;
            if (!isAccent) BeatPulseToggle = !BeatPulseToggle;
        }

        // Advance state for NEXT tick
        _nextSubdivision++;
        if (_nextSubdivision >= subsPerBeat)
        {
            _nextSubdivision = 0;
            _nextBeat++;
            if (_nextBeat >= BeatsPerMeasure)
            {
                _nextBeat = 0;
                HandleTrainerStep();
            }
        }
    }

    private void ResetBeatPosition()
    {
        _nextBeat = 0;
        _nextSubdivision = 0;
        CurrentBeat = 0;
        CurrentSubdivision = 0;
        IsVisualAccent = false; // so the first accent after a restart pulses again
    }

    private void HandleTrainerStep()
    {
        if (!IsTrainerEnabled) return;

        _measureCounter++;
        if (_measureCounter >= TrainerMeasureInterval)
        {
            _measureCounter = 0;
            if (Bpm < TrainerTargetBpm)
            {
                Bpm = Math.Min(TrainerTargetBpm, Bpm + TrainerBpmStep);
            }
            else if (Bpm > TrainerTargetBpm)
            {
                Bpm = Math.Max(TrainerTargetBpm, Bpm - TrainerBpmStep);
            }
        }
    }

    [RelayCommand]
    private void ToggleStartStop()
    {
        if (IsRunning)
        {
            _timer.Stop();
            IsRunning = false;
            ResetBeatPosition();
        }
        else
        {
            if (IsAutoStopEnabled)
            {
                _stopTime = DateTime.Now.AddMinutes(AutoStopMinutes);
                TimeRemainingDisplay = TimeSpan.FromMinutes(AutoStopMinutes).ToString(@"mm\:ss");
            }
            
            UpdateTimerInterval();
            _timer.Start(CalculateInterval());
            IsRunning = true;
        }
    }

    [RelayCommand]
    private void TapTempo()
    {
        if (!_tapStopwatch.IsRunning)
        {
            _tapStopwatch.Start();
            return;
        }

        long elapsed = _tapStopwatch.ElapsedMilliseconds;
        _tapStopwatch.Restart();

        if (elapsed > 2000) // Reset if more than 2 seconds
        {
            _tapIntervals.Clear();
            return;
        }

        _tapIntervals.Add(elapsed);
        if (_tapIntervals.Count > 4) _tapIntervals.RemoveAt(0);

        double avg = _tapIntervals.Average();
        Bpm = (int)Math.Clamp(60000 / avg, 20, 240);
    }

    partial void OnBpmChanged(int value) => UpdateTimerInterval();
    partial void OnSubdivisionChanged(Subdivision value) => UpdateTimerInterval();
    partial void OnSelectedSoundChanged(string value) => _audio.SetSoundType(value);

    private void UpdateTimerInterval()
    {
        if (IsRunning)
        {
            _timer.UpdateInterval(CalculateInterval());
        }
    }

    private double CalculateInterval()
    {
        // Interval in ms = (60000 / BPM) / Subdivisions
        return (60000.0 / Bpm) / (int)Subdivision;
    }

    private void LoadPresets()
    {
        var loaded = _presets.LoadPresets();
        foreach (var p in loaded) SavedPresets.Add(p);
    }

    [RelayCommand]
    private void SaveCurrentAsPreset()
    {
        var p = new Preset { Name = $"Preset {Bpm} BPM", Bpm = Bpm, BeatsPerMeasure = BeatsPerMeasure, BeatValue = BeatValue, Subdivision = Subdivision };
        SavedPresets.Add(p);
        _presets.SavePresets(SavedPresets.ToList());
    }

    [RelayCommand]
    private void LoadPreset(Preset p)
    {
        if (p == null) return;
        Bpm = p.Bpm;
        BeatsPerMeasure = p.BeatsPerMeasure;
        BeatValue = p.BeatValue;
        Subdivision = p.Subdivision;
    }

    [RelayCommand] private void BpmPlus() => Bpm = Math.Min(240, Bpm + 1);
    [RelayCommand] private void BpmMinus() => Bpm = Math.Max(20, Bpm - 1);
}
