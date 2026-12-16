using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MetronomeApp.Models;

namespace MetronomeApp.Services;

public interface IPresetService
{
    List<Preset> LoadPresets();
    void SavePresets(List<Preset> presets);
}

public class PresetService : IPresetService
{
    private readonly string _filePath;

    public PresetService()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string folder = Path.Combine(appData, "MetronomeApp");
        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, "presets.json");
    }

    public List<Preset> LoadPresets()
    {
        if (!File.Exists(_filePath)) return new List<Preset>();
        try
        {
            string json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<List<Preset>>(json) ?? new List<Preset>();
        }
        catch
        {
            return new List<Preset>();
        }
    }

    public void SavePresets(List<Preset> presets)
    {
        try
        {
            string json = JsonSerializer.Serialize(presets);
            File.WriteAllText(_filePath, json);
        }
        catch { }
    }
}
