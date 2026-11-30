using System.Windows.Threading;

namespace ChurchSlides.Rendering.Tests;

/// <summary>Runs the current thread's dispatcher until a condition holds, so render continuations and animations can run.</summary>
internal static class Dispatching
{
    public static void Until(Func<bool> done, int timeoutMs = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!done())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("Condition not met in time.");
            For(10);
        }
    }

    /// <summary>Runs the dispatcher for about this many milliseconds.</summary>
    public static void For(int ms)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(ms), DispatcherPriority.Background, (s, _) =>
        {
            ((DispatcherTimer)s!).Stop();
            frame.Continue = false;
        }, Dispatcher.CurrentDispatcher);
        timer.Start();
        Dispatcher.PushFrame(frame);
    }
}
