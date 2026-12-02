using System.Windows.Threading;
using ChurchSlides.Domain.Time;
using ChurchSlides.Rendering.Tests;

namespace ChurchSlides.App.Tests;

/// <summary>The second ticker (C5.1 decision 2) on the real clock: one tick per whole second, never before it.</summary>
public sealed class SecondTickerTests
{
    [Fact]
    public void TMR_011_the_ticker_ticks_once_just_after_each_whole_second() => Sta.Run(() =>
    {
        var clock = new SystemClock();
        var ticks = new List<DateTimeOffset>();
        using (new SecondTicker(clock, () => ticks.Add(clock.Now), Dispatcher.CurrentDispatcher))
        {
            Dispatching.Until(() => ticks.Count >= 3, timeoutMs: 6000);
        }

        var seconds = ticks.Select(t => t.ToUnixTimeSeconds()).ToList();
        Assert.Equal(seconds.Count, seconds.Distinct().Count()); // no second ticked twice
        Assert.All(seconds.Zip(seconds.Skip(1)), p => Assert.Equal(1, p.Second - p.First)); // and none skipped
        Assert.All(ticks, t => Assert.InRange(t.Millisecond, 0, 500)); // after the whole second, not before
    });
}
