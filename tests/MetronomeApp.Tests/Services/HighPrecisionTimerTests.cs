using MetronomeApp.Services;

namespace MetronomeApp.Tests.Services;

public class HighPrecisionTimerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public void Ticks_repeatedly_while_running()
    {
        var timer = new HighPrecisionTimer();
        using var ticks = new SemaphoreSlim(0);
        timer.Tick += () => ticks.Release();

        timer.Start(5);
        try
        {
            for (var i = 0; i < 3; i++)
            {
                Assert.True(ticks.Wait(Timeout, TestContext.Current.CancellationToken));
            }
        }
        finally
        {
            timer.Stop();
        }
    }

    [Fact]
    public void Restart_during_a_tick_does_not_leave_the_old_thread_running()
    {
        var timer = new HighPrecisionTimer();
        using var firstTickEntered = new ManualResetEventSlim();
        using var restarted = new ManualResetEventSlim();
        Thread? firstThread = null;
        var cancellation = TestContext.Current.CancellationToken;

        timer.Tick += () =>
        {
            if (Interlocked.CompareExchange(ref firstThread, Thread.CurrentThread, null) is null)
            {
                firstTickEntered.Set();
                restarted.Wait(Timeout, cancellation);
            }
        };

        timer.Start(5);
        try
        {
            Assert.True(firstTickEntered.Wait(Timeout, cancellation));

            timer.Stop();
            timer.Start(5);
            restarted.Set();

            Assert.True(firstThread!.Join(Timeout));
        }
        finally
        {
            timer.Stop();
        }
    }
}
