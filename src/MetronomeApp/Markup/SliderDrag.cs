using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace MetronomeApp.Markup;

/// <summary>Lets a press anywhere on a slider's track move the thumb there and keep dragging it.</summary>
public static class SliderDrag
{
    public static readonly DependencyProperty FromTrackProperty = DependencyProperty.RegisterAttached(
        "FromTrack", typeof(bool), typeof(SliderDrag), new PropertyMetadata(false, OnFromTrackChanged));

    public static bool GetFromTrack(Slider slider) => (bool)slider.GetValue(FromTrackProperty);

    public static void SetFromTrack(Slider slider, bool value) => slider.SetValue(FromTrackProperty, value);

    private static void OnFromTrackChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var slider = (Slider)sender;
        MouseButtonEventHandler handler = OnPreviewMouseDown;
        slider.RemoveHandler(UIElement.PreviewMouseLeftButtonDownEvent, handler);
        slider.IsMoveToPointEnabled = (bool)e.NewValue;
        if ((bool)e.NewValue)
        {
            // The slider marks the event handled once it has moved the thumb to the pointer.
            slider.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, handler, handledEventsToo: true);
        }
    }

    private static void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        var slider = (Slider)sender;
        if (slider.Template.FindName("PART_Track", slider) is not Track { Thumb: { IsMouseOver: false } thumb })
        {
            return;
        }

        slider.UpdateLayout(); // the drag starts from the thumb's new position
        thumb.RaiseEvent(new MouseButtonEventArgs(e.MouseDevice, e.Timestamp, MouseButton.Left)
        {
            RoutedEvent = UIElement.MouseLeftButtonDownEvent
        });
        e.Handled = true;
    }
}
