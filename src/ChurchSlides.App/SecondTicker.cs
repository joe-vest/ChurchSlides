using System.Windows.Threading;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine.Timers;

namespace ChurchSlides.App;

/// <summary>
/// Calls <c>tick</c> on the UI thread just after each whole second of the system clock (TMR-011, ARCH 6.4, C5.1
/// decision 2). A <see cref="DispatcherTimer"/> re-armed each time for the next whole second, so it never drifts; when
/// it wakes early (G0: up to 15 ms) it waits out the rest before calling <c>tick</c>. The arithmetic is
/// <see cref="SecondAlignment"/>, tested in the Engine.
/// </summary>
public sealed class SecondTicker : IDisposable
{
    private readonly IClock clock;
    private readonly Action tick;
    private readonly DispatcherTimer timer;
    private DateTimeOffset due;

    public SecondTicker(IClock clock, Action tick, Dispatcher dispatcher)
    {
        this.clock = clock;
        this.tick = tick;
        timer = new DispatcherTimer(DispatcherPriority.Send, dispatcher);
        timer.Tick += OnTimer;
        Arm(SecondAlignment.NextSecond(clock.Now));
    }

    public void Dispose()
    {
        timer.Stop();
        timer.Tick -= OnTimer;
    }

    private void OnTimer(object? sender, EventArgs e)
    {
        timer.Stop();
        var now = clock.Now;
        if (SecondAlignment.WaitAgain(due, now) is { } left)
        {
            timer.Interval = left;
            timer.Start();
            return;
        }
        tick();
        Arm(SecondAlignment.NextSecond(clock.Now));
    }

    private void Arm(DateTimeOffset next)
    {
        due = next;
        timer.Interval = next - clock.Now is var wait && wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
        timer.Start();
    }
}
