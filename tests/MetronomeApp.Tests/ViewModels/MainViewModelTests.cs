using MetronomeApp.Models;
using MetronomeApp.Tests.Fakes;
using MetronomeApp.ViewModels;

namespace MetronomeApp.Tests.ViewModels;

public class MainViewModelTests
{
    private readonly FakeTimer _timer = new();
    private readonly FakeAudioService _audio = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakePresetService _presets = new();

    private MainViewModel CreateViewModel(FakePresetService? presets = null) =>
        new(_timer, _audio, presets ?? _presets, _time);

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
    public void Tempo_and_subdivision_changes_update_a_running_timer()
    {
        var viewModel = CreateRunningViewModel();

        viewModel.Bpm = 60;
        Assert.Equal(1000, _timer.IntervalMs);

        viewModel.Subdivision = Subdivision.Sixteenth;
        Assert.Equal(250, _timer.IntervalMs);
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
    public void A_late_tick_after_stop_is_ignored()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.ToggleStartStopCommand.Execute(null);

        _timer.Fire();

        Assert.Empty(_audio.Clicks);
    }

    [Fact]
    public void Trainer_raises_the_tempo_at_the_end_of_a_measure()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.IsTrainerEnabled = true;
        viewModel.TrainerMeasureInterval = 1;

        _timer.Fire(3);
        Assert.Equal(120, viewModel.Bpm);

        _timer.Fire();
        Assert.Equal(125, viewModel.Bpm);
        Assert.Equal(480, _timer.IntervalMs);
    }

    [Fact]
    public void Stop_resets_the_trainer_measure_count()
    {
        var viewModel = CreateRunningViewModel();
        viewModel.IsTrainerEnabled = true;
        viewModel.TrainerMeasureInterval = 2;
        _timer.Fire(4);

        viewModel.ToggleStartStopCommand.Execute(null);
        viewModel.ToggleStartStopCommand.Execute(null);
        _timer.Fire(4);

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
        _timer.Fire();

        Assert.True(viewModel.IsRunning);
        Assert.Equal("05:00", viewModel.TimeRemainingDisplay);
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
    public void Loading_a_preset_applies_it()
    {
        var viewModel = CreateViewModel();

        viewModel.LoadPresetCommand.Execute(
            new Preset { Bpm = 90, BeatsPerMeasure = 3, BeatValue = 8, Subdivision = Subdivision.Triplet });

        Assert.Equal((90, 3, 8, Subdivision.Triplet),
            (viewModel.Bpm, viewModel.BeatsPerMeasure, viewModel.BeatValue, viewModel.Subdivision));
    }

    [Fact]
    public void Loading_an_invalid_preset_keeps_values_in_range()
    {
        var viewModel = CreateViewModel();

        viewModel.LoadPresetCommand.Execute(new Preset { Bpm = 0, BeatsPerMeasure = 0, Subdivision = 0 });

        Assert.Equal((20, 2, Subdivision.Quarter),
            (viewModel.Bpm, viewModel.BeatsPerMeasure, viewModel.Subdivision));
    }

    [Fact]
    public void Saved_presets_are_public_so_the_view_can_bind_to_them()
    {
        Assert.NotNull(typeof(MainViewModel).GetProperty(nameof(MainViewModel.SavedPresets)));
    }
}
