using System.Globalization;
using ChurchSlides.Rendering;

namespace ChurchSlides.App;

/// <summary>
/// What one presenting run measured (C9.2 decision 1), from Go Live or Rehearse to stop: Output swap times (PLT-006),
/// fades and their dropped frames (LIVE-031), the working set (PLT-005) and the slowest Timer redraw (PLT-007).
/// <see cref="Stop"/> gives the one log line. Figures outside a run are ignored. Pure; use on one thread.
/// </summary>
public sealed class PresentingFigures
{
    private readonly List<double> swaps = [];
    private readonly List<FadeFrames> fades = [];
    private DateTimeOffset? started;
    private long peakWorkingSet;
    private double? slowestRedraw;

    public bool IsRunning => started is not null;

    /// <summary>The log line for one swap, only past 100 ms; null otherwise.</summary>
    public static string? SlowSwapLine(TimeSpan time) =>
        time.TotalMilliseconds > 100 ? string.Create(CultureInfo.InvariantCulture, $"Output swap {time.TotalMilliseconds:F0} ms after Show") : null;

    public void Start(DateTimeOffset at)
    {
        swaps.Clear();
        fades.Clear();
        peakWorkingSet = 0;
        slowestRedraw = null;
        started = at;
    }

    public void Swap(TimeSpan time)
    {
        if (IsRunning)
            swaps.Add(time.TotalMilliseconds);
    }

    public void Fade(FadeFrames fade)
    {
        if (IsRunning)
            fades.Add(fade);
    }

    public void WorkingSet(long bytes)
    {
        if (IsRunning)
            peakWorkingSet = Math.Max(peakWorkingSet, bytes);
    }

    public void TimerRedraw(TimeSpan time)
    {
        if (IsRunning)
            slowestRedraw = Math.Max(slowestRedraw ?? 0, time.TotalMilliseconds);
    }

    /// <summary>Ends the run and returns its summary line; null when no run was started.</summary>
    public string? Stop(DateTimeOffset at)
    {
        if (started is not { } from)
            return null;
        started = null;
        var c = CultureInfo.InvariantCulture;
        var minutes = (int)Math.Round((at - from).TotalMinutes);
        var swapPart = swaps.Count == 0
            ? "0 swaps"
            : string.Create(c, $"{swaps.Count} swaps, p50 {Percentile(0.50):F0} ms, p95 {Percentile(0.95):F0} ms, max {swaps.Max():F0} ms");
        var fadePart = fades.Count == 0
            ? "0 fades"
            : string.Create(c, $"{fades.Count} fades, {fades.Average(f => f.Dropped):F1} dropped avg, worst {fades.Max(f => f.Dropped)}");
        var memoryPart = peakWorkingSet > 0 ? $"working set peak {peakWorkingSet >> 20} MB" : "working set not sampled";
        var redrawPart = slowestRedraw is { } r ? string.Create(c, $"Timer redraw max {r:F1} ms") : "no Timer redraws";
        return $"Presenting {minutes} min: {swapPart}; {fadePart}; {memoryPart}; {redrawPart}.";
    }

    /// <summary>Nearest rank.</summary>
    private double Percentile(double p)
    {
        var sorted = swaps.Order().ToList();
        return sorted[Math.Max(0, (int)Math.Ceiling(p * sorted.Count) - 1)];
    }
}
