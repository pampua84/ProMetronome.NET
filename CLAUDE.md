# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

Windows-only WPF metronome (`MetronomeApp`, .NET 11, `net11.0-windows`, SDK pinned in `global.json`). Uses NAudio for audio and CommunityToolkit.Mvvm for MVVM source generators. No tests, no README.

## Commands

```
dotnet build MetronomeApp.csproj
dotnet run --project MetronomeApp.csproj
```

There is no test project or linter configured. The project is normally developed in JetBrains Rider (`Metronome.slnx`).

## Architecture

Manual composition root in `App.xaml.cs` (`OnStartup`): builds `HighPrecisionTimer`, `AudioService`, `PresetService`, injects them into `MainViewModel`, and sets it as `MainWindow.DataContext`. There is no `StartupUri` or DI container. `MainWindow.xaml.cs` has no logic; all behavior is in bindings (`MainWindow.xaml`, styles in `Resources/DarkTheme.xaml`, enum binding helper in `EnumBindingSourceExtension.cs`).

Services are behind interfaces (`IMetronomeTimer`, `IAudioService`, `IPresetService`) and consumed only by `ViewModels/MainViewModel.cs`.

Key flow and non-obvious points:
- **Timer thread drives everything.** `HighPrecisionTimer` runs a dedicated highest-priority thread (Sleep(1) plus spin-wait) and raises `Tick` once per *subdivision*. Its `(beat, subdivision)` event args are **ignored**: `MainViewModel.OnTimerTick` tracks its own `_nextBeat`/`_nextSubdivision` counters and advances them after each tick. The interval is `60000 / Bpm / (int)Subdivision`.
- `OnTimerTick` runs on the timer thread, not the UI thread. It sets observable properties directly (relying on WPF marshalling property-change notifications for bindings), plays the click, handles the auto-stop countdown, and calls `HandleTrainerStep` at each measure end (tempo trainer changes `Bpm`, which updates the timer interval live via `UpdateInterval`).
- `_nextBeat`/`_nextSubdivision` hold the position of the upcoming tick; `CurrentBeat`/`CurrentSubdivision` are the observable position of the last one. Don't advance the `[ObservableProperty]` backing fields directly: that skips change notifications.
- The beat indicator in `MainWindow.xaml` is driven by `IsVisualAccent` (first beat of the measure) and `BeatPulseToggle` (flips on every other beat; the view animates on both edges). The animations need `FillBehavior="Stop"`, otherwise a finished beat pulse holds the colour and masks the accent.
- Stopping zeroes the beat/subdivision counters but not the trainer's `_measureCounter`. `HighPrecisionTimer.Stop()` only clears a flag and doesn't join the thread, so a tick may still be in flight after it returns.
- `BeatValue` (the time signature's denominator) is only displayed and stored in presets; it doesn't affect timing.
- `AudioService` synthesizes clicks (sine bursts via `SignalGenerator`) into a single always-playing `MixingSampleProvider` on a `WaveOutEvent`. Sound "types" only change the three frequencies (accent/beat/subdivision). There are no audio files.
- `PresetService` persists presets as JSON to `%LocalAppData%\MetronomeApp\presets.json`, swallowing all IO/parse errors. `MetronomeSettings` in `Models/MetronomeModels.cs` is currently unused.
- BPM is limited to 20–240 by the ±/tap commands and the slider range; the `Bpm` property itself is not validated, so values from presets pass through unchecked.
