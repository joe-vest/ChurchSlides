using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Rendering.Tests;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The cue editor's timeline (C4.2b): 816 px wide, so the 800 px track holds a 400 s file at 2 px a second.</summary>
public sealed class CueTimelineTests
{
    private static readonly Id<Slide> Verse = Id<Slide>.New();
    private static readonly Id<Slide> Chorus = Id<Slide>.New();
    private static readonly Id<Slide> Bridge = Id<Slide>.New();

    private static CueTimeline Build()
    {
        var timeline = new CueTimeline
        {
            Length = TimeSpan.FromSeconds(400),
            Markers =
            [
                new TimelineCue(Chorus, 3, "Chorus", TimeSpan.FromSeconds(60), false),
                new TimelineCue(Verse, 2, "Verse 1", TimeSpan.FromSeconds(20), false),
                new TimelineCue(Bridge, 4, "Bridge", TimeSpan.FromSeconds(62), true),
            ],
        };
        timeline.Measure(new Size(816, 96));
        timeline.Arrange(new Rect(0, 0, 816, 96));
        return timeline;
    }

    private static Point At(double seconds) => new(CueTimeline.Inset + seconds * 2, 50);

    [Fact]
    public void AUD_010_positions_map_to_x_and_back_clamped_to_the_file() => Sta.Run(() =>
    {
        var timeline = Build();

        Assert.Equal(CueTimeline.Inset + 120, timeline.XOf(TimeSpan.FromSeconds(60)));
        Assert.Equal(TimeSpan.FromSeconds(60), timeline.TimeAt(CueTimeline.Inset + 120));
        Assert.Equal(TimeSpan.Zero, timeline.TimeAt(-50));
        Assert.Equal(TimeSpan.FromSeconds(400), timeline.TimeAt(5000));
        Assert.Equal(CueTimeline.Inset + 800, timeline.XOf(TimeSpan.FromSeconds(900)));
    });

    [Fact]
    public void AUD_010_a_click_away_from_the_markers_is_a_seek() => Sta.Run(() =>
    {
        var timeline = Build();
        var seeks = new List<TimeSpan>();
        timeline.Seeked += seeks.Add;
        var moved = 0;
        timeline.CueMoved += (_, _) => moved++;

        timeline.Press(At(100));
        timeline.Release(At(100));

        Assert.Equal([TimeSpan.FromSeconds(100)], seeks);
        Assert.Equal(0, moved);
    });

    [Fact]
    public void AUD_009_a_dragged_marker_reports_once_on_release() => Sta.Run(() =>
    {
        var timeline = Build();
        var moves = new List<(Id<Slide>, TimeSpan)>();
        timeline.CueMoved += (slide, at) => moves.Add((slide, at));
        var seeks = 0;
        timeline.Seeked += _ => seeks++;

        timeline.Press(At(20));
        timeline.Drag(At(25));
        timeline.Drag(At(30));
        Assert.Empty(moves);
        timeline.Release(At(30));

        Assert.Equal([(Verse, TimeSpan.FromSeconds(30))], moves);
        Assert.Equal(0, seeks);
    });

    [Fact]
    public void AUD_009_a_marker_clicked_without_moving_selects_it_and_the_nearest_marker_wins() => Sta.Run(() =>
    {
        var timeline = Build();
        var clicked = new List<Id<Slide>>();
        timeline.CueClicked += clicked.Add;
        var moved = 0;
        timeline.CueMoved += (_, _) => moved++;

        timeline.Press(At(61.5)); // 3 px from the Chorus at 60 s, 1 px from the Bridge at 62 s
        timeline.Drag(new Point(At(61.5).X + 1, 50)); // under the drag threshold
        timeline.Release(At(61.5));

        Assert.Equal([Bridge], clicked);
        Assert.Equal(0, moved);
    });

    [Fact]
    public void AUD_009_trim_markers_drag_and_report_their_own_event() => Sta.Run(() =>
    {
        var timeline = Build();
        timeline.TrimStart = TimeSpan.FromSeconds(5);
        timeline.TrimEnd = TimeSpan.FromSeconds(350);
        var starts = new List<TimeSpan>();
        var ends = new List<TimeSpan>();
        timeline.TrimStartMoved += starts.Add;
        timeline.TrimEndMoved += ends.Add;

        timeline.Press(At(5));
        timeline.Drag(At(10));
        timeline.Release(At(10));
        timeline.Press(At(350));
        timeline.Drag(At(300));
        timeline.Release(At(300));

        Assert.Equal([TimeSpan.FromSeconds(10)], starts);
        Assert.Equal([TimeSpan.FromSeconds(300)], ends);
    });

    /// <summary>
    /// Through the mouse capture, as the real button handlers do: letting go of the capture must not cancel the drag
    /// before it is applied (the marker snapped back on release).
    /// </summary>
    [Fact]
    public void AUD_009_a_marker_dragged_with_the_mouse_captured_keeps_its_new_place() => Sta.Run(() =>
    {
        var timeline = Build();
        timeline.TrimStart = TimeSpan.FromSeconds(5);
        var window = new Window { Content = timeline, Width = 900, Height = 160, Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        try
        {
            timeline.Measure(new Size(816, 96));
            timeline.Arrange(new Rect(0, 0, 816, 96));
            var moves = new List<(Id<Slide>, TimeSpan)>();
            timeline.CueMoved += (slide, at) => moves.Add((slide, at));
            var starts = new List<TimeSpan>();
            timeline.TrimStartMoved += starts.Add;
            // Whether a window can take the mouse depends on the desktop's state (C11.2e): capture is checked only when
            // it can, the moves always.
            var canCapture = timeline.CaptureMouse();
            timeline.ReleaseMouseCapture();

            timeline.ButtonDown(At(20));
            if (canCapture) Assert.True(timeline.IsMouseCaptured);
            timeline.Drag(At(30));
            timeline.ButtonUp(At(30));
            timeline.ButtonDown(At(5));
            timeline.Drag(At(10));
            timeline.ButtonUp(At(10));

            Assert.Equal([(Verse, TimeSpan.FromSeconds(30))], moves);
            Assert.Equal([TimeSpan.FromSeconds(10)], starts);
            Assert.False(timeline.IsMouseCaptured);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void AUD_009_labels_are_in_time_order_on_alternating_rows() => Sta.Run(() =>
    {
        var labels = Build().Labels();

        Assert.Equal([(Verse, 0), (Chorus, 1), (Bridge, 0)], labels.Select(l => (l.Cue.SlideId, l.Row)));
    });

    [Fact]
    public void SAFE_006_without_a_length_the_timeline_takes_no_clicks() => Sta.Run(() =>
    {
        var timeline = Build();
        timeline.Length = null;
        var seeks = 0;
        timeline.Seeked += _ => seeks++;

        timeline.Press(At(100));
        timeline.Release(At(100));

        Assert.Equal(0, seeks);
    });

    [Fact]
    public void SAFE_006_without_a_length_the_message_is_drawn_in_the_middle() => Sta.Run(() =>
    {
        var timeline = Build();
        timeline.Length = null;
        var blank = MiddleInk(timeline);

        timeline.Message = "Audio file missing";

        Assert.Equal(0, blank);
        Assert.True(MiddleInk(timeline) > 0);
    });

    /// <summary>How many pixels in the middle band differ from the bare track.</summary>
    private static int MiddleInk(CueTimeline timeline)
    {
        timeline.InvalidateVisual();
        timeline.UpdateLayout();
        var bitmap = new RenderTargetBitmap(816, 96, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(timeline);
        var pixels = new int[816 * 96];
        bitmap.CopyPixels(pixels, 816 * 4, 0);
        var track = pixels[816 * 95]; // a bottom corner: bare track
        return pixels.Skip(816 * 30).Take(816 * 36).Count(p => p != track);
    }

    // ---- Time ruler (C5.2g decision 1) ----

    [Theory]
    [InlineData(400, 800, 30)]   // 2 px a second
    [InlineData(240, 800, 30)]   // 3.3 px a second: 15 s would be 50 px
    [InlineData(60, 800, 5)]     // 13 px a second
    [InlineData(240, 1600, 10)]  // 6.7 px a second
    [InlineData(600, 400, 120)]  // 0.67 px a second
    [InlineData(7200, 800, 600)] // two hours: past 5 min, doubled
    public void AUD_012_the_ruler_step_keeps_labels_at_least_60_px_apart(double seconds, double track, double step)
    {
        var picked = CueTimeline.RulerStep(TimeSpan.FromSeconds(seconds), track);

        Assert.Equal(TimeSpan.FromSeconds(step), picked);
        Assert.True(picked.TotalSeconds * track / seconds >= CueTimeline.RulerLabelSpacing);
    }

    [Fact]
    public void AUD_012_ticks_are_whole_steps_with_unlabelled_ones_between() => Sta.Run(() =>
    {
        var timeline = Build(); // 400 s at 2 px a second: a label every 30 s, a tick every 10 s

        var ticks = timeline.RulerTicks();

        Assert.Equal(TimeSpan.FromSeconds(10), ticks[0].Time);
        Assert.Equal(40, ticks.Count);
        Assert.All(ticks, t => Assert.Equal(0, t.Time.Ticks % TimeSpan.FromSeconds(10).Ticks));
        Assert.All(ticks, t => Assert.Equal(t.Time.Ticks % TimeSpan.FromSeconds(30).Ticks == 0, t.Labelled));
        Assert.Equal(["0:30", "1:00", "1:30"], ticks.Where(t => t.Labelled).Take(3).Select(t => CueTimeline.RulerLabel(t.Time)));
    });

    [Fact]
    public void AUD_012_no_length_no_ruler() => Sta.Run(() =>
    {
        var timeline = Build();
        timeline.Length = null;

        Assert.Empty(timeline.RulerTicks());
    });

    [Fact]
    public void AUD_012_ruler_labels_count_minutes_past_an_hour() =>
        Assert.Equal("75:00", CueTimeline.RulerLabel(TimeSpan.FromMinutes(75)));
}
