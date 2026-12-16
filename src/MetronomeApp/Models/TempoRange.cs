namespace MetronomeApp.Models;

/// <summary>The supported tempo range, in beats per minute.</summary>
public static class TempoRange
{
    public const int Minimum = 20;
    public const int Maximum = 240;

    public static int Clamp(int bpm) => Math.Clamp(bpm, Minimum, Maximum);
}
