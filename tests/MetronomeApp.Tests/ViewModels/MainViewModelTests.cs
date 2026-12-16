using MetronomeApp.Models;
using MetronomeApp.Services;
using MetronomeApp.Tests.Fakes;
using MetronomeApp.ViewModels;

namespace MetronomeApp.Tests.ViewModels;

public class MainViewModelTests
{
    private readonly FakeTimer _timer = new();
    private readonly FakeAudioService _audio = new();
    private readonly FakeAudioOutput _output = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakePresetService _presets = new();
    private readonly FakeThemeService _theme = new();

    private MainViewModel CreateViewModel(FakePresetService? presets = null) =>
        new(_timer, _audio, _output, presets ?? _presets, _theme, _time);

    private MainViewModel CreateRunningViewModel()
    {
        var viewModel = CreateViewModel();
        viewModel.ToggleStartStopCommand.Execute(null);
        return viewModel;
    }

    [Fact]
    public void Toggle_starts_and_stops_the_timer()
    {
        var viewModel = CreateRunningViewModel();

        Assert.True(viewModel.IsRunning);
        Assert.True(_timer.IsRunning);
        Assert.Equal(500, _timer.IntervalMs);

        viewModel.ToggleStartStopCommand.Execute(null);

        Assert.False(viewModel.IsRunning);
        Assert.False(_timer.IsRunning);
    }

    [Fact]
    public void Tempo_changes_apply_at_once_and_subdivision_changes_on_the_next_beat()
    {
        var viewModel = CreateRunningViewModel();
        _timer.Fire();

        viewModel.Bpm = 60;
        Assert.Equal(1000, _timer.IntervalMs);

        viewModel.Subdivision = Subdivision.Sixteenth;
        Assert.Equal(1000, _timer.IntervalMs);
        _timer.Fire();
        Assert.Equal(250, _timer.IntervalMs);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(300)]
    [InlineData(600)]
    [InlineData(900)]
    public void Changing_the_subdivision_mid_beat_keeps_the_pulse(int changeAtMs)
    {
        var clicks = RecordClicks(
            2500,
            viewModel => (viewModel.Bpm, viewModel.Subdivision) = (60, Subdivision.Sixteenth),
            changeAtMs,
            viewModel => viewModel.Subdivision = Subdivision.Quarter);

        Assert.Equal(
            [
                (0, ClickType.Accent), (11025, ClickType.Subdivision), (22050, ClickType.Subdivision),
                (33075, ClickType.Subdivision), (44100, ClickType.Beat), (88200, ClickType.Beat)
            ],
            clicks);
    }

    [Theory]
    [InlineData(Subdivision.Triplet, Subdivision.Sixteenth)]
    [InlineData(Subdivision.Sixteenth, Subdivision.Triplet)]
    [InlineData(Subdivision.Quarter, Subdivision.Triplet)]
    public void Beats_stay_on_the_exact_frame_at_an_uneven_tempo(Subdivision before, Subdivision after)
    {
        var clicks = RecordClicks(
            3000,
            viewModel => (viewModel.Bpm, viewModel.Subdivision) = (97, before),
            300,
            viewModel => viewModel.Subdivision = after);

        Assert.Equal(
            Enumerable.Range(0, 5).Select(beat => BeatFrame(beat, 97)),
            clicks.Where(click => click.Type != ClickType.Subdivision).Select(click => click.Frame));
    }

    [Fact]
    public void Trainer_keeps_the_old_tempo_until_the_downbeat()
    {
        var clicks = RecordClicks(3700, viewModel =>
        {
            viewModel.Bpm = 97;
            viewModel.IsTrainerEnabled = true;
            viewModel.TrainerBpmStep = 10;
            viewModel.TrainerMeasureInterval = 1;
        });

        Assert.Equal(
            [
                0, BeatFrame(1, 97), BeatFrame(2, 97), BeatFrame(3, 97), BeatFrame(4, 97),
                (int)Math.Round(4 * FramesPerBeat(97) + FramesPerBeat(107)),
                (int)Math.Round(4 * FramesPerBeat(97) + 2 * FramesPerBeat(107))
            ],
            clicks.Select(click => click.Frame));
    }

    private static double FramesPerBeat(int bpm) => 44100 * 60.0 / bpm;

    private static int BeatFrame(int beat, int bpm) => (int)Math.Round(beat * FramesPerBeat(bpm));

    // Plays through the real timer one frame at a time and returns the exact frame where each click starts.
    private List<(int Frame, ClickType Type)> RecordClicks(
        int durationMs,
        Action<MainViewModel> setUp,
        int changeAtMs = 0,
        Action<MainViewModel>? change = null)
    {
        var timer = new HighPrecisionTimer();
        var reader = new AudioService(timer);
        var viewModel = new MainViewModel(timer, _audio, _output, _presets, _theme, _time);
        setUp(viewModel);
        viewModel.ToggleStartStopCommand.Execute(null);

        var clicks = new List<(int, ClickType)>();
        var stereoFrame = new float[2];
        for (var frame = 0; frame < durationMs * 441 / 10; frame++)
        {
            if (frame == changeAtMs * 441 / 10)
            {
                change?.Invoke(viewModel);
            }

            reader.Read(stereoFrame);
            if (_audio.Clicks.Count > clicks.Count)
            {
                clicks.Add((frame, _audio.Clicks[^1].Type));
            }
        }

        return clicks;
    }

    [Fact]
    public void Ticks_play_the_selected_sound_with_accent_and_subdivisions()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.BeatsPerMeasure = 2;
        viewModel.Subdivision = Subdivision.Eighth;
        viewModel.SelectedSound = SoundProfile.Digital;
        viewModel.Volume = 0.25;

        _timer.Fire(5);

        Assert.Equal(
            [ClickType.Accent, ClickType.Subdivision, ClickType.Beat, ClickType.Subdivision, ClickType.Accent],
            _audio.ClickTypes);
        Assert.All(_audio.Clicks, click => Assert.Equal((SoundProfile.Digital, 0.25), (click.Sound, click.Volume)));
    }

    [Fact]
    public void Ticks_drive_the_beat_indicator()
    {
        var viewModel = CreateRunningViewModel();

        _timer.Fire();
        Assert.Equal((0, true, false), (viewModel.CurrentBeat, viewModel.IsVisualAccent, viewModel.BeatPulseToggle));

        _timer.Fire();
        Assert.Equal((1, false, true), (viewModel.CurrentBeat, viewModel.IsVisualAccent, viewModel.BeatPulseToggle));
    }

    [Fact]
    public void Restart_begins_again_from_the_first_beat()
    {
        var viewModel = CreateRunningViewModel();
        _timer.Fire(2);

        viewModel.ToggleStartStopCommand.Execute(null);
        viewModel.ToggleStartStopCommand.Execute(null);
        _timer.Fire();

        Assert.Equal(ClickType.Accent, _audio.ClickTypes.Last());
    }

    [Fact]
    public void A_tick_captured_before_restart_cannot_advance_the_new_measure()
    {
        var viewModel = CreateRunningViewModel();
        var delayed = _timer.CaptureTick();
        viewModel.ToggleStartStopCommand.Execute(null);
        viewModel.ToggleStartStopCommand.Execute(null);

        delayed();
        _timer.Fire();

        Assert.Equal(ClickType.Accent, Assert.Single(_audio.ClickTypes));
    }

    [Fact]
    public void A_late_tick_after_stop_is_ignored()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.ToggleStartStopCommand.Execute(null);

        _timer.Fire();

        Assert.Empty(_audio.Clicks);
    }

    [Fact]
    public void Trainer_raises_the_tempo_on_the_downbeat_after_a_measure()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.IsTrainerEnabled = true;
        viewModel.TrainerMeasureInterval = 1;

        _timer.Fire(4);
        Assert.Equal(120, viewModel.Bpm);

        _timer.Fire();
        Assert.Equal(125, viewModel.Bpm);
        Assert.Equal(480, _timer.IntervalMs);
    }

    [Fact]
    public void Trainer_ignores_a_measure_that_ended_before_it_was_enabled()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.TrainerMeasureInterval = 1;
        _timer.Fire(4);

        viewModel.IsTrainerEnabled = true;
        _timer.Fire(4);
        Assert.Equal(120, viewModel.Bpm);

        _timer.Fire();
        Assert.Equal(125, viewModel.Bpm);
    }

    [Fact]
    public void Disabling_the_trainer_discards_a_pending_tempo_change()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.IsTrainerEnabled = true;
        viewModel.TrainerMeasureInterval = 1;
        _timer.Fire(4);

        viewModel.IsTrainerEnabled = false;
        viewModel.IsTrainerEnabled = true;
        _timer.Fire();

        Assert.Equal(120, viewModel.Bpm);
    }

    [Fact]
    public void Stop_resets_the_trainer_measure_count()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.IsTrainerEnabled = true;
        viewModel.TrainerMeasureInterval = 2;
        _timer.Fire(5); // one finished measure and the next downbeat

        viewModel.ToggleStartStopCommand.Execute(null);
        viewModel.ToggleStartStopCommand.Execute(null);
        _timer.Fire(5);

        Assert.Equal(120, viewModel.Bpm);
    }

    [Fact]
    public void Auto_stop_stops_when_time_runs_out()
    {
        var viewModel = CreateViewModel();
        viewModel.IsAutoStopEnabled = true;
        viewModel.AutoStopMinutes = 1;
        viewModel.ToggleStartStopCommand.Execute(null);

        _time.Advance(TimeSpan.FromSeconds(30));
        _timer.Fire();
        Assert.Equal("00:30", viewModel.TimeRemainingDisplay);

        _time.Advance(TimeSpan.FromSeconds(30));
        _timer.Fire();

        Assert.False(viewModel.IsRunning);
        Assert.False(_timer.IsRunning);
        Assert.Equal("00:00", viewModel.TimeRemainingDisplay);
        Assert.Single(_audio.Clicks);
    }

    [Fact]
    public void Enabling_auto_stop_while_running_starts_the_countdown()
    {
        var viewModel = CreateRunningViewModel();
        _time.Advance(TimeSpan.FromHours(1));

        viewModel.IsAutoStopEnabled = true;
        var reads = _time.TimestampReads;
        _timer.Fire();

        Assert.Equal(reads + 1, _time.TimestampReads);
        Assert.True(viewModel.IsRunning);
        Assert.Equal("05:00", viewModel.TimeRemainingDisplay);
    }

    [Fact]
    public void Changing_the_duration_while_running_restarts_the_countdown()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.IsAutoStopEnabled = true;
        _time.Advance(TimeSpan.FromMinutes(4));

        viewModel.AutoStopPlusCommand.Execute(null);
        Assert.Equal("06:00", viewModel.TimeRemainingDisplay);

        _time.Advance(TimeSpan.FromMinutes(5));
        _timer.Fire();
        Assert.True(viewModel.IsRunning);
    }

    [Theory]
    [InlineData(1, 2, 1)]
    [InlineData(999, 999, 998)]
    public void Auto_stop_buttons_stay_within_range(int start, int afterPlus, int afterMinus)
    {
        var viewModel = CreateViewModel();

        viewModel.AutoStopMinutes = start;
        viewModel.AutoStopPlusCommand.Execute(null);
        Assert.Equal(afterPlus, viewModel.AutoStopMinutes);

        viewModel.AutoStopMinutes = start;
        viewModel.AutoStopMinusCommand.Execute(null);
        Assert.Equal(afterMinus, viewModel.AutoStopMinutes);
    }

    [Fact]
    public void Time_remaining_shows_durations_over_an_hour()
    {
        var viewModel = CreateViewModel();
        viewModel.IsAutoStopEnabled = true;
        viewModel.AutoStopMinutes = 90;

        viewModel.ToggleStartStopCommand.Execute(null);

        Assert.Equal("90:00", viewModel.TimeRemainingDisplay);
    }

    [Theory]
    [InlineData(240, 240, 239)]
    [InlineData(20, 21, 20)]
    public void Plus_and_minus_stay_within_range(int start, int afterPlus, int afterMinus)
    {
        var viewModel = CreateViewModel();

        viewModel.Bpm = start;
        viewModel.BpmPlusCommand.Execute(null);
        Assert.Equal(afterPlus, viewModel.Bpm);

        viewModel.Bpm = start;
        viewModel.BpmMinusCommand.Execute(null);
        Assert.Equal(afterMinus, viewModel.Bpm);
    }

    [Fact]
    public void Tapping_sets_the_tempo()
    {
        var viewModel = CreateViewModel();

        viewModel.TapTempoCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(1));
        viewModel.TapTempoCommand.Execute(null);

        Assert.Equal(60, viewModel.Bpm);
    }

    [Fact]
    public void Stored_presets_are_listed_and_new_ones_are_saved()
    {
        var presets = new FakePresetService(new Preset { Name = "Stored" });
        var viewModel = CreateViewModel(presets);

        viewModel.SaveCurrentAsPresetCommand.Execute(null);

        Assert.Equal(["Stored", "Preset 120 BPM"], viewModel.SavedPresets.Select(preset => preset.Name));
        Assert.Equal(["Stored", "Preset 120 BPM"], presets.Saved.Select(preset => preset.Name));
    }

    [Fact]
    public void Failed_save_is_reported_until_retry_without_adding_duplicates()
    {
        var viewModel = CreateViewModel();
        _presets.FailSave = true;
        viewModel.SaveCurrentAsPresetCommand.Execute(null);
        Assert.True(viewModel.PresetSaveFailed);
        Assert.Empty(viewModel.SavedPresets);

        _presets.FailSave = false;
        viewModel.SaveCurrentAsPresetCommand.Execute(null);
        Assert.False(viewModel.PresetSaveFailed);
        Assert.Single(viewModel.SavedPresets);
    }

    [Fact]
    public void Saving_after_a_failed_load_never_drops_stored_presets()
    {
        var presets = new FakePresetService(new Preset { Name = "Stored" }) { FailLoad = true };
        var viewModel = CreateViewModel(presets);

        viewModel.SaveCurrentAsPresetCommand.Execute(null);
        Assert.True(viewModel.PresetSaveFailed);
        Assert.Empty(presets.Saved);

        presets.FailLoad = false;
        viewModel.SaveCurrentAsPresetCommand.Execute(null);
        Assert.False(viewModel.PresetSaveFailed);
        Assert.Equal(["Stored", "Preset 120 BPM"], presets.Saved.Select(preset => preset.Name));
        Assert.Equal(["Stored", "Preset 120 BPM"], viewModel.SavedPresets.Select(preset => preset.Name));
    }

    [Fact]
    public void Audio_failure_stops_playback_until_the_next_start()
    {
        var viewModel = CreateRunningViewModel();

        _output.Fail();
        Assert.False(viewModel.IsRunning);
        Assert.False(_timer.IsRunning);
        Assert.True(viewModel.AudioFailed);

        viewModel.ToggleStartStopCommand.Execute(null);
        Assert.True(viewModel.IsRunning);
        Assert.False(viewModel.AudioFailed);
    }

    [Fact]
    public void Synchronous_audio_failure_keeps_playback_stopped_and_retry_succeeds()
    {
        var players = new List<FakeWavePlayer>();
        using var output = new AudioOutput(
            new AudioService(new HighPrecisionTimer()),
            () =>
            {
                var player = new FakeWavePlayer { StopDuringPlay = players.Count == 0 };
                players.Add(player);
                return player;
            });
        var viewModel = new MainViewModel(_timer, _audio, output, _presets, _theme, _time);

        viewModel.ToggleStartStopCommand.Execute(null);

        Assert.False(viewModel.IsRunning);
        Assert.False(_timer.IsRunning);
        Assert.True(viewModel.AudioFailed);

        viewModel.ToggleStartStopCommand.Execute(null);

        Assert.True(viewModel.IsRunning);
        Assert.True(_timer.IsRunning);
        Assert.False(viewModel.AudioFailed);
        Assert.Equal(2, players.Count);
        Assert.True(players[0].IsDisposed);
    }

    [Fact]
    public void Start_without_an_audio_device_is_reported()
    {
        _output.IsAvailable = false;

        var viewModel = CreateRunningViewModel();

        Assert.False(viewModel.IsRunning);
        Assert.False(_timer.IsRunning);
        Assert.True(viewModel.AudioFailed);
    }

    [Fact]
    public void Loading_a_preset_applies_it()
    {
        var viewModel = CreateViewModel();

        viewModel.LoadPresetCommand.Execute(
            new Preset { Bpm = 90, BeatsPerMeasure = 3, BeatValue = 8, Subdivision = Subdivision.Triplet });

        Assert.Equal((90, 3, 8, Subdivision.Triplet),
            (viewModel.Bpm, viewModel.BeatsPerMeasure, viewModel.BeatValue, viewModel.Subdivision));
    }

    [Fact]
    public void Loading_a_preset_without_a_time_signature_keeps_it()
    {
        var viewModel = CreateViewModel();

        viewModel.LoadPresetCommand.Execute(new Preset { BeatsPerMeasure = 0 });

        Assert.Equal((0, false), (viewModel.BeatsPerMeasure, viewModel.HasTimeSignature));
    }

    [Fact]
    public void Without_a_time_signature_every_beat_pulses_alike_and_the_trainer_counts_beats()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.BeatsPerMeasure = 0;
        viewModel.IsTrainerEnabled = true;
        viewModel.TrainerMeasureInterval = 2;

        _timer.Fire(2);
        Assert.Equal(120, viewModel.Bpm);
        Assert.Equal((false, false), (viewModel.IsVisualAccent, viewModel.BeatPulseToggle)); // toggled twice

        _timer.Fire();
        Assert.Equal(125, viewModel.Bpm);
        Assert.All(_audio.ClickTypes, type => Assert.Equal(ClickType.Beat, type));
    }

    [Fact]
    public void Adding_a_time_signature_makes_the_trainer_count_measures_from_zero()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.BeatsPerMeasure = 0;
        viewModel.IsTrainerEnabled = true;
        viewModel.TrainerMeasureInterval = 4;
        _timer.Fire(4); // the fourth beat would raise the tempo on the next click

        viewModel.BeatsPerMeasure = 4;
        _timer.Fire(16);
        Assert.Equal(120, viewModel.Bpm);

        _timer.Fire();
        Assert.Equal(125, viewModel.Bpm);
    }

    [Fact]
    public void Removing_the_time_signature_makes_the_trainer_count_beats_from_zero()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.IsTrainerEnabled = true;
        viewModel.TrainerMeasureInterval = 2;
        _timer.Fire(8); // the second measure would raise the tempo on the next click

        viewModel.BeatsPerMeasure = 0;
        _timer.Fire(2);
        Assert.Equal(120, viewModel.Bpm);

        _timer.Fire();
        Assert.Equal(125, viewModel.Bpm);
    }

    [Fact]
    public void Switching_between_time_signatures_keeps_the_trainer_count()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.IsTrainerEnabled = true;
        viewModel.TrainerMeasureInterval = 1;
        _timer.Fire(4);

        viewModel.BeatsPerMeasure = 3;
        _timer.Fire();

        Assert.Equal(125, viewModel.Bpm);
    }

    [Fact]
    public void Changing_the_theme_updates_the_view()
    {
        var viewModel = CreateViewModel();
        var changes = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        viewModel.ChangeThemeCommand.Execute(AppTheme.Light);

        Assert.Equal(AppTheme.Light, viewModel.Theme);
        Assert.Equal([nameof(MainViewModel.Theme)], changes);
    }

    [Fact]
    public void Loading_an_invalid_preset_keeps_values_in_range()
    {
        var viewModel = CreateViewModel();

        viewModel.LoadPresetCommand.Execute(new Preset { Bpm = 0, BeatsPerMeasure = 1, Subdivision = 0 });

        Assert.Equal((20, 2, Subdivision.Quarter),
            (viewModel.Bpm, viewModel.BeatsPerMeasure, viewModel.Subdivision));
    }

    [Fact]
    public void Saved_presets_are_public_so_the_view_can_bind_to_them()
    {
        Assert.NotNull(typeof(MainViewModel).GetProperty(nameof(MainViewModel.SavedPresets)));
    }
}
