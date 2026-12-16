using MetronomeApp.Models;
using MetronomeApp.Services;

namespace MetronomeApp.Tests.Services;

public class HighPrecisionTimerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Theory]
    [InlineData(1323, 125)]
    [InlineData(8171, 62.5)]
    [InlineData(257, 117.37)]
    public void Ticks_repeatedly_at_absolute_frame_positions(int blockSize, double interval)
    {
        var timer = new HighPrecisionTimer();
        var audio = new AudioService(timer);
        timer.Tick += () => audio.PlayClick(ClickType.Accent, SoundProfile.Classic, 0.5);
        timer.Start(interval);

        var buffer = new float[blockSize * 2];
        var period = interval * audio.WaveFormat.SampleRate / 1000;
        var next = 1L; // The first sample of a sine is zero.
        var clicks = 0;
        for (var start = 0; clicks < 100 && start < period * 101; start += blockSize)
        {
            Assert.Equal(buffer.Length, audio.Read(buffer));
            for (var i = 0; i < blockSize; i++)
            {
                if (start + i == next)
                {
                    Assert.Equal((float)(0.25 * Math.Sin(Math.Tau * 1200 / 44100)), buffer[i * 2], 6);
                    Assert.Equal(buffer[i * 2], buffer[i * 2 + 1]);
                    next = (long)Math.Round(++clicks * period) + 1;
                }
                else if (start + i >= next - 100)
                {
                    Assert.Equal(0f, buffer[i * 2]);
                }
            }
        }

        Assert.True(clicks >= 100);
    }

    [Fact]
    public void Rendering_built_in_clicks_does_not_allocate_after_warmup()
    {
        var timer = new HighPrecisionTimer();
        var audio = new AudioService(timer);
        var buffer = new float[2646];
        timer.Tick += () => audio.PlayClick(ClickType.Beat, SoundProfile.Woodblock, 0.8);
        timer.Start(62.5);
        audio.Read(buffer);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 200; i++)
        {
            audio.Read(buffer);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public async Task Restart_during_a_tick_does_not_revive_the_old_run()
    {
        var timer = new HighPrecisionTimer();
        var audio = new AudioService(timer);
        using var firstTickEntered = new ManualResetEventSlim();
        using var restarted = new ManualResetEventSlim();
        var oldTicks = 0;
        var newTicks = 0;
        var cancellation = TestContext.Current.CancellationToken;

        void OldTick()
        {
            oldTicks++;
            firstTickEntered.Set();
            Assert.True(restarted.Wait(Timeout, cancellation));
        }

        timer.Tick += OldTick;
        timer.Start(100);
        var read = Task.Run(() => audio.Read(new float[200]), cancellation);
        try
        {
            Assert.True(firstTickEntered.Wait(Timeout, cancellation));
            timer.Stop();
            timer.Tick -= OldTick;
            timer.Tick += () => newTicks++;
            timer.Start(100);
        }
        finally
        {
            restarted.Set();
        }

        await read.WaitAsync(Timeout, cancellation);
        audio.Read(new float[8822]);
        Assert.Equal(1, oldTicks);
        Assert.Equal(2, newTicks);
    }
}
