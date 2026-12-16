using MetronomeApp.Services;
using MetronomeApp.Tests.Fakes;
using NAudio.Wave;

namespace MetronomeApp.Tests.Services;

public sealed class AudioOutputTests : IDisposable
{
    private readonly List<FakeWavePlayer> _players = [];
    private readonly AudioOutput _output;

    public AudioOutputTests() => _output = new AudioOutput(new AudioService(new HighPrecisionTimer()), CreatePlayer);

    public void Dispose() => _output.Dispose();

    private FakeWavePlayer CreatePlayer()
    {
        var player = new FakeWavePlayer();
        _players.Add(player);
        return player;
    }

    [Fact]
    public void A_working_player_is_kept()
    {
        Assert.True(_output.EnsurePlaying());
        Assert.True(_output.EnsurePlaying());

        Assert.Equal(PlaybackState.Playing, Assert.Single(_players).PlaybackState);
    }

    [Fact]
    public void A_failure_is_reported_and_the_player_is_replaced_on_the_next_start()
    {
        var failures = 0;
        _output.Failed += () => failures++;
        _output.EnsurePlaying();

        _players[0].Fail();

        Assert.Equal(1, failures);
        Assert.True(_output.EnsurePlaying());
        Assert.Equal(2, _players.Count);
        Assert.True(_players[0].IsDisposed);
        Assert.Equal(PlaybackState.Playing, _players[1].PlaybackState);
    }

    [Fact]
    public void A_missing_device_is_reported_instead_of_throwing()
    {
        // A real player, to cover the exception NAudio actually throws.
        using var output = new AudioOutput(
            new AudioService(new HighPrecisionTimer()),
            () => new WaveOut { DeviceNumber = 999 });

        Assert.False(output.EnsurePlaying());
        Assert.False(output.EnsurePlaying());
    }
}
