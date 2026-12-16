# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

Windows-only WPF metronome (`MetronomeApp`, .NET 11, `net11.0-windows`, SDK pinned in `global.json`). Uses NAudio for audio and CommunityToolkit.Mvvm for MVVM source generators. No tests, no git repo, no README.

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
- **Timer thread drives everything.** `HighPrecisionTimer` runs a dedicated highest-priority thread (Sleep(1) plus spin-wait) and raises `Tick` once per *subdivision*. Its `(beat, subdivision)` event args are **ignored**: `MainViewModel.OnTimerTick` tracks its own `_currentBeat`/`_currentSubdivision` counters and advances them after each tick. The interval is `60000 / Bpm / (int)Subdivision`.
- `OnTimerTick` runs on the timer thread, not the UI thread. It sets observable properties directly (relying on WPF marshalling property-change notifications for bindings), plays the click, handles the auto-stop countdown, and calls `HandleTrainerStep` at each measure end (tempo trainer changes `Bpm`, which updates the timer interval live via `UpdateInterval`).
- Starting playback resets nothing in the timer's beat state; stopping zeroes the ViewModel's counters.
- `AudioService` synthesizes clicks (sine bursts via `SignalGenerator`) into a single always-playing `MixingSampleProvider` on a `WaveOutEvent`. Sound "types" only change the three frequencies (accent/beat/subdivision). There are no audio files.
- `PresetService` persists presets as JSON to `%LocalAppData%\MetronomeApp\presets.json`, swallowing all IO/parse errors. `MetronomeSettings` in `Models/MetronomeModels.cs` is currently unused.
- BPM is clamped to 20–240 in the ±/tap commands only; the `Bpm` property itself is not validated.
