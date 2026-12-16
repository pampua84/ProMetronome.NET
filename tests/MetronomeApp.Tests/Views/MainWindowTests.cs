using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
        TestApp.Run(app =>
        {
            var viewModel = CreateViewModel();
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

            var subdivisions = Descendants(content).OfType<RadioButton>().ToList();
            Assert.Equal([true, false, false, false], subdivisions.Select(button => button.IsChecked));
            subdivisions[2].IsChecked = true;
            Assert.Equal(Subdivision.Triplet, viewModel.Subdivision);
            viewModel.Subdivision = Subdivision.Sixteenth;
            Assert.Equal([false, false, false, true], subdivisions.Select(button => button.IsChecked));

            // Every colour must exist in both palettes, and changing the theme must reach the window.
            var darkKeys = app.Resources.MergedDictionaries[0].Keys.Cast<string>().Order().ToList();
            app.ApplyTheme(AppTheme.Light);
            Assert.Equal(darkKeys, app.Resources.MergedDictionaries[0].Keys.Cast<string>().Order());
            Assert.Same(app.Resources["BackgroundBrush"], window.Background);
        });
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root) =>
        LogicalTreeHelper.GetChildren(root)
            .OfType<DependencyObject>()
            .SelectMany(child => Descendants(child).Prepend(child));

    [Fact]
    public void Arrow_keys_move_between_subdivisions_during_keyboard_navigation()
    {
        TestApp.Run(_ =>
        {
            var viewModel = CreateViewModel();
            var window = new MainWindow
            {
                DataContext = viewModel,
                Left = -10000, // off-screen, without taking the focus from other programs
                ShowInTaskbar = false,
                ShowActivated = false
            };
            window.Show();
            try
            {
                var subdivisions = Descendants(window).OfType<RadioButton>().ToList();
                var beatValue = Descendants(window).OfType<ComboBox>().ElementAt(1);
                Keyboard.Focus(beatValue);

                Press(window, Key.Tab);
                Assert.Same(subdivisions[0], Keyboard.FocusedElement);

                Press(window, Key.Right);
                Assert.Same(subdivisions[1], Keyboard.FocusedElement);
                Press(window, Key.Left);
                Press(window, Key.Left);
                Assert.Same(subdivisions[3], Keyboard.FocusedElement); // stays in the group
                Assert.Equal(120, viewModel.Bpm);

                Press(window, Key.Space);
                Assert.Equal((Subdivision.Sixteenth, false), (viewModel.Subdivision, viewModel.IsRunning));

                // After a click the arrows belong to the tempo again, even if the button keeps the focus.
                window.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = UIElement.PreviewMouseDownEvent
                });
                Press(window, Key.Right);
                Assert.Same(subdivisions[3], Keyboard.FocusedElement);
                Assert.Equal(121, viewModel.Bpm);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static MainViewModel CreateViewModel() =>
        new(
            new FakeTimer(),
            new FakeAudioService(),
            new FakeAudioOutput(),
            new FakePresetService(new Preset { Name = "Stored" }),
            new FakeThemeService(),
            new FakeTimeProvider());

    // Sends the key through WPF's input system, so routing and focus movement work as for a real key.
    private static void Press(Window window, Key key)
    {
        var source = PresentationSource.FromVisual(window)!;
        foreach (var routedEvent in new[] { Keyboard.PreviewKeyDownEvent, Keyboard.PreviewKeyUpEvent })
        {
            InputManager.Current.ProcessInput(
                new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = routedEvent });
        }
    }
}
