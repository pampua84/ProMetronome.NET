using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MetronomeApp.Engine;
using MetronomeApp.Models;
using MetronomeApp.Services;

namespace MetronomeApp.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private const int MinBeatsPerMeasure = 2;
    private const int MaxBeatsPerMeasure = 8;

    private readonly IMetronomeTimer _timer;
    private readonly IAudioService _audio;
    private readonly IPresetService _presetService;
    private readonly BeatSequencer _sequencer = new();
    private readonly TempoTrainer _trainer = new();
    private readonly AutoStopCountdown _countdown;
    private readonly TapTempo _tapTempo;

    // Keeps a tick on the timer thread from interleaving with start/stop on the UI thread.
    // Must stay re-entrant: a tick can change Bpm, which locks again in UpdateTimerInterval.
    // Ticks wait for it instead of using TryEnter, so contention never drops a click.
    private readonly Lock _playbackLock = new();

    [ObservableProperty]
    public partial int Bpm { get; set; } = 120;

    [ObservableProperty]
    public partial int BeatsPerMeasure { get; set; } = 4;

    [ObservableProperty]
    public partial int BeatValue { get; set; } = 4;

    [ObservableProperty]
    public partial Subdivision Subdivision { get; set; } = Subdivision.Quarter;

    [ObservableProperty]
    public partial SoundProfile SelectedSound { get; set; } = SoundProfile.Classic;

    [ObservableProperty]
    public partial double Volume { get; set; } = 0.8;

    [ObservableProperty]
    public partial bool IsRunning { get; set; }

    [ObservableProperty]
    public partial int CurrentBeat { get; set; }

    [ObservableProperty]
    public partial int CurrentSubdivision { get; set; }

    [ObservableProperty]
    public partial bool IsVisualAccent { get; set; }

    // Flips on every non-accent beat; the view pulses on each change.
    [ObservableProperty]
    public partial bool BeatPulseToggle { get; set; }

    [ObservableProperty]
    public partial bool IsAutoStopEnabled { get; set; }

    [ObservableProperty]
    public partial int AutoStopMinutes { get; set; } = 5;

    [ObservableProperty]
    public partial string TimeRemainingDisplay { get; set; } = "00:00";

    [ObservableProperty]
    public partial bool IsTrainerEnabled { get; set; }

    [ObservableProperty]
    public partial int TrainerTargetBpm { get; set; } = 160;

    [ObservableProperty]
    public partial int TrainerBpmStep { get; set; } = 5;

    [ObservableProperty]
    public partial int TrainerMeasureInterval { get; set; } = 4;

    public MainViewModel(
        IMetronomeTimer timer,
        IAudioService audio,
        IPresetService presetService,
        TimeProvider timeProvider)
    {
        _timer = timer;
        _audio = audio;
        _presetService = presetService;
        _countdown = new AutoStopCountdown(timeProvider);
        _tapTempo = new TapTempo(timeProvider);
        SavedPresets = new ObservableCollection<Preset>(presetService.LoadPresets());

        _timer.Tick += OnTimerTick;
    }

    public ObservableCollection<Preset> SavedPresets { get; }
    
    private double IntervalMs => 60000.0 / Bpm / (int)Subdivision;

    [RelayCommand]
    private void ToggleStartStop()
    {
        lock (_playbackLock)
        {
            if (IsRunning)
            {
                Stop();
            }
            else
            {
                Start();
            }
        }
    }

    [RelayCommand]
    private void TapTempo()
    {
        if (_tapTempo.Tap() is { } bpm)
        {
            Bpm = bpm;
        }
    }

    [RelayCommand]
    private void BpmPlus() => Bpm = TempoRange.Clamp(Bpm + 1);

    [RelayCommand]
    private void BpmMinus() => Bpm = TempoRange.Clamp(Bpm - 1);

    [RelayCommand]
    private void SaveCurrentAsPreset()
    {
        SavedPresets.Add(new Preset
        {
            Name = $"Preset {Bpm} BPM",
            Bpm = Bpm,
            BeatsPerMeasure = BeatsPerMeasure,
            BeatValue = BeatValue,
            Subdivision = Subdivision
        });
        _presetService.SavePresets(SavedPresets);
    }

    [RelayCommand]
    private void LoadPreset(Preset? preset)
    {
        if (preset is null)
        {
            return;
        }

        // The file can be edited by hand, so don't trust its values.
        Bpm = TempoRange.Clamp(preset.Bpm);
        BeatsPerMeasure = Math.Clamp(preset.BeatsPerMeasure, MinBeatsPerMeasure, MaxBeatsPerMeasure);
        BeatValue = preset.BeatValue;
        Subdivision = Enum.IsDefined(preset.Subdivision) ? preset.Subdivision : Subdivision.Quarter;
    }

    partial void OnBpmChanged(int value) => UpdateTimerInterval();

    partial void OnSubdivisionChanged(Subdivision value) => UpdateTimerInterval();

    partial void OnIsAutoStopEnabledChanged(bool value)
    {
        if (value && IsRunning)
        {
            StartCountdown();
        }
    }

    private void Start()
    {
        if (IsAutoStopEnabled)
        {
            StartCountdown();
        }

        // Set before starting: the first tick can arrive immediately.
        IsRunning = true;
        _timer.Start(IntervalMs);
    }

    private void Stop()
    {
        _timer.Stop();
        IsRunning = false;

        _sequencer.Reset();
        _trainer.Reset();
        CurrentBeat = 0;
        CurrentSubdivision = 0;
        IsVisualAccent = false; // so the first accent after a restart pulses again
    }

    private void UpdateTimerInterval()
    {
        if (!IsRunning)
        {
            return;
        }
        
        lock (_playbackLock)
        {
            _timer.UpdateInterval(IntervalMs);
        }
    }

    // Runs on the timer thread; WPF marshals the property notifications to the UI.
    private void OnTimerTick()
    {
        lock (_playbackLock)
        {
            if (!IsRunning || !UpdateCountdown())
            {
                return;
            }

            var tick = _sequencer.Next(BeatsPerMeasure, (int)Subdivision);
            CurrentBeat = tick.Beat;
            CurrentSubdivision = tick.Subdivision;

            _audio.PlayClick(tick.ClickType, SelectedSound, Volume);
            PulseIndicator(tick);

            if (tick.EndsMeasure && IsTrainerEnabled)
            {
                Bpm = _trainer.CompleteMeasure(Bpm, TrainerTargetBpm, TrainerBpmStep, TrainerMeasureInterval);
            }
        }
    }

    private void PulseIndicator(BeatTick tick)
    {
        if (!tick.IsBeat)
        {
            return;
        }

        IsVisualAccent = tick.IsAccent;
        if (!tick.IsAccent)
        {
            BeatPulseToggle = !BeatPulseToggle;
        }
    }

    private void StartCountdown()
    {
        _countdown.Start(TimeSpan.FromMinutes(Math.Max(1, AutoStopMinutes)));
        ShowTimeRemaining();
    }

    // Refreshes the auto-stop display. Returns false if time ran out and playback stopped.
    private bool UpdateCountdown()
    {
        if (!IsAutoStopEnabled)
        {
            return true;
        }

        ShowTimeRemaining();
        if (!_countdown.IsExpired)
        {
            return true;
        }

        Stop();
        return false;
    }

    private void ShowTimeRemaining()
    {
        var remaining = _countdown.Remaining;
        TimeRemainingDisplay = $"{(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}";
    }
}
