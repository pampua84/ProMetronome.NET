using System.Windows;
using MetronomeApp.Models;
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
            new ThemeService(ThemeService.DefaultFilePath, ApplyTheme),
            TimeProvider.System);

        new MainWindow { DataContext = viewModel }.Show();
    }

    // Controls.xaml looks every colour up with DynamicResource, so replacing the palette recolours the app.
    public void ApplyTheme(AppTheme theme) =>
        Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/MetronomeApp;component/Resources/{theme}Palette.xaml")
        };

    protected override void OnExit(ExitEventArgs e)
    {
        _output?.Dispose();
        base.OnExit(e);
    }
}
