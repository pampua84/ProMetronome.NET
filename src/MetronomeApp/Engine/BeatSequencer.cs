using MetronomeApp.Models;

namespace MetronomeApp.Engine;

/// <summary>Tracks the position within the measure.</summary>
public sealed class BeatSequencer
{
    private int _nextBeat;
    private int _nextSubdivision;

    /// <summary>Returns the current tick and advances to the following one.</summary>
    public BeatTick Next(int beatsPerMeasure, int subdivisionsPerBeat)
    {
        var beat = _nextBeat;
        var subdivision = _nextSubdivision;
        var endsMeasure = false;

        _nextSubdivision++;
        if (_nextSubdivision >= subdivisionsPerBeat)
        {
            _nextSubdivision = 0;
            _nextBeat++;
            if (_nextBeat >= beatsPerMeasure)
            {
                _nextBeat = 0;
                endsMeasure = true;
            }
        }

        return new BeatTick(beat, subdivision, endsMeasure);
    }

    public void Reset()
    {
        _nextBeat = 0;
        _nextSubdivision = 0;
    }
}
