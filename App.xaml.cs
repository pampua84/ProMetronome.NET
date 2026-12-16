using System.Windows;
using MetronomeApp.Services;
using MetronomeApp.ViewModels;

namespace MetronomeApp;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Composition Root
        IMetronomeTimer timer = new HighPrecisionTimer();
        IAudioService audio = new AudioService();
        IPresetService presets = new PresetService();
        
        var viewModel = new MainViewModel(timer, audio, presets);
        
        var mainWindow = new MainWindow();
        mainWindow.DataContext = viewModel;
        mainWindow.Show();
    }
}

