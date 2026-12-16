using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MetronomeApp.Markup;

/// <summary>Switches the system-drawn title bar of a window between light and dark.</summary>
public static class TitleBar
{
    private const int UseImmersiveDarkMode = 20; // DWMWA_USE_IMMERSIVE_DARK_MODE

    public static readonly DependencyProperty IsDarkProperty = DependencyProperty.RegisterAttached(
        "IsDark", typeof(bool), typeof(TitleBar), new PropertyMetadata(false, OnIsDarkChanged));

    public static bool GetIsDark(Window window) => (bool)window.GetValue(IsDarkProperty);

    public static void SetIsDark(Window window, bool value) => window.SetValue(IsDarkProperty, value);

    private static void OnIsDarkChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var window = (Window)sender;
        window.SourceInitialized -= OnSourceInitialized;
        window.SourceInitialized += OnSourceInitialized;
        Apply(window);
    }

    private static void OnSourceInitialized(object? sender, EventArgs e) => Apply((Window)sender!);

    private static void Apply(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return; // not shown yet; OnSourceInitialized applies it
        }

        var isDark = GetIsDark(window) ? 1 : 0;
        _ = DwmSetWindowAttribute(handle, UseImmersiveDarkMode, ref isDark, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
