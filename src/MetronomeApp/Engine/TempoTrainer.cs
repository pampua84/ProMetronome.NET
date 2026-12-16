namespace MetronomeApp.Engine;

/// <summary>Moves the tempo towards a target every few measures.</summary>
public sealed class TempoTrainer
{
    private int _measureCount;

    /// <summary>Counts a finished measure and returns the tempo to use from now on.</summary>
    public int CompleteMeasure(int bpm, int targetBpm, int bpmStep, int measureInterval)
    {
        _measureCount++;
        if (_measureCount < measureInterval)
        {
            return bpm;
        }

        _measureCount = 0;
        return bpm < targetBpm
            ? Math.Min(targetBpm, bpm + bpmStep)
            : Math.Max(targetBpm, bpm - bpmStep);
    }

    public void Reset() => _measureCount = 0;
}
