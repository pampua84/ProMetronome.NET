# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

Windows-only WPF metronome (`MetronomeApp`, .NET 11, `net11.0-windows`, SDK pinned in `global.json`). Uses NAudio 3 for audio and CommunityToolkit.Mvvm for MVVM source generators. The app is in `src/MetronomeApp`, the xUnit v3 tests in `tests/MetronomeApp.Tests`. No README.

## Commands

```
dotnet build Metronome.slnx
dotnet run --project src/MetronomeApp
dotnet test
pwsh installer/build.ps1
```

`installer/build.ps1` writes a self-contained, per-user x64 setup file to `artifacts/installer` (needs Inno Setup 7). Raise `Version` in `MetronomeApp.csproj` for each release; never change the `AppId` in `ProMetronome.iss`, or updates install as a second app.

`global.json` opts `dotnet test` into Microsoft.Testing.Platform (required by xUnit v3 on this SDK). There is no linter. The project is normally developed in JetBrains Rider.

## Conventions

One type per file; folders match namespaces. `Models/` is plain data, `Engine/` is timing-independent metronome logic, `Services/` touches threads, audio and disk.

## Architecture

Manual composition root in `App.xaml.cs` (no DI container, no `StartupUri`): builds `HighPrecisionTimer`, `AudioService`, `AudioOutput`, `PresetService` and `ThemeService`, and injects them with `TimeProvider.System` into `MainViewModel`. The app disposes `AudioOutput` on exit. `MainWindow.xaml.cs` only handles keyboard shortcuts and the mouse wheel; everything else is in bindings.

The look, labels and shortcuts follow the Rust version, a separate project that also shares the presets file. The theme menu and the subdivision icons exist only here.

`MainViewModel` coordinates; the logic lives in `Engine/` (`BeatSequencer`, `TempoTrainer`, `AutoStopCountdown`, `TapTempo`). Use the injected `TimeProvider` for anything time-based so tests can control the clock.

Non-obvious points:
- **The audio device drives playback.** `AudioService.Read` advances `HighPrecisionTimer` in frames. It raises `Tick` synchronously at each subdivision so the selected click starts at the correct buffer offset. WPF marshals property-change notifications.
- Without the audio device there is no clock. When it fails, `AudioOutput` raises `Failed`, the view model stops and shows a message, and the next START reopens the device.
- `_playbackLock` serializes ticks, start/stop and auto-stop changes. Each run captures its own tick handler at start; the view model checks the run ID under the lock to reject stale callbacks.
- Tempo and subdivision changes must not move the pulse: `BeatSequencer` applies a new subdivision at the next beat, and the trainer changes `Bpm` on the downbeat after a finished measure.
- The beat indicator is driven by `IsVisualAccent` and `BeatPulseToggle` (flips on every other beat; the view animates on both edges). Each pulse fades its own overlay circle, so the colours can follow the theme.
- Themes: `App.ApplyTheme` replaces the first merged dictionary with `Resources/DarkPalette.xaml` or `LightPalette.xaml`. Both need the same keys, and colours must be used through `DynamicResource`. Don't add an app-wide `TextBlock` style: it would override the text colour inside buttons and lists.
- `BeatsPerMeasure == 0` means no time signature ("None"): no accent, and every beat counts as a measure for the trainer.
- XAML errors only appear at load time; `MainWindowTests` loads the real window to catch them. `x:Static` int values don't convert to `double` properties, hence the `{Binding Source={x:Static ...}}` on the slider limits.
- `BeatValue` (the time signature's denominator) is only displayed and stored in presets; it doesn't affect timing.
- Sounds are synthesized sine bursts; a `SoundProfile` is just three frequencies. There are no audio files.
- `ThemeService` stores the theme in `settings.json`, next to the presets.
- `PresetService` stores JSON at `%LocalAppData%\MetronomeApp\presets.json`. The `Preset` property names are the file format. An unparsable file is copied to `presets.json.bak`. Saving replaces the whole file, so the view model won't save until a load has succeeded.
- The tempo range is `TempoRange` (20–240). The `Bpm` property itself is not validated; `LoadPreset` clamps file values.
