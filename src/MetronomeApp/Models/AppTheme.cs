using System.Text.Json.Serialization;

namespace MetronomeApp.Models;

/// <summary>The colour theme. The names are stored in the settings file.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AppTheme>))]
public enum AppTheme
{
    Dark,
    Light
}
