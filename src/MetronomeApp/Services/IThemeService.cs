using MetronomeApp.Models;

namespace MetronomeApp.Services;

public interface IThemeService
{
    AppTheme Current { get; }

    /// <summary>Shows the theme and remembers it for the next start.</summary>
    void Change(AppTheme theme);
}
