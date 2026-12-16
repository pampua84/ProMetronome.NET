namespace MetronomeApp.Models;

/// <summary>One subdivision tick within a measure. Positions are zero-based.</summary>
public readonly record struct BeatTick(int Beat, int Subdivision, bool EndsMeasure)
{
    public bool IsBeat => Subdivision == 0;

    public bool IsAccent => IsBeat && Beat == 0;

    public ClickType ClickType => (IsAccent, IsBeat) switch
    {
        (true, _) => ClickType.Accent,
        (_, true) => ClickType.Beat,
        _ => ClickType.Subdivision
    };
}