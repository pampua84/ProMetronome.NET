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
    private const int MaxAutoStopMinutes = 999;

    private readonly IMetronomeTimer _timer;
    private readonly IAudioService _audio;
    private readonly IAudioOutput _output;
    private readonly IPresetService _presetService;
    private readonly IThemeService _themeService;
    private readonly BeatSequencer _sequencer = new();
    private readonly TempoTrainer _trainer = new();
    private readonly AutoStopCountdown _countdown;
    private readonly TapTempo _tapTempo;

    // Keeps an audio tick from interleaving with start/stop on the UI thread.
    // Must stay re-entrant: a tick can change Bpm, which locks again in UpdateTimerInterval.
    // Ticks wait for it instead of using TryEnter, so contention never drops a click.
    private readonly Lock _playbackLock = new();
    private Action? _currentTick;
    private long _runId;
    private int _displayedSeconds = -1;
    private bool _presetsLoaded;
    private bool _trainerMeasureEnded; // a measure finished with the trainer on; counted on the next downbeat

    [ObservableProperty]
    public partial int Bpm { get; set; } = 120;

    /// <summary>0 means no time signature: no accent, and the trainer counts beats instead of measures.</summary>
    public int BeatsPerMeasure
    {
        get;
        set
        {
            // One lock for the value and the reset, so no tick can count the old unit in between.
            lock (_playbackLock)
            {
                var hadTimeSignature = HasTimeSignature;
                if (!SetProperty(ref field, value) || HasTimeSignature == hadTimeSignature)
                {
                    return;
                }

                // The trainer now counts measures instead of beats, or the other way round.
                _trainer.Reset();
                _trainerMeasureEnded = false;
                OnPropertyChanged(nameof(HasTimeSignature));
            }
        }
    } = 4;

    public bool HasTimeSignature => BeatsPerMeasure > 0;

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

    public bool IsAutoStopEnabled
    {
        get;
        set
        {
            lock (_playbackLock)
            {
                if (value && !field && IsRunning)
                {
                    StartCountdown();
                }

                SetProperty(ref field, value);
            }
        }
    }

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
        IAudioOutput output,
        IPresetService presetService,
        IThemeService themeService,
        TimeProvider timeProvider)
    {
        _timer = timer;
        _audio = audio;
        _output = output;
        _presetService = presetService;
        _themeService = themeService;
        _countdown = new AutoStopCountdown(timeProvider);
        _tapTempo = new TapTempo(timeProvider);

        _output.Failed += OnAudioFailed;
        EnsurePresetsLoaded();
    }

    public ObservableCollection<Preset> SavedPresets { get; } = [];

    public AppTheme Theme => _themeService.Current;

    [ObservableProperty]
    public partial bool PresetSaveFailed { get; private set; }

    [ObservableProperty]
    public partial bool AudioFailed { get; private set; }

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
    private void BpmPlus() => NudgeBpm(1);

    [RelayCommand]
    private void BpmMinus() => NudgeBpm(-1);

    public void NudgeBpm(int delta) => Bpm = TempoRange.Clamp(Bpm + delta);

    [RelayCommand]
    private void AutoStopPlus() => AutoStopMinutes = Math.Min(AutoStopMinutes + 1, MaxAutoStopMinutes);

    [RelayCommand]
    private void AutoStopMinus() => AutoStopMinutes = Math.Max(AutoStopMinutes - 1, 1);

    [RelayCommand]
    private void ChangeTheme(AppTheme theme)
    {
        _themeService.Change(theme);
        OnPropertyChanged(nameof(Theme));
    }

    [RelayCommand]
    private void SaveCurrentAsPreset()
    {
        var preset = new Preset
        {
            Name = $"Preset {Bpm} BPM",
            Bpm = Bpm,
            BeatsPerMeasure = BeatsPerMeasure,
            BeatValue = BeatValue,
            Subdivision = Subdivision
        };
        // Saving replaces the whole file, so never save before the stored presets have been read.
        PresetSaveFailed = !EnsurePresetsLoaded() || !_presetService.SavePresets(SavedPresets.Append(preset));
        if (!PresetSaveFailed)
        {
            SavedPresets.Add(preset);
        }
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
        BeatsPerMeasure = preset.BeatsPerMeasure == 0
            ? 0
            : Math.Clamp(preset.BeatsPerMeasure, MinBeatsPerMeasure, MaxBeatsPerMeasure);
        BeatValue = preset.BeatValue;
        Subdivision = Enum.IsDefined(preset.Subdivision) ? preset.Subdivision : Subdivision.Quarter;
    }

    partial void OnBpmChanged(int value) => UpdateTimerInterval();

    // A new duration counts from now, like enabling auto-stop during playback.
    partial void OnAutoStopMinutesChanged(int value)
    {
        lock (_playbackLock)
        {
            if (IsRunning && IsAutoStopEnabled)
            {
                StartCountdown();
            }
        }
    }

    partial void OnIsTrainerEnabledChanged(bool value)
    {
        if (value)
        {
            return;
        }

        lock (_playbackLock)
        {
            _trainerMeasureEnded = false;
        }
    }

    private bool EnsurePresetsLoaded()
    {
        if (_presetsLoaded)
        {
            return true;
        }

        if (!_presetService.TryLoadPresets(out var presets))
        {
            return false;
        }

        foreach (var preset in presets)
        {
            SavedPresets.Add(preset);
        }

        _presetsLoaded = true;
        return true;
    }

    private void Start()
    {
        AudioFailed = !_output.EnsurePlaying();
        if (AudioFailed)
        {
            return;
        }

        if (IsAutoStopEnabled)
        {
            StartCountdown();
        }

        var runId = ++_runId;
        _currentTick = () =>
        {
            lock (_playbackLock)
            {
                if (runId == _runId)
                {
                    OnTimerTick();
                }
            }
        };
        _timer.Tick += _currentTick;
        IsRunning = true;
        _timer.Start(IntervalMs((int)Subdivision));
    }

    private void Stop()
    {
        _timer.Stop();
        _timer.Tick -= _currentTick;
        _currentTick = null;
        IsRunning = false;

        _sequencer.Reset();
        _trainer.Reset();
        _trainerMeasureEnded = false;
        CurrentBeat = 0;
        CurrentSubdivision = 0;
        IsVisualAccent = false; // so the first accent after a restart pulses again
    }

    // The audio device is the clock, so playback can't continue without it.
    private void OnAudioFailed()
    {
        lock (_playbackLock)
        {
            if (IsRunning)
            {
                Stop();
                AudioFailed = true;
            }
        }
    }

    private void UpdateTimerInterval()
    {
        if (!IsRunning)
        {
            return;
        }
        
        lock (_playbackLock)
        {
            _timer.UpdateInterval(IntervalMs(_sequencer.SubdivisionsPerBeat));
        }
    }

    private double IntervalMs(int subdivisionsPerBeat) => 60000.0 / Bpm / subdivisionsPerBeat;

    // Runs under the playback lock; WPF marshals the property notifications to the UI.
    private void OnTimerTick()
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

        // The timer schedules the next tick after this one returns, so a new tempo set here applies from
        // this tick on. Wait for the downbeat; changing on the last tick would cut the old measure short.
        if (_trainerMeasureEnded && IsTrainerEnabled)
        {
            Bpm = _trainer.CompleteMeasure(Bpm, TrainerTargetBpm, TrainerBpmStep, TrainerMeasureInterval);
        }

        _trainerMeasureEnded = tick.EndsMeasure && IsTrainerEnabled;

        if (tick.IsBeat)
        {
            UpdateTimerInterval(); // the subdivision may have changed since the last beat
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

        if (ShowTimeRemaining())
        {
            return true;
        }

        Stop();
        return false;
    }

    private bool ShowTimeRemaining()
    {
        var remaining = _countdown.Remaining;
        var seconds = (int)remaining.TotalSeconds;
        if (_displayedSeconds != seconds)
        {
            _displayedSeconds = seconds;
            TimeRemainingDisplay = $"{seconds / 60:00}:{seconds % 60:00}";
        }

        return remaining > TimeSpan.Zero;
    }
}
