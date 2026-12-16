using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using MetronomeApp.Models;
using MetronomeApp.Tests.Fakes;
using MetronomeApp.ViewModels;

namespace MetronomeApp.Tests.Views;

public class MainWindowTests
{
    // XAML errors only show up when the window is loaded, so the build can't catch them.
    [Fact]
    public void Window_loads_and_binds_to_the_view_model()
    {
        RunOnStaThread(() =>
        {
            var app = new App();
            app.InitializeComponent();

            var viewModel = new MainViewModel(
                new FakeTimer(),
                new FakeAudioService(),
                new FakeAudioOutput(),
                new FakePresetService(new Preset { Name = "Stored" }),
                new FakeTimeProvider());
            var window = new MainWindow { DataContext = viewModel };
            var content = (FrameworkElement)window.Content;
            content.Measure(new Size(850, 650));
            content.Arrange(new Rect(0, 0, 850, 650));
            content.UpdateLayout();

            var sliders = Descendants(content).OfType<Slider>().ToList();
            Assert.Equal((20, 240, 120), (sliders[0].Minimum, sliders[0].Maximum, sliders[0].Value));
            Assert.Equal(160, sliders[^1].Value);

            var volume = sliders.Single(slider => Math.Abs(slider.Maximum - 1.0d) < 1);
            Slider.DecreaseLarge.Execute(null, volume); // what a click on the track does
            Assert.Equal(0.7, viewModel.Volume, 6);

            var presetList = Descendants(content).OfType<ItemsControl>().Single(list => list.GetType() == typeof(ItemsControl));
            Assert.Same(viewModel.SavedPresets, presetList.ItemsSource);

            Assert.Contains(Descendants(content).OfType<ComboBox>(), box => Equals(box.SelectedItem, SoundProfile.Classic));
        });
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root) =>
        LogicalTreeHelper.GetChildren(root)
            .OfType<DependencyObject>()
            .SelectMany(child => Descendants(child).Prepend(child));

    private static void RunOnStaThread(Action action)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        failure?.Throw();
    }
}
