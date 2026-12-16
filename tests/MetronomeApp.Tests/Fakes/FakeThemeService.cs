using MetronomeApp.Models;
using MetronomeApp.Services;

namespace MetronomeApp.Tests.Fakes;

internal sealed class FakeThemeService : IThemeService
{
    public AppTheme Current { get; private set; } = AppTheme.Dark;

    public void Change(AppTheme theme) => Current = theme;
}
