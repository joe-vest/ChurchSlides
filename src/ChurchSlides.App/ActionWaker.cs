using System.Windows.Threading;
using ChurchSlides.Domain.Time;

namespace ChurchSlides.App;

/// <summary>
/// Wakes the session for its delayed Actions (C5.2 decision 4): one <see cref="DispatcherTimer"/> armed for the soonest
/// due time. <see cref="Arm"/> is called whenever the pending list changes. After each wake it calls <c>runDue</c> and
/// arms again, so a timer that wakes a few ms early (STATUS, C5.1) just waits out the rest.
/// </summary>
public sealed class ActionWaker : IDisposable
{
    private readonly IClock clock;
    private readonly Func<DateTimeOffset?> nextDue;
    private readonly Action runDue;
    private readonly DispatcherTimer timer;

    public ActionWaker(IClock clock, Func<DateTimeOffset?> nextDue, Action runDue, Dispatcher dispatcher)
    {
        this.clock = clock;
        this.nextDue = nextDue;
        this.runDue = runDue;
        timer = new DispatcherTimer(DispatcherPriority.Send, dispatcher);
        timer.Tick += OnTimer;
    }

    /// <summary>Arms for the soonest pending Action, or stops when there is none.</summary>
    public void Arm()
    {
        timer.Stop();
        if (nextDue() is not { } due) return;
        var wait = due - clock.Now;
        timer.Interval = wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
        timer.Start();
    }

    public void Dispose()
    {
        timer.Stop();
        timer.Tick -= OnTimer;
    }

    private void OnTimer(object? sender, EventArgs e)
    {
        timer.Stop();
        runDue();
        Arm();
    }
}
