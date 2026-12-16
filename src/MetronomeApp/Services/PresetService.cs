using System.Diagnostics;
using System.IO;
using System.Text.Json;
using MetronomeApp.Models;

namespace MetronomeApp.Services;

/// <summary>Stores presets in a JSON file. Storage problems never crash the app.</summary>
public sealed class PresetService(string filePath) : IPresetService
{
    public static string DefaultFilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MetronomeApp",
        "presets.json");

    public IReadOnlyList<Preset> LoadPresets()
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return [];
            }

            var presets = JsonSerializer.Deserialize<List<Preset?>>(File.ReadAllText(filePath));
            return presets?.OfType<Preset>().ToList() ?? [];
        }
        catch (JsonException exception)
        {
            Trace.TraceWarning($"Preset file is not valid JSON: {exception.Message}");
            BackUpUnreadableFile();
            return [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"Could not read presets: {exception.Message}");
            return [];
        }
    }

    public void SavePresets(IEnumerable<Preset> presets)
    {
        try
        {
            var folder = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            File.WriteAllText(filePath, JsonSerializer.Serialize(presets));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"Could not save presets: {exception.Message}");
        }
    }

    // The next save overwrites the file, so keep a copy the user can recover from.
    private void BackUpUnreadableFile()
    {
        try
        {
            File.Copy(filePath, filePath + ".bak", overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"Could not back up presets: {exception.Message}");
        }
    }
}
