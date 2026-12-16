using System;

namespace MetronomeApp.Models;

public enum Subdivision
{
    Quarter = 1,
    Eighth = 2,
    Triplet = 3,
    Sixteenth = 4
}

public class MetronomeSettings
{
    public int Bpm { get; set; } = 120;
    public int BeatsPerMeasure { get; set; } = 4;
    public int BeatValue { get; set; } = 4; // e.g., 4 for 4/4
    public Subdivision Subdivision { get; set; } = Subdivision.Quarter;
    public string SoundType { get; set; } = "Classic";
    public double Volume { get; set; } = 0.8;
    public double AccentVolume { get; set; } = 1.0;
    public bool UseAccent { get; set; } = true;
}

public class Preset
{
    public string Name { get; set; } = "New Preset";
    public int Bpm { get; set; }
    public int BeatsPerMeasure { get; set; }
    public int BeatValue { get; set; }
    public Subdivision Subdivision { get; set; }
}
