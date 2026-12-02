using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Timers;
using static ChurchSlides.Rendering.Tests.Models;

namespace ChurchSlides.Rendering.Tests;

/// <summary>The Output's stage (C2.2b): what it shows for each slide and screen state, and how it swaps.</summary>
public sealed class OutputStageTests : IDisposable
{
    private static readonly PixelSize Size = new(480, 300);
    private static readonly Color Red = Color.FromRgb(0xC0, 0, 0);

    private readonly TempFolders folders = new();
    private readonly RenderThread thread = new();
    private readonly ImageCache images;

    public OutputStageTests() => images = new ImageCache(folders.Cache, folders.Library, 48L << 20);

    public void Dispose()
    {
        thread.Dispose();
        folders.Dispose();
    }

    private PreRenderWindow NewWindow() => new(thread, images, Size, CanvasAspect.Ratio16x10);

    private static RenderModel RedVerse() => Slide(Solid("#C00000"), Box(Main, Lines(Verse)));

    private static RenderModel Numbered(int n) => Slide(Solid("#000040"), Box(Main, Lines($"Slide {n}")));

    /// <summary>Runs the test on an STA thread with a dispatcher, as the app's UI thread.</summary>
    private static void OnUiThread(Action test) => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        test();
    });

    private static RenderedSlide Rendered(PreRenderWindow window, RenderModel model)
    {
        var task = window.GetAsync(model);
        Dispatching.Until(() => task.IsCompleted);
        return task.Result;
    }

    /// <summary>Renders first, so the Show swaps at once, then waits for any fade to end.</summary>
    private static void Shown(OutputStage stage, RenderModel? model, ScreenState screen, Transition transition)
    {
        if (model is not null)
            Rendered(stage.Window, model);
        stage.Show(model, screen, transition);
        Dispatching.Until(() => !stage.IsFading);
    }

    /// <summary>Puts the stage in a window off screen: animations only tick for something that is drawn.</summary>
    private static Window Hosted(OutputStage stage)
    {
        var window = new Window
        {
            Content = stage,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -10000,
            Top = -10000,
            Width = Size.Width,
            Height = Size.Height,
        };
        window.Show();
        return window;
    }

    private static BitmapSource Snapshot(OutputStage stage)
    {
        stage.Measure(new Size(Size.Width, Size.Height));
        stage.Arrange(new Rect(0, 0, Size.Width, Size.Height));
        stage.UpdateLayout();
        var bitmap = new RenderTargetBitmap(Size.Width, Size.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(stage);
        return bitmap;
    }

    /// <summary>Pixels (every second one each way) that aren't the given color; text shows as other colors.</summary>
    private static int PixelsOtherThan(BitmapSource bitmap, Color color)
    {
        var stride = Size.Width * 4;
        var pixels = new byte[stride * Size.Height];
        bitmap.CopyPixels(pixels, stride, 0);
        var count = 0;
        for (var y = 0; y < Size.Height; y += 2)
        {
            for (var x = 0; x < Size.Width; x += 2)
            {
                var i = y * stride + x * 4; // BGRA
                if (pixels[i] != color.B || pixels[i + 1] != color.G || pixels[i + 2] != color.R) count++;
            }
        }
        return count;
    }

    [Fact]
    public void LIVE_031_a_cut_shows_the_new_slide_at_once() => OnUiThread(() =>
    {
        var window = NewWindow();
        var stage = new OutputStage(window);
        var model = Numbered(1);
        var rendered = Rendered(window, model);

        stage.Show(model, ScreenState.Normal, Transition.Cut);

        Assert.Same(rendered, stage.Showing.Slide); // already rendered: swapped in the same call
        Assert.True(stage.Showing.TextVisible);
        Assert.Equal(1, stage.VisibleGroups);
    });

    [Fact]
    public void LIVE_030_after_a_crossfade_only_one_slide_group_is_visible() => OnUiThread(() =>
    {
        var window = NewWindow();
        var stage = new OutputStage(window);
        var host = Hosted(stage);
        var (one, two) = (Numbered(1), Numbered(2));
        Shown(stage, one, ScreenState.Normal, Transition.Cut);
        Rendered(window, two);

        stage.Show(two, ScreenState.Normal, new Transition(TimeSpan.FromMilliseconds(100)));
        Assert.True(stage.IsFading);
        Assert.Equal(2, stage.VisibleGroups);
        Dispatching.Until(() => !stage.IsFading);

        Assert.Same(Rendered(window, two), stage.Showing.Slide);
        Assert.Equal(1, stage.VisibleGroups);
        host.Close();
    });

    [Fact]
    public void LIVE_018_a_null_slide_is_black() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        Shown(stage, RedVerse(), ScreenState.Normal, Transition.Cut);

        Shown(stage, null, ScreenState.Normal, Transition.Cut);

        Assert.True(stage.Showing.IsBlack);
        Assert.Equal(0, PixelsOtherThan(Snapshot(stage), Colors.Black));
    });

    [Fact]
    public void LIVE_010_black_shows_only_black() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());

        Shown(stage, RedVerse(), ScreenState.Black, Transition.Cut);

        Assert.True(stage.Showing.IsBlack);
        Assert.Equal(0, PixelsOtherThan(Snapshot(stage), Colors.Black));
    });

    [Fact]
    public void LIVE_011_clear_hides_the_text_and_keeps_the_background() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        Shown(stage, RedVerse(), ScreenState.Normal, Transition.Cut);
        var withText = PixelsOtherThan(Snapshot(stage), Red);

        Shown(stage, RedVerse(), ScreenState.Clear, Transition.Cut);

        Assert.NotNull(stage.Showing.Slide);
        Assert.False(stage.Showing.TextVisible);
        Assert.True(withText > 0);
        Assert.Equal(0, PixelsOtherThan(Snapshot(stage), Red)); // 16:10 canvas fills the 480×300 output
    });

    [Fact]
    public void LIVE_012_logo_shows_the_logo_layer_without_the_slide() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        stage.SetLogo(new BackgroundLayer(Colors.Green, null, Rect.Empty, false));

        Shown(stage, RedVerse(), ScreenState.Logo, Transition.Cut);

        Assert.Null(stage.Showing.Slide);
        Assert.NotNull(stage.Showing.Logo);
        Assert.Equal(0, PixelsOtherThan(Snapshot(stage), Colors.Green));
    });

    [Fact]
    public void LIVE_012_logo_with_no_logo_set_is_black() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());

        Shown(stage, RedVerse(), ScreenState.Logo, Transition.Cut);

        Assert.True(stage.Showing.IsBlack);
        Assert.Equal(0, PixelsOtherThan(Snapshot(stage), Colors.Black));
    });

    [Fact]
    public void LIVE_013_screen_states_are_exclusive_and_normal_brings_the_slide_back() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        stage.SetLogo(new BackgroundLayer(Colors.Green, null, Rect.Empty, false));
        var model = RedVerse();

        Shown(stage, model, ScreenState.Logo, Transition.Cut);
        Shown(stage, model, ScreenState.Black, Transition.Cut);
        Assert.True(stage.Showing.IsBlack);
        Shown(stage, model, ScreenState.Clear, Transition.Cut);
        Assert.Null(stage.Showing.Logo);
        Assert.Equal(0, PixelsOtherThan(Snapshot(stage), Red));
        Shown(stage, model, ScreenState.Normal, Transition.Cut);

        Assert.True(stage.Showing.TextVisible);
        Assert.True(PixelsOtherThan(Snapshot(stage), Red) > 0);
        Assert.Equal(1, stage.VisibleGroups);
    });

    [Fact]
    public void PLT_006_a_slow_render_overtaken_by_a_newer_show_never_appears() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        var shown = new List<StageFrame>();
        stage.Swapped += (frame, _) => shown.Add(frame);
        using var gate = new ManualResetEventSlim();
        _ = thread.InvokeAsync(() => gate.Wait(5000)); // holds the render thread
        var (slow, newer) = (Numbered(1), Numbered(2));

        stage.Show(slow, ScreenState.Normal, Transition.Cut);
        stage.Show(newer, ScreenState.Normal, Transition.Cut);
        gate.Set();
        Dispatching.Until(() => shown.Count == 1);
        Dispatching.For(100);

        Assert.Single(shown);
        Assert.Same(Rendered(stage.Window, newer), shown[0].Slide);
    });

    [Fact]
    public void LIVE_018_black_overtakes_a_slow_render() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        using var gate = new ManualResetEventSlim();
        _ = thread.InvokeAsync(() => gate.Wait(5000));

        stage.Show(Numbered(1), ScreenState.Normal, Transition.Cut);
        stage.Show(null, ScreenState.Normal, Transition.Cut);
        gate.Set();
        Dispatching.For(200);

        Assert.True(stage.Showing.IsBlack);
    });

    [Fact]
    public void SAFE_006_a_failed_render_keeps_the_last_frame_and_reports_the_error() => OnUiThread(() =>
    {
        var window = NewWindow();
        var stage = new OutputStage(window);
        var errors = new List<Exception>();
        stage.RenderFailed += errors.Add;
        var good = Numbered(1);
        Shown(stage, good, ScreenState.Normal, Transition.Cut);

        stage.Show(Unrenderable(), ScreenState.Normal, Transition.Cut);
        Dispatching.Until(() => errors.Count > 0);

        Assert.Same(Rendered(window, good), stage.Showing.Slide);
    });

    [Fact]
    public void PLT_006_prepare_keeps_current_next_and_previous_rendered() => OnUiThread(() =>
    {
        var window = NewWindow();
        var stage = new OutputStage(window);
        var (current, next, previous, old) = (Numbered(1), Numbered(2), Numbered(3), Numbered(4));
        window.Keep(old);
        Shown(stage, current, ScreenState.Normal, Transition.Cut);

        stage.Prepare(next, previous);

        Assert.True(window.Holds(current));
        Assert.True(window.Holds(next));
        Assert.True(window.Holds(previous));
        Assert.False(window.Holds(old));
    });

    [Fact]
    public void PLT_006_resident_next_slide_waits_unseen_and_is_used_for_the_next_show() => OnUiThread(() =>
    {
        var window = NewWindow();
        var stage = new OutputStage(window, residentNext: true);
        var host = Hosted(stage);
        var (one, two) = (Numbered(1), Numbered(2));
        Shown(stage, one, ScreenState.Normal, Transition.Cut);

        stage.Prepare(two, null);
        Dispatching.Until(() => stage.Resident is not null);

        Assert.Same(Rendered(window, two), stage.Resident);
        Assert.Equal(1, stage.VisibleGroups); // resident is at opacity 0

        Shown(stage, two, ScreenState.Normal, new Transition(TimeSpan.FromMilliseconds(100)));

        Assert.Same(Rendered(window, two), stage.Showing.Slide);
        Assert.Equal(1, stage.ResidentHits);
        Assert.Equal(1, stage.VisibleGroups);
        host.Close();
    });

    [Fact]
    public void PLT_006_without_resident_next_nothing_is_held_in_the_stage() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        Shown(stage, Numbered(1), ScreenState.Normal, Transition.Cut);

        stage.Prepare(Numbered(2), null);
        Dispatching.For(200);

        Assert.Null(stage.Resident);
    });

    [Fact]
    public void LIVE_030_a_new_window_drops_the_old_frame_until_the_slide_is_sent_again() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        Shown(stage, Numbered(1), ScreenState.Normal, Transition.Cut);

        stage.Window = new PreRenderWindow(thread, images, new PixelSize(320, 240), CanvasAspect.Ratio4x3);

        Assert.True(stage.Showing.IsBlack);
        Shown(stage, Numbered(1), ScreenState.Normal, Transition.Cut);
        Assert.Equal(320, stage.Showing.Slide!.Text.PixelWidth);
    });

    [Fact]
    public void Frame_counter_counts_the_refresh_intervals_a_late_frame_skipped()
    {
        // 60 Hz: frames on time, then one 50 ms gap (two frames missed), then on time again.
        double[] times = [16.7, 33.3, 50.0, 100.0, 116.7];

        var stats = FrameCounter.Measure(times, from: 0, to: 120, refreshMs: 1000.0 / 60);

        Assert.Equal(5, stats.Frames);
        Assert.Equal(2, stats.Dropped);
        Assert.Equal(50.0, stats.LongestMs, 0.1);
    }

    private static RenderModel Countdown(string background = "#C00000") => Slide(Solid(background), Box(Main,
        [Para(new RenderTimerRun { TimerName = "Countdown", Style = Style(0.2), Reserve = "0:00", WarningThresholdSeconds = 60, WarningColorHex = "#FFFF00" })]));

    private static TimerValues Values(string text, bool warning = false) =>
        new([new KeyValuePair<string, TimerDisplay>("countdown", new TimerDisplay(text, warning, TimerState.Running))]);

    [Fact]
    public void TMR_010_LIVE_032_a_tick_redraws_only_the_slot_with_no_swap_and_no_fade() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        var swaps = 0;
        var redraws = 0;
        stage.Swapped += (_, _) => swaps++;
        stage.TimersRedrawn += _ => redraws++;
        stage.ShowTimers(Values("5:00"));
        Shown(stage, Countdown(), ScreenState.Normal, Transition.Cut);
        var slide = stage.Showing.Slide;
        Assert.Equal("5:00", stage.TimerTexts["Countdown"]);
        Assert.True(PixelsOtherThan(Snapshot(stage), Red) > 0, "the digits are drawn");

        stage.ShowTimers(Values("4:59"));
        stage.ShowTimers(Values("4:59"));

        Assert.Equal("4:59", stage.TimerTexts["Countdown"]);
        Assert.Equal(1, swaps);
        Assert.Equal(1, redraws); // the same value again draws nothing
        Assert.False(stage.IsFading);
        Assert.Same(slide, stage.Showing.Slide);
    });

    [Fact]
    public void TMR_006_the_warning_color_alone_redraws_the_slot() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        stage.ShowTimers(Values(":60"));
        Shown(stage, Countdown("#000000"), ScreenState.Normal, Transition.Cut);
        var redraws = 0;
        stage.TimersRedrawn += _ => redraws++;

        stage.ShowTimers(Values(":60", warning: true));

        Assert.Equal(1, redraws);
        Assert.True(PixelsOtherThan(Snapshot(stage), Colors.Black) > 0);
    });

    [Fact]
    public void LIVE_011_clear_hides_the_timer_with_the_text() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        stage.ShowTimers(Values("5:00"));

        Shown(stage, Countdown(), ScreenState.Clear, Transition.Cut);
        stage.ShowTimers(Values("4:59"));

        Assert.Equal(0, PixelsOtherThan(Snapshot(stage), Red));
    });

    [Fact]
    public void LIVE_032_a_fade_brings_the_incoming_slides_timer_already_drawn() => OnUiThread(() =>
    {
        var window = NewWindow();
        var stage = new OutputStage(window);
        var host = Hosted(stage);
        stage.ShowTimers(Values("2:00"));
        Shown(stage, Numbered(1), ScreenState.Normal, Transition.Cut);
        var countdown = Countdown();
        Rendered(window, countdown);

        stage.Show(countdown, ScreenState.Normal, new Transition(TimeSpan.FromMilliseconds(200)));
        Assert.True(stage.IsFading);
        Assert.Equal("2:00", stage.TimerTexts["Countdown"]);
        stage.ShowTimers(Values("1:59")); // a tick mid-fade redraws the fading-in slot
        Assert.Equal("1:59", stage.TimerTexts["Countdown"]);
        Dispatching.Until(() => !stage.IsFading);

        Assert.Equal("1:59", stage.TimerTexts["Countdown"]);
        host.Close();
    });

    [Fact]
    public void TMR_010_a_timer_the_values_dont_name_stays_empty() => OnUiThread(() =>
    {
        var stage = new OutputStage(NewWindow());
        stage.ShowTimers(new TimerValues([]));

        Shown(stage, Countdown(), ScreenState.Normal, Transition.Cut);

        Assert.Empty(stage.TimerTexts);
        Assert.Equal(0, PixelsOtherThan(Snapshot(stage), Red));
    });

    /// <summary>A slide the renderer refuses: a negative font size gives a negative line height.</summary>
    private static RenderModel Unrenderable() => Slide(Solid("#000000"), Box(Main, Lines("Broken", Style(size: -1)), lineSpacing: 2));
}
