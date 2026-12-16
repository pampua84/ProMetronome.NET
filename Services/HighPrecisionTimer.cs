using System;
using System.Diagnostics;
using System.Threading;

namespace MetronomeApp.Services;

/// <summary>
/// A high-precision timer using a dedicated thread and Stopwatch.
/// This avoids UI thread jitter and provides sample-accurate timing for the metronome.
/// </summary>
public class HighPrecisionTimer : IMetronomeTimer
{
    private Thread? _thread;
    private volatile bool _isRunning;
    private double _intervalMs;
    private readonly object _lock = new();

    public event Action<int, int>? Tick;

    public bool IsRunning => _isRunning;

    public void Start(double intervalMs)
    {
        lock (_lock)
        {
            if (_isRunning) return;
            _intervalMs = intervalMs;
            _isRunning = true;
            
            _thread = new Thread(RunLoop)
            {
                IsBackground = true,
                Priority = ThreadPriority.Highest,
                Name = "MetronomeTimerThread"
            };
            _thread.Start();
        }
    }

    public void Stop()
    {
        lock (_lock)
        {
            _isRunning = false;
        }
    }

    public void UpdateInterval(double intervalMs)
    {
        lock (_lock)
        {
            _intervalMs = intervalMs;
        }
    }

    private void RunLoop()
    {
        Stopwatch sw = Stopwatch.StartNew();
        double nextTickTime = 0;
        int beat = 0;
        int subdivision = 0;

        while (_isRunning)
        {
            double currentTime = sw.Elapsed.TotalMilliseconds;
            
            if (currentTime >= nextTickTime)
            {
                // Trigger tick
                Tick?.Invoke(beat, subdivision);

                // Calculate next tick time
                double currentInterval;
                lock (_lock)
                {
                    currentInterval = _intervalMs;
                }
                
                nextTickTime += currentInterval;

                // Handle drift if we're too far behind
                if (currentTime > nextTickTime + currentInterval)
                {
                    nextTickTime = currentTime + currentInterval;
                }
            }

            // High-resolution sleep/spin
            double remaining = nextTickTime - sw.Elapsed.TotalMilliseconds;
            if (remaining > 1)
            {
                Thread.Sleep(1);
            }
            else if (remaining > 0)
            {
                // Spin wait for sub-millisecond precision
                while (sw.Elapsed.TotalMilliseconds < nextTickTime)
                {
                    Thread.SpinWait(10);
                }
            }
        }
    }
}
