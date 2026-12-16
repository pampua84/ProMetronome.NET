# Pro Metronome

A metronome for Windows, built with WPF and .NET 11. It keeps steady time, accents the first beat of each measure, and can raise the tempo for you while you practise.

| Dark mode | Light mode |
| --- | --- |
| ![Pro Metronome in dark mode](docs/dark.png) | ![Pro Metronome in light mode](docs/light.png) |

## Purpose

A metronome is only useful if its clicks land exactly on time, and ordinary software timers drift and jitter. Pro Metronome takes its timing from the audio device instead: every click is placed at an exact position in the sound stream, so a busy window can't shift the beat.

Around that it adds the tools of a practice session: tap tempo, subdivisions, a tempo trainer, an auto-stop timer and presets.

## Features

- **Tempo** from 20 to 240 BPM, set by slider, buttons, keyboard, mouse wheel or tapping.
- **Time signatures** with 2 to 8 beats per measure and an accent on the first, or none at all for a plain click.
- **Subdivisions**: quarter notes, eighth notes, triplets and sixteenth notes. A change takes effect on the next beat, so the pulse never jumps.
- **Tempo trainer**: moves the tempo towards a target by 1, 2, 5 or 10 BPM every 1 to 16 measures.
- **Auto-stop timer**: stops the metronome after the number of minutes you choose.
- **Three sounds**: Classic, Woodblock and Digital.
- **Beat indicator** that flashes on every beat, in a different colour on the accent.
- **Presets** that save the tempo, time signature and subdivision.
- **Dark and light mode**, in the View menu.

## Shortcuts

| Input | Action |
| --- | --- |
| `Space` | Start or stop |
| `T` | Tap the tempo |
| `Up` / `Right` | 1 BPM faster |
| `Down` / `Left` | 1 BPM slower |
| `Shift` + arrow | Change by 5 BPM |
| Mouse wheel over the main area | Change by 1 BPM |

After you press `Tab`, the selected control uses these keys first, so you can work the whole window from the keyboard. Click anywhere to go back to the shortcuts.

## Technology

| | |
| --- | --- |
| Language and runtime | C# on .NET 11 |
| User interface | WPF |
| Audio | [NAudio](https://github.com/naudio/NAudio) 3 |
| MVVM | [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) source generators |
| Tests | [xUnit](https://xunit.net) v3 on Microsoft.Testing.Platform |
| Installer | [Inno Setup](https://jrsoftware.org/isinfo.php) 7 |

## Getting started

You need Windows and the [.NET 11 SDK](https://dotnet.microsoft.com/download). From the repository root:

```
dotnet run --project src/MetronomeApp
```

Run the tests with:

```
dotnet test
```

### Building the installer

With PowerShell 7 and Inno Setup 7 installed (`winget install JRSoftware.InnoSetup.7`):

```
pwsh installer/build.ps1
```

This writes `ProMetronomeSetup-<version>.exe` to `artifacts/installer`. The setup file includes .NET and needs no administrator rights. It runs on 64-bit Windows 10 (version 1607 or later) and Windows 11. It isn't signed, so Windows may show a SmartScreen warning.

## How it works

```
src/MetronomeApp
├── Engine        Beat sequence, tempo trainer, tap tempo and countdown
├── Services      Audio output, clock, presets and theme storage
├── ViewModels    Connects the engine and the services to the window
├── Models        Plain data
├── Markup        Helpers for the XAML
└── Resources     Colours, control styles and note icons
tests/MetronomeApp.Tests
installer
```

- **The sound card is the clock.** Whenever the audio device asks for more samples, the app counts the frames and starts each click at the exact frame where it is due. Rounding errors don't add up, because each click time is worked out from the unrounded position.
- **The clicks are generated**, not recorded. Each one is a 50 ms sine tone, and a sound is just three frequencies: accent, beat and subdivision.
- **The logic is separate from the hardware.** The audio and storage services sit behind interfaces and the clock is passed in, so the tests can control time and run without a sound card.

Presets and settings are JSON files in `%LocalAppData%\MetronomeApp`. Uninstalling the app leaves them in place.

## Known limitations

- Presets can't be renamed or deleted in the app.
- The lower number of the time signature is shown and saved, but doesn't change the timing. The tempo always counts beats.

## License

Released under the [MIT License](LICENSE).
