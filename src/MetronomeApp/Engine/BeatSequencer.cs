using MetronomeApp.Models;

namespace MetronomeApp.Engine;

/// <summary>Tracks the position within the measure.</summary>
public sealed class BeatSequencer
{
    private int _nextBeat;
    private int _nextSubdivision;

    /// <summary>The subdivision of the current beat; a change only takes effect when the next beat starts.</summary>
    public int SubdivisionsPerBeat { get; private set; } = 1;

    /// <summary>
    /// Returns the current tick and advances to the following one. With 0 beats per measure there is no time
    /// signature: no beat is accented and each one counts as a measure.
    /// </summary>
    public BeatTick Next(int beatsPerMeasure, int subdivisionsPerBeat)
    {
        var beat = _nextBeat;
        var subdivision = _nextSubdivision;
        var endsMeasure = false;

        // Switching in the middle of a beat would change its length and shift every later beat.
        if (subdivision == 0)
        {
            SubdivisionsPerBeat = subdivisionsPerBeat;
        }

        _nextSubdivision++;
        if (_nextSubdivision >= SubdivisionsPerBeat)
        {
            _nextSubdivision = 0;
            _nextBeat++;
            if (_nextBeat >= beatsPerMeasure)
            {
                _nextBeat = 0;
                endsMeasure = true;
            }
        }

        return new BeatTick(beat, subdivision, endsMeasure, HasTimeSignature: beatsPerMeasure > 0);
    }

    public void Reset()
    {
        _nextBeat = 0;
        _nextSubdivision = 0;
    }
}
