using ChurchSlides.Engine.Timers;

namespace ChurchSlides.Engine.Tests;

/// <summary>The tick loop's arithmetic (C5.1a, decision 2).</summary>
public class SecondAlignmentTests
{
    private static readonly DateTimeOffset Second = new(2026, 12, 6, 9, 58, 0, TimeSpan.FromHours(-5));

    [Theory]
    [InlineData(0, 1000)]
    [InlineData(1, 999)]
    [InlineData(400, 600)]
    [InlineData(999, 1)]
    public void TMR_011_the_next_tick_is_due_on_the_next_whole_second(int past, int wait)
    {
        var now = Second.AddMilliseconds(past);

        Assert.Equal(TimeSpan.FromMilliseconds(wait), SecondAlignment.NextSecond(now) - now);
    }

    [Theory]
    [InlineData(-15, 15)]
    [InlineData(-1, 1)]
    [InlineData(-1000, 1000)]
    public void TMR_011_a_tick_that_wakes_early_waits_again(int woke, int wait) =>
        Assert.Equal(TimeSpan.FromMilliseconds(wait), SecondAlignment.WaitAgain(Second, Second.AddMilliseconds(woke)));

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    [InlineData(5000)]
    [InlineData(-3_600_000)] // the clock was set back
    public void TMR_011_a_tick_on_time_late_or_after_the_clock_moved_back_ticks_now(int woke) =>
        Assert.Null(SecondAlignment.WaitAgain(Second, Second.AddMilliseconds(woke)));
}
