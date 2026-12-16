namespace MetronomeApp.Models;

/// <summary>The click frequencies of one sound. Add a new sound by adding it to <see cref="All"/>.</summary>
public sealed record SoundProfile(string Name, double AccentHz, double BeatHz, double SubdivisionHz)
{
    public static SoundProfile Classic { get; } = new("Classic", 1200, 800, 600);
    public static SoundProfile Woodblock { get; } = new("Woodblock", 900, 600, 450);
    public static SoundProfile Digital { get; } = new("Digital", 2000, 1000, 800);

    public static IReadOnlyList<SoundProfile> All { get; } = [Classic, Woodblock, Digital];

    public double FrequencyFor(ClickType type) => type switch
    {
        ClickType.Accent => AccentHz,
        ClickType.Subdivision => SubdivisionHz,
        _ => BeatHz
    };

    // Shown by the sound picker.
    public override string ToString() => Name;
}
