# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

Windows-only WPF metronome (`MetronomeApp`, .NET 11, `net11.0-windows`, SDK pinned in `global.json`). Uses NAudio 3 for audio and CommunityToolkit.Mvvm for MVVM source generators. The app is in `src/MetronomeApp`, the xUnit v3 tests in `tests/MetronomeApp.Tests`. No README.

## Commands

```
dotnet build Metronome.slnx
dotnet run --project src/MetronomeApp
dotnet test
```

`global.json` opts `dotnet test` into Microsoft.Testing.Platform (required by xUnit v3 on this SDK). There is no linter. The project is normally developed in JetBrains Rider.

## Conventions

One type per file; folders match namespaces. `Models/` is plain data, `Engine/` is timing-independent metronome logic, `Services/` touches threads, audio and disk.

## Architecture

Manual composition root in `App.xaml.cs` (no DI container, no `StartupUri`): builds `HighPrecisionTimer`, `AudioService` (disposed on exit) and `PresetService`, and injects them with `TimeProvider.System` into `MainViewModel`. `MainWindow.xaml.cs` has no logic; behavior is in bindings.

`MainViewModel` coordinates; the logic lives in `Engine/` (`BeatSequencer`, `TempoTrainer`, `AutoStopCountdown`, `TapTempo`). Use the injected `TimeProvider` for anything time-based so tests can control the clock.

Non-obvious points:
- **Timer thread drives everything.** `HighPrecisionTimer` raises `Tick` once per *subdivision* on its own thread. `MainViewModel.OnTimerTick` sets observable properties there, relying on WPF marshalling property-change notifications.
- `_playbackLock` keeps a tick from interleaving with start/stop. `Stop()` doesn't join the timer thread, so a late tick can arrive; the `IsRunning` check drops it. Each timer run has its own cancellation token so a restart can't revive the old thread.
- The beat indicator is driven by `IsVisualAccent` and `BeatPulseToggle` (flips on every other beat; the view animates on both edges). The animations need `FillBehavior="Stop"`, otherwise a finished beat pulse holds the colour and masks the accent.
- XAML errors only appear at load time; `MainWindowTests` loads the real window to catch them. `x:Static` int values don't convert to `double` properties, hence the `{Binding Source={x:Static ...}}` on the slider limits.
- `BeatValue` (the time signature's denominator) is only displayed and stored in presets; it doesn't affect timing.
- Sounds are synthesized sine bursts; a `SoundProfile` is just three frequencies. There are no audio files.
- `PresetService` stores JSON at `%LocalAppData%\MetronomeApp\presets.json`. The `Preset` property names are the file format. An unparsable file is copied to `presets.json.bak`.
- The tempo range is `TempoRange` (20–240). The `Bpm` property itself is not validated; `LoadPreset` clamps file values.
