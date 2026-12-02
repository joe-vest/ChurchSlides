using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Timers;

namespace ChurchSlides.Rendering;

/// <summary>
/// One frame on the stage: a slide (with or without its text, LIVE-011), the logo (LIVE-012), or black (LIVE-010,
/// LIVE-018). Screen states are frames, so they are exclusive and fade with the same transition as slides (LIVE-032).
/// </summary>
public sealed record StageFrame(RenderedSlide? Slide, bool TextVisible, BackgroundLayer? Logo)
{
    public static readonly StageFrame Black = new(null, false, null);

    public bool IsBlack => Slide is null && Logo is null;

    public bool SameAs(StageFrame other) =>
        ReferenceEquals(Slide, other.Slide) && TextVisible == other.TextVisible && ReferenceEquals(Logo, other.Logo);
}

/// <summary>
/// Draws what <see cref="OutputDriver"/> sends: the Output, or a Preview (C2.2 decision 2). Bitmaps come from a
/// shared <see cref="PreRenderWindow"/>, so a slide change is a swap (PLT-006). Two slide groups for Cut and
/// crossfade (ARCH 7.1), plus, for the Output, a third holding the next slide unseen at opacity 0 so a fade needn't
/// upload it first (decision 9). The newest <see cref="Show"/> wins when renders finish out of order. A failed render
/// keeps the last frame and raises <see cref="RenderFailed"/> (ARCH 4.2). Lays out at output pixels inside a
/// <see cref="Viewbox"/>, so the Output shows the bitmaps 1:1 and a Preview scales them down. Use on the UI thread.
/// </summary>
public sealed class OutputStage : Viewbox, IOutputSurface
{
    private readonly Grid root = new() { Background = Brushes.Black };
    private readonly SlideGroup[] groups;
    private readonly bool residentNext;
    private readonly FrameCounter? frames;

    private PreRenderWindow window;
    private BackgroundLayer? logo;
    private RenderModel? current;      // kept rendered by Prepare, whatever the screen state
    private RenderModel? residentWanted;
    private SlideGroup front;
    private SlideGroup? outgoing;      // set while a fade runs
    private SlideGroup? resident;
    private TimerValues? timers;
    private int sequence;

    /// <param name="residentNext">Keep the next slide's layers in the stage at opacity 0 (decision 9, the Output only).</param>
    /// <param name="frames">Counts frames during fades for the readout (the Output only).</param>
    public OutputStage(PreRenderWindow window, bool residentNext = false, FrameCounter? frames = null)
    {
        this.window = window;
        this.residentNext = residentNext;
        this.frames = frames;
        Stretch = Stretch.Uniform;
        UseLayoutRounding = true;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.Linear);
        groups = [.. Enumerable.Range(0, residentNext ? 3 : 2).Select(_ => new SlideGroup())];
        foreach (var g in groups)
            root.Children.Add(g);
        Child = root;
        front = groups[0];
        Resize();
    }

    /// <summary>A render failed; the last frame stays (ARCH 4.2). The App logs it.</summary>
    public event Action<Exception>? RenderFailed;

    /// <summary>A frame went on (a Cut, or a fade's start), with the time from <see cref="Show"/> (PLT-006, logged).</summary>
    public event Action<StageFrame, TimeSpan>? Swapped;

    /// <summary>Timer slots were redrawn, with the time it took (C5.1 decision 4: the App logs it when over 10 ms).</summary>
    public event Action<TimeSpan>? TimersRedrawn;

    /// <summary>The pre-render window for the current output size. Setting a new one drops the frame to black until the driver re-sends.</summary>
    public PreRenderWindow Window
    {
        get => window;
        set
        {
            window = value;
            sequence++; // pending renders were for the old size
            FinishFade();
            foreach (var g in groups)
                g.Release();
            resident = null;
            residentWanted = null;
            front.Set(StageFrame.Black, window, opacity: 1, timers);
            Resize();
        }
    }

    /// <summary>What is on screen, or fading in.</summary>
    public StageFrame Showing => front.Frame;

    public bool IsFading => outgoing is not null;

    /// <summary>The slide waiting unseen (decision 9), or null.</summary>
    public RenderedSlide? Resident => resident?.Frame.Slide;

    /// <summary>Shows that used the resident group.</summary>
    public int ResidentHits { get; private set; }

    /// <summary>Slide groups on screen, not counting the unseen resident one.</summary>
    public int VisibleGroups => groups.Count(g => g.Visibility == Visibility.Visible && g != resident);

    /// <summary>The Logo screen's layer (from <see cref="LogoLayer"/>). Null shows black (LIVE-012).</summary>
    public void SetLogo(BackgroundLayer? layer) => logo = layer;

    /// <summary>
    /// Redraws the Timer slots whose text or color changed, in every group holding a slide (on screen, fading or
    /// resident), with no swap and no fade (TMR-010, LIVE-032).
    /// </summary>
    public void ShowTimers(TimerValues timers)
    {
        this.timers = timers;
        var started = Stopwatch.GetTimestamp();
        var redrawn = groups.Sum(g => g.DrawTimers(timers));
        if (redrawn > 0)
            TimersRedrawn?.Invoke(Stopwatch.GetElapsedTime(started));
    }

    /// <summary>The Timer values drawn in the frame on screen, by Timer name (for tests).</summary>
    public IReadOnlyDictionary<string, string> TimerTexts => front.TimerTexts;

    public void Show(RenderModel? slide, ScreenState screen, Transition transition)
    {
        var mine = ++sequence;
        var started = Stopwatch.GetTimestamp();
        current = slide;

        if (slide is null || screen == ScreenState.Black)
        {
            Present(StageFrame.Black, transition, started);
            return;
        }
        if (screen == ScreenState.Logo)
        {
            Present(logo is null ? StageFrame.Black : new StageFrame(null, false, logo), transition, started);
            return;
        }

        var textVisible = screen != ScreenState.Clear;
        var task = window.GetAsync(slide);
        if (task.IsCompleted)
        {
            Rendered(task, textVisible, transition, started);
            return;
        }
        task.ContinueWith(_ => Dispatcher.BeginInvoke(() =>
        {
            if (mine == sequence)
                Rendered(task, textVisible, transition, started);
        }), TaskScheduler.Default);
    }

    public void Prepare(RenderModel? next, RenderModel? previous)
    {
        window.Keep(current, next, previous);
        if (!residentNext)
            return;

        residentWanted = next;
        if (next is null)
        {
            ReleaseResident();
            return;
        }
        var task = window.GetAsync(next);
        var forWindow = window;
        task.ContinueWith(_ => Dispatcher.BeginInvoke(() =>
        {
            if (ReferenceEquals(residentWanted, next) && ReferenceEquals(window, forWindow) && task.IsCompletedSuccessfully)
                LoadResident(task.Result);
        }), TaskScheduler.Default);
    }

    private void Rendered(Task<RenderedSlide> task, bool textVisible, Transition transition, long started)
    {
        if (task.IsCompletedSuccessfully)
            Present(new StageFrame(task.Result, textVisible, null), transition, started);
        else
            RenderFailed?.Invoke(task.Exception?.GetBaseException() ?? new TaskCanceledException());
    }

    private void Present(StageFrame frame, Transition transition, long started)
    {
        FinishFade();
        if (frame.SameAs(front.Frame))
            return;

        var incoming = resident is { } r && frame.Slide is { } s && ReferenceEquals(r.Frame.Slide, s)
            ? r
            : groups.First(g => g != front && g != resident);
        if (incoming == resident)
        {
            resident = null;
            ResidentHits++;
        }

        var previous = front;
        front = incoming;
        Panel.SetZIndex(incoming, 2);
        Panel.SetZIndex(previous, 1);
        Swapped?.Invoke(frame, Stopwatch.GetElapsedTime(started));

        if (transition.Duration <= TimeSpan.Zero)
        {
            incoming.Set(frame, window, opacity: 1, timers);
            previous.Release();
            ApplyResident();
            return;
        }

        incoming.Set(frame, window, opacity: 0, timers);
        outgoing = previous;
        frames?.Begin();
        var animation = new DoubleAnimation(0, 1, transition.Duration);
        animation.Completed += (_, _) =>
        {
            if (outgoing == previous && front == incoming)
                FinishFade();
        };
        incoming.BeginAnimation(OpacityProperty, animation);
    }

    /// <summary>Ends a running fade at once: the incoming frame fully on, the outgoing released.</summary>
    private void FinishFade()
    {
        if (outgoing is not { } old)
            return;
        outgoing = null;
        frames?.End();
        front.BeginAnimation(OpacityProperty, null);
        front.Opacity = 1;
        old.Release();
        ApplyResident();
    }

    private void LoadResident(RenderedSlide slide)
    {
        if (ReferenceEquals(front.Frame.Slide, slide))
        {
            ReleaseResident(); // already on screen
            return;
        }
        if (IsFading)
            return; // ApplyResident runs when the fade ends
        resident ??= groups.First(g => g != front);
        Panel.SetZIndex(resident, 0);
        resident.Set(new StageFrame(slide, true, null), window, opacity: 0, timers);
    }

    /// <summary>After a swap: loads the wanted next slide if it is rendered.</summary>
    private void ApplyResident()
    {
        if (residentWanted is { } next && window.Holds(next) && window.GetAsync(next) is { IsCompletedSuccessfully: true } task)
            LoadResident(task.Result);
    }

    private void ReleaseResident()
    {
        resident?.Release();
        resident = null;
    }

    private void Resize()
    {
        root.Width = window.Output.Width;
        root.Height = window.Output.Height;
    }

    /// <summary>
    /// One frame's layers at output pixels: black, background clipped to the canvas, text, and the live layer of Timer
    /// slots above the text, which Clear hides with it (LIVE-011) and a fade carries with it.
    /// </summary>
    private sealed class SlideGroup : Canvas
    {
        private readonly Canvas background = new();
        private readonly Rectangle fill = new();
        private readonly Image image = new() { Stretch = Stretch.Fill };
        private readonly Image text = new() { Stretch = Stretch.Fill };
        private readonly Canvas live = new();
        private readonly List<SlotView> slots = [];

        public SlideGroup()
        {
            background.Children.Add(fill);
            background.Children.Add(image);
            Children.Add(background);
            Children.Add(text);
            Children.Add(live);
            Release();
        }

        public StageFrame Frame { get; private set; } = StageFrame.Black;

        /// <summary>Each slot's drawn text, by Timer name.</summary>
        public IReadOnlyDictionary<string, string> TimerTexts => slots
            .Where(s => s.Drawn is not null)
            .ToDictionary(s => s.Slot.Timer.TimerName, s => s.Drawn!.Value.Text, StringComparer.OrdinalIgnoreCase);

        /// <summary>Redraws the slots whose text or color changed; returns how many were drawn.</summary>
        public int DrawTimers(TimerValues? values)
        {
            if (values is null || Frame.Slide is not { } slide)
                return 0;
            var count = 0;
            foreach (var view in slots)
            {
                var display = values.Find(view.Slot.Timer.TimerName);
                (string, string)? wanted = display is null ? null : (display.Text, TimerSlot.ColorOf(view.Slot, display));
                if (wanted == view.Drawn)
                    continue;
                view.Drawn = wanted;
                var drawnSlot = display is null ? null : TimerSlot.Draw(view.Slot, display, slide.Canvas.Height);
                view.Image.Source = drawnSlot?.Bitmap;
                if (drawnSlot is not null)
                    Place(view.Image, drawnSlot.Place);
                count++;
            }
            return count;
        }

        public void Set(StageFrame frame, PreRenderWindow window, double opacity, TimerValues? timers)
        {
            Frame = frame;
            Width = window.Output.Width;
            Height = window.Output.Height;
            Background = Brushes.Black;

            var layer = frame.Slide?.Background ?? frame.Logo;
            var canvas = frame.Slide?.Canvas ?? Placement.Canvas(window.Output, window.Aspect);
            if (layer is null)
            {
                background.Visibility = Visibility.Collapsed;
                image.Source = null;
            }
            else
            {
                background.Visibility = Visibility.Visible;
                background.Clip = new RectangleGeometry(canvas);
                Place(fill, canvas);
                fill.Fill = Paint.Frozen(new SolidColorBrush(layer.Fill));
                image.Source = layer.Image;
                if (layer.Image is not null)
                    Place(image, layer.ImageRect);
            }

            text.Source = frame.Slide?.Text;
            text.Visibility = frame.Slide is not null && frame.TextVisible ? Visibility.Visible : Visibility.Collapsed;
            if (frame.Slide is { } slide)
                Place(text, slide.Canvas);

            ClearSlots();
            live.Visibility = text.Visibility;
            if (frame.Slide is { } withSlots && !withSlots.LiveSlots.IsEmpty)
            {
                Place(live, withSlots.Canvas);
                foreach (var slot in withSlots.LiveSlots)
                {
                    var view = new SlotView(slot);
                    slots.Add(view);
                    live.Children.Add(view.Image);
                }
                DrawTimers(timers);
            }

            BeginAnimation(OpacityProperty, null);
            Opacity = opacity;
            Visibility = Visibility.Visible;
        }

        /// <summary>Hides the group and drops its bitmaps, so only the pre-render window holds slides.</summary>
        public void Release()
        {
            BeginAnimation(OpacityProperty, null);
            Visibility = Visibility.Collapsed;
            Opacity = 0;
            image.Source = null;
            text.Source = null;
            ClearSlots();
            Frame = StageFrame.Black;
        }

        private void ClearSlots()
        {
            slots.Clear();
            live.Children.Clear();
        }

        /// <summary>One Timer slot's image and the text and color it shows now.</summary>
        private sealed class SlotView(LiveSlot slot)
        {
            public LiveSlot Slot { get; } = slot;
            public Image Image { get; } = new() { Stretch = Stretch.Fill };
            public (string Text, string Color)? Drawn { get; set; }
        }

        private static void Place(FrameworkElement element, Rect rect)
        {
            SetLeft(element, rect.X);
            SetTop(element, rect.Y);
            element.Width = rect.Width;
            element.Height = rect.Height;
        }
    }
}
