using System.Windows;
using MetronomeApp.Services;
using MetronomeApp.ViewModels;

namespace MetronomeApp;

/// <summary>Composition root: builds the services and shows the main window.</summary>
public partial class App
{
    private AudioService? _audio;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _audio = new AudioService();
        var viewModel = new MainViewModel(
            new HighPrecisionTimer(),
            _audio,
            new PresetService(PresetService.DefaultFilePath),
            TimeProvider.System);

        new MainWindow { DataContext = viewModel }.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _audio?.Dispose();
        base.OnExit(e);
    }
}
