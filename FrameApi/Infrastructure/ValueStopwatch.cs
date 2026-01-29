using System.Diagnostics;

namespace FrameApi.Infrastructure;

/// <summary>
/// Allocation-free stopwatch helper.
/// </summary>
public readonly struct ValueStopwatch
{
    private readonly long _start;

    private ValueStopwatch(long start) => _start = start;

    public static ValueStopwatch StartNew() => new(Stopwatch.GetTimestamp());

    public TimeSpan Elapsed
    {
        get
        {
            var end = Stopwatch.GetTimestamp();
            var ticks = end - _start;
            return TimeSpan.FromSeconds((double)ticks / Stopwatch.Frequency);
        }
    }
}
