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

    public bool TryLoadPresets(out IReadOnlyList<Preset> presets)
    {
        presets = [];
        try
        {
            var stored = JsonSerializer.Deserialize<List<Preset?>>(File.ReadAllText(filePath));
            presets = stored?.OfType<Preset>().ToList() ?? [];
            return true;
        }
        catch (FileNotFoundException)
        {
            return true;
        }
        catch (DirectoryNotFoundException)
        {
            return true;
        }
        catch (JsonException exception)
        {
            Trace.TraceWarning($"Preset file is not valid JSON: {exception.Message}");
            return TryBackUpUnreadableFile();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"Could not read presets: {exception.Message}");
            return false;
        }
    }

    public bool SavePresets(IEnumerable<Preset> presets)
    {
        string? temporary = null;
        try
        {
            var destination = Path.GetFullPath(filePath);
            var folder = Path.GetDirectoryName(destination)!;
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, Path.GetRandomFileName());
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                temporary = path;
                JsonSerializer.Serialize(stream, presets);
                stream.Flush(flushToDisk: true);
            }

            File.Move(path, destination, overwrite: true);
            temporary = null;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"Could not save presets: {exception.Message}");
            return false;
        }
        finally
        {
            if (temporary is not null)
            {
                try
                {
                    File.Delete(temporary);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    Trace.TraceWarning($"Could not remove temporary preset file: {exception.Message}");
                }
            }
        }
    }

    // The next save overwrites the file, so keep a copy the user can recover from.
    private bool TryBackUpUnreadableFile()
    {
        try
        {
            File.Copy(filePath, filePath + ".bak", overwrite: true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"Could not back up presets: {exception.Message}");
            return false;
        }
    }
}
