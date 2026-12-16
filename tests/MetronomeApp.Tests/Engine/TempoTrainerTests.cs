using MetronomeApp.Engine;

namespace MetronomeApp.Tests.Engine;

public class TempoTrainerTests
{
    private readonly TempoTrainer _trainer = new();

    [Fact]
    public void Tempo_changes_only_after_the_measure_interval()
    {
        Assert.Equal(100, _trainer.CompleteMeasure(100, 160, 5, 2));
        Assert.Equal(105, _trainer.CompleteMeasure(100, 160, 5, 2));
        Assert.Equal(105, _trainer.CompleteMeasure(105, 160, 5, 2));
    }

    [Theory]
    [InlineData(100, 160, 105)]
    [InlineData(158, 160, 160)]
    [InlineData(200, 160, 195)]
    [InlineData(162, 160, 160)]
    [InlineData(160, 160, 160)]
    public void Tempo_moves_towards_the_target_without_overshooting(int bpm, int target, int expected)
    {
        Assert.Equal(expected, _trainer.CompleteMeasure(bpm, target, 5, 1));
    }

    [Fact]
    public void Reset_discards_counted_measures()
    {
        _trainer.CompleteMeasure(100, 160, 5, 2);

        _trainer.Reset();

        Assert.Equal(100, _trainer.CompleteMeasure(100, 160, 5, 2));
    }
}
