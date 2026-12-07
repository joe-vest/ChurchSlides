using ChurchSlides.Engine.Audio;

namespace ChurchSlides.Audio;

/// <summary>
/// Watches the playing position on its own thread about every 10 ms (ARCH 4.1, C4.1 decision 5) and posts a report to
/// the UI thread only when the next Cue is due or the whole second changes (for the indicator), so the weak CPU isn't
/// woken 100 times a second for nothing. Sleeps while nothing plays; <see cref="Wake"/> when audio starts.
/// </summary>
public sealed class CuePoller : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(10);

    /// <summary>After a failed look, so a fault that stays doesn't write the log 100 times a second.</summary>
    private static readonly TimeSpan FailurePause = TimeSpan.FromSeconds(1);

    private readonly IAudioPlayer player;
    private readonly Func<TimeSpan?> nextCueAt;
    private readonly SynchronizationContext context;
    private readonly Action report;
    private readonly Action<Exception>? failed;
    private readonly AutoResetEvent wake = new(false);
    private Thread? thread;
    private volatile bool disposed;
    private TimeSpan? postedCue;
    private long postedSecond = -1;
    private TimeSpan lastSeen;

    /// <param name="nextCueAt">The playing track's next Cue in file time (the session's <c>NextCueAt</c>); read on the poller's thread.</param>
    /// <param name="context">The UI thread's context: <paramref name="report"/> runs there.</param>
    /// <param name="failed">
    /// A look that threw (SAFE-006, C9.1 decision 7), called on the poller's thread; it then pauses and polls again.
    /// </param>
    public CuePoller(IAudioPlayer player, Func<TimeSpan?> nextCueAt, SynchronizationContext context, Action report, Action<Exception>? failed = null)
    {
        this.player = player;
        this.nextCueAt = nextCueAt;
        this.context = context;
        this.report = report;
        this.failed = failed;
    }

    /// <summary>Audio started: poll until it stops. Starts the thread the first time.</summary>
    public void Wake()
    {
        if (disposed)
            return;
        if (thread is null)
        {
            thread = new Thread(Run) { IsBackground = true, Name = "Cue poller", Priority = ThreadPriority.Highest };
            thread.Start();
        }
        wake.Set();
    }

    public void Dispose()
    {
        disposed = true;
        wake.Set();
        thread?.Join();
        wake.Dispose();
    }

    /// <summary>One look at the position; posts a report when a Cue is due or the second changed. False when nothing plays.</summary>
    internal bool Poll()
    {
        if (!player.IsPlaying)
        {
            postedCue = null;
            postedSecond = -1;
            return false;
        }

        var position = player.Position;
        if (position < lastSeen)
            postedCue = null; // played again from earlier: the same Cue may be due again
        lastSeen = position;

        var cue = nextCueAt();
        var due = cue is { } c && position >= c && c != postedCue;
        var second = (long)position.TotalSeconds;
        if (due || second != postedSecond)
        {
            if (due)
                postedCue = cue;
            postedSecond = second;
            context.Post(_ => report(), null);
        }
        return true;
    }

    /// <summary>An exception on this thread would end the process, so a failed look is reported and polling goes on.</summary>
    private void Run()
    {
        while (!disposed)
        {
            bool playing;
            try
            {
                playing = Poll();
            }
            catch (Exception e)
            {
                Report(e);
                Thread.Sleep(FailurePause);
                continue;
            }

            if (playing)
                Thread.Sleep(Interval);
            else
                wake.WaitOne();
        }
    }

    private void Report(Exception e)
    {
        try
        {
            failed?.Invoke(e);
        }
        catch (Exception)
        {
            // Nowhere left to report it.
        }
    }
}
