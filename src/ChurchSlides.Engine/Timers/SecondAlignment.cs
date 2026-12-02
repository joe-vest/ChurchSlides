namespace ChurchSlides.Engine.Timers;

/// <summary>
/// The arithmetic of the tick loop that follows the system clock's whole seconds (TMR-011, ARCH 6.4, C5.1 decision 2).
/// </summary>
public static class SecondAlignment
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    /// <summary>The whole second after <paramref name="now"/>: when the next tick is due.</summary>
    public static DateTimeOffset NextSecond(DateTimeOffset now) => now.AddTicks(TimeSpan.TicksPerSecond - now.Ticks % TimeSpan.TicksPerSecond);

    /// <summary>
    /// How much longer to wait when a tick woke before its due time, else null: tick now. Timers wake a few ms early
    /// (G0). A due time more than a second ahead means the clock was set back, so there is nothing to wait for.
    /// </summary>
    public static TimeSpan? WaitAgain(DateTimeOffset due, DateTimeOffset now)
    {
        var left = due - now;
        return left > TimeSpan.Zero && left <= Second ? left : null;
    }
}
