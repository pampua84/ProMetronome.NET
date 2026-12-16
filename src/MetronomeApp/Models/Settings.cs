namespace MetronomeApp.Models;

/// <summary>Choices remembered between runs. The property names are the JSON format on disk.</summary>
public class Settings
{
    public AppTheme Theme { get; set; } = AppTheme.Dark;
}
