using System.Diagnostics;
using System.IO;
using System.Text.Json;
using MetronomeApp.Models;

namespace MetronomeApp.Services;

/// <summary>Applies the stored theme and saves changes. Storage problems never crash the app.</summary>
public sealed class ThemeService : IThemeService
{
    private readonly string _filePath;
    private readonly Action<AppTheme> _apply;

    public ThemeService(string filePath, Action<AppTheme> apply)
    {
        _filePath = filePath;
        _apply = apply;
        Current = Load();
        _apply(Current);
    }

    public static string DefaultFilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MetronomeApp",
        "settings.json");

    public AppTheme Current { get; private set; }

    public void Change(AppTheme theme)
    {
        if (theme == Current)
        {
            return;
        }

        Current = theme;
        _apply(theme);
        Save();
    }

    private AppTheme Load()
    {
        try
        {
            var theme = JsonSerializer.Deserialize<Settings>(File.ReadAllText(_filePath))?.Theme ?? AppTheme.Dark;
            return Enum.IsDefined(theme) ? theme : AppTheme.Dark;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return AppTheme.Dark; // usually the first start, before there is a file
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_filePath))!);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(new Settings { Theme = Current }));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"Could not save settings: {exception.Message}");
        }
    }
}
