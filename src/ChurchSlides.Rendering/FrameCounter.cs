using System.Diagnostics;
using System.Windows.Media;

namespace ChurchSlides.Rendering;

/// <summary>Frames during one fade. Dropped counts the refresh intervals that late frames skipped.</summary>
public readonly record struct FadeFrames(int Frames, int Dropped, double LongestMs);

/// <summary>
/// Counts frames during a fade for the readout (C2.2 decision 9; from the spike's <c>FrameMonitor</c>). Listens to
/// <see cref="CompositionTarget.Rendering"/> only between <see cref="Begin"/> and <see cref="End"/>, because while
/// anyone listens WPF draws every frame. Use on the UI thread.
/// </summary>
public sealed class FrameCounter
{
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly List<double> frames = [];
    private TimeSpan lastRenderingTime;
    private double started;
    private bool counting;

    /// <summary>The Output display's refresh rate. Unknown (0) counts as 60 Hz.</summary>
    public int RefreshHz { get; set; } = 60;

    /// <summary>The last finished fade, or null before the first.</summary>
    public FadeFrames? LastFade { get; private set; }

    /// <summary>A fade finished and was measured (the presenting summary, C9.2 decision 1).</summary>
    public event Action<FadeFrames>? FadeMeasured;

    public void Begin()
    {
        End();
        frames.Clear();
        lastRenderingTime = default;
        started = clock.Elapsed.TotalMilliseconds;
        counting = true;
        CompositionTarget.Rendering += OnRendering;
    }

    public void End()
    {
        if (!counting)
            return;
        counting = false;
        CompositionTarget.Rendering -= OnRendering;
        var fade = Measure(frames, started, clock.Elapsed.TotalMilliseconds, 1000.0 / (RefreshHz > 0 ? RefreshHz : 60));
        LastFade = fade;
        FadeMeasured?.Invoke(fade);
    }

    /// <summary>Frames after <paramref name="from"/> up to <paramref name="to"/>; the first interval starts at <paramref name="from"/>.</summary>
    public static FadeFrames Measure(IReadOnlyList<double> frameTimes, double from, double to, double refreshMs)
    {
        var count = 0;
        var dropped = 0;
        var longest = 0.0;
        var previous = from;
        foreach (var t in frameTimes.Where(t => t > from && t <= to))
        {
            var interval = t - previous;
            longest = Math.Max(longest, interval);
            if (interval > 1.5 * refreshMs)
                dropped += Math.Max(1, (int)Math.Round(interval / refreshMs) - 1);
            previous = t;
            count++;
        }
        return new FadeFrames(count, dropped, longest);
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        // Rendering can fire more than once per frame; the same RenderingTime is the same frame.
        var time = ((RenderingEventArgs)e).RenderingTime;
        if (time == lastRenderingTime)
            return;
        lastRenderingTime = time;
        frames.Add(clock.Elapsed.TotalMilliseconds);
    }
}
