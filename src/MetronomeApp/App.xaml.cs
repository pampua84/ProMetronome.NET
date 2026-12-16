using System.Windows;
using MetronomeApp.Services;
using MetronomeApp.ViewModels;
using NAudio.Wave;

namespace MetronomeApp;

/// <summary>Composition root: builds the services and shows the main window.</summary>
public partial class App
{
    private AudioOutput? _output;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var timer = new HighPrecisionTimer();
        var audio = new AudioService(timer);
        _output = new AudioOutput(audio, () => new WaveOut { BufferMilliseconds = 30, NumberOfBuffers = 2 });
        _output.EnsurePlaying(); // open early so START responds at once; START reports a failure

        var viewModel = new MainViewModel(
            timer,
            audio,
            _output,
            new PresetService(PresetService.DefaultFilePath),
            TimeProvider.System);

        new MainWindow { DataContext = viewModel }.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _output?.Dispose();
        base.OnExit(e);
    }
}
