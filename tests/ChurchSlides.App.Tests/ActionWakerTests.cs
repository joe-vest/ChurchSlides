using System.Windows.Threading;
using ChurchSlides.Domain.Time;
using ChurchSlides.Rendering.Tests;

namespace ChurchSlides.App.Tests;

/// <summary>The wake timer for delayed Actions (C5.2 decision 4), on a fake clock.</summary>
public sealed class ActionWakerTests
{
    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    [Fact]
    public void ACT_004_the_waker_runs_due_actions_at_their_time_then_rearms_and_stops_when_nothing_waits() => Sta.Run(() =>
    {
        var clock = new FakeClock();
        var due = new Queue<DateTimeOffset?>([clock.Now, clock.Now.AddMilliseconds(20), null]); // what each run leaves waiting
        DateTimeOffset? next = null;
        var runs = 0;
        using var waker = new ActionWaker(clock, () => next, () =>
        {
            runs++;
            next = due.Count > 0 ? due.Dequeue() : null;
        }, Dispatcher.CurrentDispatcher);

        waker.Arm(); // nothing waits: no run
        Dispatching.For(50);
        Assert.Equal(0, runs);

        next = due.Dequeue();
        waker.Arm();
        Dispatching.Until(() => runs == 2); // due now, then 20 ms on (the fake clock stands still: the wait is that long)

        Assert.Null(next); // nothing waits any more: stopped
        Dispatching.For(100);
        Assert.Equal(2, runs);
    });
}
