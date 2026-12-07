using ChurchSlides.Rendering;

namespace ChurchSlides.App.Tests;

/// <summary>The presenting summary line (C9.2 decision 1): what the church run's log gives without copying readouts.</summary>
public sealed class PresentingFiguresTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private static PresentingFigures Started()
    {
        var figures = new PresentingFigures();
        figures.Start(Start);
        return figures;
    }

    [Fact]
    public void PLT_006_summary_reports_swap_p50_p95_and_max()
    {
        var figures = Started();
        for (var ms = 1; ms <= 20; ms++)
            figures.Swap(TimeSpan.FromMilliseconds(ms));

        var line = figures.Stop(Start.AddMinutes(24))!;

        Assert.StartsWith("Presenting 24 min: 20 swaps, p50 10 ms, p95 19 ms, max 20 ms;", line);
    }

    [Fact]
    public void PLT_006_only_swaps_over_100_ms_are_logged_one_by_one()
    {
        Assert.Null(PresentingFigures.SlowSwapLine(TimeSpan.FromMilliseconds(100)));
        Assert.Equal("Output swap 101 ms after Show", PresentingFigures.SlowSwapLine(TimeSpan.FromMilliseconds(101.2)));
    }

    [Fact]
    public void PLT_005_summary_reports_the_working_set_peak_while_presenting()
    {
        var figures = new PresentingFigures();
        figures.WorkingSet(900L << 20); // before presenting: not counted
        figures.Start(Start);
        figures.WorkingSet(250L << 20);
        figures.WorkingSet(281L << 20);
        figures.WorkingSet(260L << 20);

        Assert.Contains("; working set peak 281 MB;", figures.Stop(Start.AddMinutes(1)));
    }

    [Fact]
    public void LIVE_031_summary_reports_fades_and_dropped_frames()
    {
        var figures = Started();
        figures.Fade(new FadeFrames(12, 6, 50));
        figures.Fade(new FadeFrames(15, 3, 33));
        figures.Fade(new FadeFrames(9, 9, 80));

        Assert.Contains("; 3 fades, 6.0 dropped avg, worst 9;", figures.Stop(Start.AddMinutes(1)));
    }

    [Fact]
    public void PLT_007_summary_reports_the_slowest_Timer_redraw()
    {
        var figures = Started();
        figures.TimerRedraw(TimeSpan.FromMilliseconds(0.8));
        figures.TimerRedraw(TimeSpan.FromMilliseconds(1.94));

        Assert.EndsWith("; Timer redraw max 1.9 ms.", figures.Stop(Start.AddMinutes(1)));
    }

    [Fact]
    public void PLT_006_the_full_line_reads_as_the_plan_says()
    {
        var figures = Started();
        figures.Swap(TimeSpan.FromMilliseconds(9));
        figures.Fade(new FadeFrames(12, 6, 50));
        figures.WorkingSet(281L << 20);
        figures.TimerRedraw(TimeSpan.FromMilliseconds(1.9));

        Assert.Equal(
            "Presenting 24 min: 1 swaps, p50 9 ms, p95 9 ms, max 9 ms; 1 fades, 6.0 dropped avg, worst 6; working set peak 281 MB; Timer redraw max 1.9 ms.",
            figures.Stop(Start.AddMinutes(24).AddSeconds(20)));
    }

    [Fact]
    public void PLT_006_a_run_with_nothing_measured_still_says_so()
    {
        Assert.Equal(
            "Presenting 0 min: 0 swaps; 0 fades; working set not sampled; no Timer redraws.",
            Started().Stop(Start.AddSeconds(5)));
    }

    [Fact]
    public void PLT_006_nothing_is_written_when_presenting_never_started()
    {
        var figures = new PresentingFigures();
        figures.Swap(TimeSpan.FromMilliseconds(9));
        Assert.Null(figures.Stop(Start));
    }

    [Fact]
    public void PLT_006_stopping_ends_the_run_and_the_next_starts_empty()
    {
        var figures = Started();
        figures.Swap(TimeSpan.FromMilliseconds(9));
        Assert.NotNull(figures.Stop(Start.AddMinutes(1)));
        Assert.Null(figures.Stop(Start.AddMinutes(2)));

        figures.Start(Start.AddMinutes(3));
        Assert.StartsWith("Presenting 1 min: 0 swaps;", figures.Stop(Start.AddMinutes(4)));
    }
}
