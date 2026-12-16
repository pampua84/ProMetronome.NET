namespace MetronomeApp.Models;

/// <summary>A saved metronome configuration. The property names are the JSON format on disk.</summary>
public class Preset
{
    public string Name { get; set; } = "New Preset";
    public int Bpm { get; set; }
    public int BeatsPerMeasure { get; set; }
    public int BeatValue { get; set; }
    public Subdivision Subdivision { get; set; }
}
