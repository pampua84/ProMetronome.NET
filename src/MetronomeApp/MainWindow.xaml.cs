using System.Windows.Controls;
using System.Windows.Input;
using MetronomeApp.ViewModels;

namespace MetronomeApp;

/// <summary>Only turns keys and the mouse wheel into view model calls; everything else is bound in XAML.</summary>
public partial class MainWindow
{
    private int _wheelDelta;
    private bool _usesKeyboardNavigation;

    public MainWindow()
    {
        InitializeComponent();
        PreviewMouseDown += (_, _) => _usesKeyboardNavigation = false;
        PreviewKeyDown += OnPreviewKeyDown;
        KeyDown += OnKeyDown;
    }

    // An open menu or drop-down list keeps its own keys and wheel.
    private static bool IsPopupOpen =>
        Keyboard.FocusedElement is MenuItem or ComboBoxItem or ComboBox { IsDropDownOpen: true };

    // A clicked control keeps the focus and would swallow Space and the arrows. Shortcuts go first
    // until the user moves with Tab; then the focused control gets its keys before they do.
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Tab)
        {
            _usesKeyboardNavigation = true;
        }
        else if (!_usesKeyboardNavigation)
        {
            HandleShortcut(e);
        }
    }

    // Only reached during keyboard navigation, by keys the focused control didn't use.
    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        // WPF moves between the subdivision choices after this event, unless it is handled here.
        var movesBetweenChoices = e.OriginalSource is RadioButton && e.Key is (Key.Left or Key.Right or Key.Up or Key.Down);
        if (!movesBetweenChoices)
        {
            HandleShortcut(e);
        }
    }

    private void HandleShortcut(KeyEventArgs e)
    {
        var modifiers = Keyboard.Modifiers;
        if (IsPopupOpen || DataContext is not MainViewModel viewModel || (modifiers & ~ModifierKeys.Shift) != 0)
        {
            return;
        }

        var step = modifiers == ModifierKeys.Shift ? 5 : 1;
        switch (e.Key)
        {
            case Key.Up or Key.Right:
                viewModel.NudgeBpm(step);
                break;
            case Key.Down or Key.Left:
                viewModel.NudgeBpm(-step);
                break;
            // Holding the key down must not toggle over and over or count as taps.
            case Key.Space:
                if (!e.IsRepeat)
                {
                    viewModel.ToggleStartStopCommand.Execute(null);
                }

                break;
            case Key.T:
                if (!e.IsRepeat)
                {
                    viewModel.TapTempoCommand.Execute(null);
                }

                break;
            default:
                return;
        }

        e.Handled = true;
    }

    // Touchpads send fractions of a notch, so collect them into whole BPM steps.
    private void OnMainAreaMouseWheel(object sender, MouseWheelEventArgs e)
    {
        _wheelDelta += e.Delta;
        var notches = _wheelDelta / Mouse.MouseWheelDeltaForOneLine;
        _wheelDelta -= notches * Mouse.MouseWheelDeltaForOneLine;
        (DataContext as MainViewModel)?.NudgeBpm(notches);
        e.Handled = true;
    }

    // Scroll even over a focused combo box, which would otherwise change its value.
    private void OnSidebarPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (IsPopupOpen)
        {
            return;
        }

        var viewer = (ScrollViewer)sender;
        viewer.ScrollToVerticalOffset(viewer.VerticalOffset - e.Delta * 48.0 / Mouse.MouseWheelDeltaForOneLine);
        e.Handled = true;
    }
}
