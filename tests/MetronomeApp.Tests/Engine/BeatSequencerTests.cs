using MetronomeApp.Engine;
using MetronomeApp.Models;

namespace MetronomeApp.Tests.Engine;

public class BeatSequencerTests
{
    private readonly BeatSequencer _sequencer = new();

    [Fact]
    public void Next_walks_through_subdivisions_then_beats_and_wraps()
    {
        var ticks = Enumerable.Range(0, 5).Select(_ => _sequencer.Next(2, 2)).ToList();

        Assert.Equal(
            [
                new BeatTick(0, 0, false),
                new BeatTick(0, 1, false),
                new BeatTick(1, 0, false),
                new BeatTick(1, 1, true),
                new BeatTick(0, 0, false)
            ],
            ticks);
    }

    [Fact]
    public void Next_recovers_when_the_measure_gets_shorter()
    {
        for (var i = 0; i < 3; i++)
        {
            _sequencer.Next(4, 1);
        }

        var outOfRange = _sequencer.Next(2, 1);

        Assert.True(outOfRange.EndsMeasure);
        Assert.Equal(0, _sequencer.Next(2, 1).Beat);
    }

    [Fact]
    public void A_subdivision_change_waits_for_the_next_beat()
    {
        _sequencer.Next(4, 4);

        var ticks = Enumerable.Range(0, 5).Select(_ => _sequencer.Next(4, 1)).ToList();

        Assert.Equal([(0, 1), (0, 2), (0, 3), (1, 0), (2, 0)], ticks.Select(tick => (tick.Beat, tick.Subdivision)));
        Assert.Equal(1, _sequencer.SubdivisionsPerBeat);
    }

    [Fact]
    public void Without_a_time_signature_no_beat_is_accented_and_each_one_ends_a_measure()
    {
        var ticks = Enumerable.Range(0, 4).Select(_ => _sequencer.Next(0, 2)).ToList();

        Assert.Equal(
            [ClickType.Beat, ClickType.Subdivision, ClickType.Beat, ClickType.Subdivision],
            ticks.Select(tick => tick.ClickType));
        Assert.Equal([false, true, false, true], ticks.Select(tick => tick.EndsMeasure));
    }

    [Fact]
    public void Reset_goes_back_to_the_first_beat()
    {
        _sequencer.Next(4, 2);
        _sequencer.Next(4, 2);
        _sequencer.Next(4, 2);

        _sequencer.Reset();

        Assert.Equal(new BeatTick(0, 0, false), _sequencer.Next(4, 2));
    }
}
