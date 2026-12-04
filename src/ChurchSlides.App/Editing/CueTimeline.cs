using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The cue editor's timeline (C4.2 decisions 2, 4, 7): the whole file, the parts outside the trim shaded, the Trim
/// markers, one marker per Cue with its label on one of two alternating rows, and the play head. One light element
/// drawn in <see cref="OnRender"/> (no element per marker); the play head is a child visual moved by a transform, so
/// the 30 ms position updates don't redraw the rest. A click away from the markers is a seek; a marker dragged and
/// released is reported once (AUD-009). The window sets the data and calls <see cref="InvalidateVisual"/>.
/// </summary>
public sealed class CueTimeline : FrameworkElement
{
    /// <summary>Space at each end so the end markers can be grabbed.</summary>
    public const double Inset = 8;

    /// <summary>How near the pointer must be to a marker to grab it.</summary>
    public const double GrabDistance = 5;

    /// <summary>A press that moves less than this is a click, not a drag.</summary>
    public const double DragThreshold = 3;

    public const double LabelRowHeight = 16;

    private static readonly Brush Track = Frozen(Color.FromRgb(0x2A, 0x2B, 0x2E));
    private static readonly Brush Shade = Frozen(Color.FromArgb(0xB0, 0x10, 0x10, 0x10));
    private static readonly Brush CueBrush = Frozen(Color.FromRgb(0x8A, 0xB4, 0xF8));
    private static readonly Brush DimBrush = Frozen(Color.FromRgb(0x5F, 0x63, 0x68));
    private static readonly Brush TrimBrush = Frozen(Color.FromRgb(0xFD, 0xD6, 0x63));
    private static readonly Brush HeadBrush = Frozen(Color.FromRgb(0xF2, 0x8B, 0x82));
    private static readonly Brush SelectedBrush = Brushes.White;
    private static readonly Typeface Face = new("Segoe UI");

    private readonly DrawingVisual head = new();
    private readonly TranslateTransform headAt = new();
    private Grab? grab;
    private Point pressedAt;
    private double dragX;
    private bool dragging;

    public CueTimeline()
    {
        head.Transform = headAt;
        AddVisualChild(head);
        ClipToBounds = true;
        Focusable = false;
        SizeChanged += (_, _) => DrawHead();
    }

    /// <summary>A click away from the markers: play from here (AUD-010).</summary>
    public event Action<TimeSpan>? Seeked;

    /// <summary>A Cue marker dropped (one undo step, AUD-009).</summary>
    public event Action<Id<Slide>, TimeSpan>? CueMoved;

    /// <summary>A Cue marker clicked without moving: select its row.</summary>
    public event Action<Id<Slide>>? CueClicked;

    public event Action<TimeSpan>? TrimStartMoved;

    public event Action<TimeSpan>? TrimEndMoved;

    /// <summary>The file's length; null draws an empty track and takes no clicks (decision 11).</summary>
    public TimeSpan? Length { get; set; }

    public TimeSpan? TrimStart { get; set; }

    public TimeSpan? TrimEnd { get; set; }

    public IReadOnlyList<TimelineCue> Markers { get; set; } = [];

    /// <summary>The selected row's slide, drawn brighter.</summary>
    public Id<Slide>? Selected { get; set; }

    /// <summary>The play head, shown while <see cref="IsPlaying"/>.</summary>
    public TimeSpan Position { get; private set; }

    public bool IsPlaying { get; private set; }

    /// <summary>Moves the play head without redrawing the timeline.</summary>
    public void SetPosition(TimeSpan position, bool playing)
    {
        Position = position;
        if (playing != IsPlaying)
        {
            IsPlaying = playing;
            head.Opacity = playing ? 1 : 0;
        }
        headAt.X = XOf(position);
    }

    // ---- Mapping ----

    private double TrackWidth => Math.Max(1, ActualWidth - 2 * Inset);

    /// <summary>The x of a file time (clamped to the file).</summary>
    public double XOf(TimeSpan time)
    {
        if (Length is not { Ticks: > 0 } length) return Inset;
        var fraction = Math.Clamp(time.Ticks / (double)length.Ticks, 0, 1);
        return Inset + fraction * TrackWidth;
    }

    /// <summary>The file time at an x (clamped to the file).</summary>
    public TimeSpan TimeAt(double x)
    {
        if (Length is not { } length) return TimeSpan.Zero;
        var fraction = Math.Clamp((x - Inset) / TrackWidth, 0, 1);
        return TimeSpan.FromTicks((long)Math.Round(fraction * length.Ticks));
    }

    /// <summary>The Cue labels in time order, alternating between the two rows so neighbours don't overlap (decision 2).</summary>
    public IReadOnlyList<(TimelineCue Cue, double X, int Row)> Labels() =>
        [.. Markers.OrderBy(m => m.Position).Select((m, i) => (m, XOf(m.Position), i % 2))];

    // ---- Pointer (the mouse handlers pass positions here, so tests can drive them) ----

    internal void Press(Point at)
    {
        if (Length is null) return;
        pressedAt = at;
        dragX = at.X;
        dragging = false;
        grab = Find(at.X);
        if (grab is null) Seeked?.Invoke(TimeAt(at.X));
    }

    internal void Drag(Point at)
    {
        if (grab is null) return;
        if (!dragging && Math.Abs(at.X - pressedAt.X) < DragThreshold) return;
        dragging = true;
        dragX = at.X;
        InvalidateVisual();
    }

    internal void Release(Point at)
    {
        if (grab is not { } released) return;
        grab = null;
        if (!dragging)
        {
            if (released.Cue is { } clicked) CueClicked?.Invoke(clicked);
            return;
        }
        dragging = false;
        var time = TimeAt(at.X);
        switch (released.Kind)
        {
            case GrabKind.Cue: CueMoved?.Invoke(released.Cue!.Value, time); break;
            case GrabKind.TrimStart: TrimStartMoved?.Invoke(time); break;
            case GrabKind.TrimEnd: TrimEndMoved?.Invoke(time); break;
        }
        InvalidateVisual();
    }

    /// <summary>The marker under x: the nearest Cue within reach, else a Trim marker.</summary>
    private Grab? Find(double x)
    {
        double Distance(TimelineCue m) => Math.Abs(XOf(m.Position) - x);
        if (Markers.Where(m => Distance(m) <= GrabDistance).MinBy(Distance) is { } cue) return new Grab(GrabKind.Cue, cue.SlideId);
        if (TrimStart is { } start && Math.Abs(XOf(start) - x) <= GrabDistance) return new Grab(GrabKind.TrimStart, null);
        if (TrimEnd is { } end && Math.Abs(XOf(end) - x) <= GrabDistance) return new Grab(GrabKind.TrimEnd, null);
        return null;
    }

    /// <summary>The left button pressed: a grabbed marker takes the mouse until the button comes up.</summary>
    internal void ButtonDown(Point at)
    {
        Press(at);
        if (grab is not null) CaptureMouse();
    }

    /// <summary>The left button released: the drag is applied before the capture goes, as losing it cancels a drag.</summary>
    internal void ButtonUp(Point at)
    {
        Release(at);
        ReleaseMouseCapture();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        ButtonDown(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var at = e.GetPosition(this);
        if (grab is not null)
            Drag(at);
        else
            Cursor = Length is not null && Find(at.X) is not null ? Cursors.SizeWE : null;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        ButtonUp(e.GetPosition(this));
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (grab is null || !dragging) return;
        grab = null; // capture taken away mid-drag: nothing changes
        dragging = false;
        InvalidateVisual();
    }

    // ---- Drawing ----

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index) => index == 0 ? head : throw new ArgumentOutOfRangeException(nameof(index));

    protected override void OnRender(DrawingContext dc)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        dc.DrawRectangle(Track, null, new Rect(0, 0, width, height));
        if (Length is null) return;

        var top = 2 * LabelRowHeight + 2;
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var trimStart = Dragged(GrabKind.TrimStart) ?? TrimStart;
        var trimEnd = Dragged(GrabKind.TrimEnd) ?? TrimEnd;
        var startX = trimStart is { } s ? XOf(s) : Inset;
        var endX = trimEnd is { } e ? XOf(e) : Inset + TrackWidth;
        dc.DrawRectangle(Shade, null, new Rect(0, 0, startX, height));
        dc.DrawRectangle(Shade, null, new Rect(endX, 0, Math.Max(0, width - endX), height));
        if (trimStart is not null) TrimMarker(dc, startX, top, height, "Start", leftOf: false, dpi);
        if (trimEnd is not null) TrimMarker(dc, endX, top, height, "End", leftOf: true, dpi);

        foreach (var (cue, x0, row) in Labels())
        {
            var x = grab is { Kind: GrabKind.Cue } g && dragging && g.Cue == cue.SlideId ? dragX : x0;
            var selected = cue.SlideId == Selected;
            var brush = selected ? SelectedBrush : cue.IsOutsideTrim ? DimBrush : CueBrush;
            var y = row * LabelRowHeight;
            dc.DrawLine(new Pen(brush, selected ? 2 : 1), new Point(x, y + 2), new Point(x, height));
            var text = new FormattedText(Label(cue), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Face, 11, brush, dpi)
            {
                MaxTextWidth = 120,
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
            };
            dc.DrawText(text, new Point(x + 3, y + 1));
        }
    }

    private static string Label(TimelineCue cue) => string.IsNullOrWhiteSpace(cue.Label)
        ? cue.Number.ToString(CultureInfo.CurrentCulture)
        : cue.Label;

    /// <summary>The time a Trim marker is being dragged to, held a second away from the other one (decision 7).</summary>
    private TimeSpan? Dragged(GrabKind kind)
    {
        if (grab?.Kind != kind || !dragging) return null;
        var at = TimeAt(dragX);
        return kind == GrabKind.TrimStart
            ? Min(at, (TrimEnd ?? Length!.Value) - AudioEditing.MinTrimLength)
            : Max(at, (TrimStart ?? TimeSpan.Zero) + AudioEditing.MinTrimLength);
    }

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;

    private static TimeSpan Max(TimeSpan a, TimeSpan b) => a > b ? a : b;

    private static void TrimMarker(DrawingContext dc, double x, double top, double height, string label, bool leftOf, double dpi)
    {
        dc.DrawLine(new Pen(TrimBrush, 2), new Point(x, top), new Point(x, height));
        var text = new FormattedText(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Face, 11, TrimBrush, dpi);
        dc.DrawText(text, new Point(leftOf ? x - text.Width - 3 : x + 3, height - text.Height - 2));
    }

    private void DrawHead()
    {
        using var dc = head.RenderOpen();
        dc.DrawRectangle(HeadBrush, null, new Rect(-1, 0, 2, Math.Max(0, ActualHeight)));
        headAt.X = XOf(Position);
        head.Opacity = IsPlaying ? 1 : 0;
    }

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private enum GrabKind { Cue, TrimStart, TrimEnd }

    private sealed record Grab(GrabKind Kind, Id<Slide>? Cue);
}
