using System.Diagnostics;

namespace MetronomeApp.Services;

/// <summary>
/// A high-precision timer using a dedicated thread and Stopwatch.
/// This avoids UI thread jitter and provides accurate timing for the metronome.
/// </summary>
public sealed class HighPrecisionTimer : IMetronomeTimer
{
    private readonly Lock _lock = new();
    private CancellationTokenSource? _currentRun;
    private double _intervalMs;

    public event Action? Tick;

    public void Start(double intervalMs)
    {
        lock (_lock)
        {
            if (_currentRun is not null)
            {
                return;
            }

            UpdateInterval(intervalMs);

            // Each run has its own token, so a thread that is still finishing can't be revived by a restart.
            _currentRun = new CancellationTokenSource();
            var token = _currentRun.Token;
            new Thread(() => RunLoop(token))
            {
                IsBackground = true,
                Priority = ThreadPriority.Highest,
                Name = "MetronomeTimerThread"
            }.Start();
        }
    }

    public void Stop()
    {
        lock (_lock)
        {
            _currentRun?.Cancel();
            _currentRun = null;
        }
    }

    public void UpdateInterval(double intervalMs) => Volatile.Write(ref _intervalMs, intervalMs);

    private void RunLoop(CancellationToken token)
    {
        var stopwatch = Stopwatch.StartNew();
        double nextTickTime = 0;

        while (!token.IsCancellationRequested)
        {
            var currentTime = stopwatch.Elapsed.TotalMilliseconds;
            if (currentTime >= nextTickTime)
            {
                Tick?.Invoke();

                var interval = Volatile.Read(ref _intervalMs);
                nextTickTime += interval;

                // Don't burst to catch up if we're too far behind.
                if (currentTime > nextTickTime + interval)
                {
                    nextTickTime = currentTime + interval;
                }
            }

            WaitTowards(stopwatch, nextTickTime);
        }
    }

    // Sleeps while there is time to spare, then spins for sub-millisecond precision.
    private static void WaitTowards(Stopwatch stopwatch, double targetTime)
    {
        var remaining = targetTime - stopwatch.Elapsed.TotalMilliseconds;
        if (remaining > 1)
        {
            Thread.Sleep(1);
            return;
        }

        while (stopwatch.Elapsed.TotalMilliseconds < targetTime)
        {
            Thread.SpinWait(10);
        }
    }
}
