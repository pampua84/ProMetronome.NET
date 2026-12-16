namespace MetronomeApp.Models;

/// <summary>A saved metronome configuration. The property names are the JSON format on disk.</summary>
public class Preset
{
    public string Name { get; set; } = "New Preset";
    public int Bpm { get; set; } = 120;

    /// <summary>0 means no time signature.</summary>
    public int BeatsPerMeasure { get; set; } = 4;

    public int BeatValue { get; set; } = 4;
    public Subdivision Subdivision { get; set; } = Subdivision.Quarter;
}
