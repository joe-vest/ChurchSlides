using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Editing;

/// <summary>
/// Moving and resizing boxes on an editor canvas (C11.3 decision 14), shared by the Show Editor and the Template Editor.
/// Every box gets a frame, an 8-px band around it that moves it; the selected one also gets eight square handles that
/// resize it. While dragging, the handles and whatever the window lays out through its follow callback (the outline,
/// the frame, the Text Box's editor) follow the mouse; the box itself changes once, on drop. Esc, or losing the mouse,
/// puts it back; a drag of under 2 px is a click. The math is in <see cref="BoxDrag"/>.
/// </summary>
internal sealed class BoxHandles
{
    private const double HandleSize = 8;
    private const double FrameWidth = 8;

    private static readonly Brush HandleFill = Frozen(Colors.White);
    private static readonly Brush HandleStroke = Frozen(Color.FromRgb(0x19, 0x67, 0xD2));

    private static readonly (BoxHandle Handle, double X, double Y, Cursor Cursor)[] Places =
    [
        (BoxHandle.TopLeft, 0, 0, Cursors.SizeNWSE),
        (BoxHandle.Top, 0.5, 0, Cursors.SizeNS),
        (BoxHandle.TopRight, 1, 0, Cursors.SizeNESW),
        (BoxHandle.Right, 1, 0.5, Cursors.SizeWE),
        (BoxHandle.BottomRight, 1, 1, Cursors.SizeNWSE),
        (BoxHandle.Bottom, 0.5, 1, Cursors.SizeNS),
        (BoxHandle.BottomLeft, 0, 1, Cursors.SizeNESW),
        (BoxHandle.Left, 0, 0.5, Cursors.SizeWE),
    ];

    private readonly Canvas overlay;
    private readonly Func<Size> canvas;
    private readonly List<(Rectangle Element, double X, double Y)> handles = [];
    private Selected? selected;
    private Drag? drag;

    /// <param name="overlay">The canvas the boxes are drawn on; it takes the mouse while a drag lasts.</param>
    /// <param name="canvas">The canvas size the fractions are measured in.</param>
    public BoxHandles(Canvas overlay, Func<Size> canvas)
    {
        this.overlay = overlay;
        this.canvas = canvas;
        overlay.MouseMove += OnMove;
        overlay.MouseLeftButtonUp += OnUp;
        overlay.LostMouseCapture += (_, _) => Cancel();
    }

    /// <summary>True while a drag is under way.</summary>
    public bool IsDragging => drag is { Started: true };

    /// <summary>The box at <paramref name="g"/> in canvas units.</summary>
    public Rect ToCanvas(RectRelative g)
    {
        var size = canvas();
        return new Rect(g.X * size.Width, g.Y * size.Height, g.Width * size.Width, g.Height * size.Height);
    }

    /// <summary>
    /// A box's frame. Pressing it runs <paramref name="select"/> (which selects the box and redraws, so <see cref="Select"/>
    /// is called for it), then starts a move of the box selected.
    /// </summary>
    public Rectangle AddFrame(RectRelative g, Action select, int zIndex)
    {
        var frame = new Rectangle { Stroke = Brushes.Transparent, StrokeThickness = FrameWidth, Cursor = Cursors.SizeAll };
        Lay(frame, Frame(ToCanvas(g)));
        Panel.SetZIndex(frame, zIndex);
        frame.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            var at = e.GetPosition(overlay);
            select();
            Begin(BoxHandle.Move, at);
        };
        overlay.Children.Add(frame);
        return frame;
    }

    /// <summary>
    /// The selected box: its eight handles at <paramref name="g"/>. <paramref name="dropped"/> gets the new geometry when a
    /// drag ends; false (the change was refused) puts everything back. <paramref name="follow"/> lays out the window's
    /// own elements of the box (in canvas units) during the drag and when it is put back. <paramref name="keepShape"/>:
    /// Shift on a corner keeps the box's shape (pictures).
    /// </summary>
    public void Select(RectRelative g, Func<RectRelative, bool> dropped, Action<Rect> follow, bool keepShape = false)
    {
        if (drag is not null) End();
        handles.Clear();
        selected = new Selected(g, dropped, follow, keepShape);
        foreach (var (handle, x, y, cursor) in Places)
        {
            var element = new Rectangle { Width = HandleSize, Height = HandleSize, Fill = HandleFill, Stroke = HandleStroke, StrokeThickness = 1, Cursor = cursor, Tag = handle };
            Panel.SetZIndex(element, 20);
            element.MouseLeftButtonDown += (_, e) =>
            {
                e.Handled = true;
                Begin(handle, e.GetPosition(overlay));
            };
            handles.Add((element, x, y));
            overlay.Children.Add(element);
        }
        LayHandles(ToCanvas(g));
    }

    /// <summary>No box is selected (the window cleared the canvas).</summary>
    public void Clear()
    {
        if (drag is not null) End();
        handles.Clear();
        selected = null;
    }

    /// <summary>Esc during a drag: the box goes back and nothing changes. False when no drag was under way.</summary>
    public bool Cancel()
    {
        if (drag is not { } current) return false;
        End();
        if (current.Started) Show(current.Box.Geometry);
        return current.Started;
    }

    /// <summary>The frame's rectangle: the band straddles the box's edge.</summary>
    public static Rect Frame(Rect r) => new(r.X - FrameWidth / 2, r.Y - FrameWidth / 2, r.Width + FrameWidth, r.Height + FrameWidth);

    /// <summary>Places <paramref name="element"/> over <paramref name="r"/> on the canvas.</summary>
    public static void Lay(FrameworkElement element, Rect r)
    {
        Canvas.SetLeft(element, r.X);
        Canvas.SetTop(element, r.Y);
        element.Width = Math.Max(1, r.Width);
        element.Height = Math.Max(1, r.Height);
    }

    private void Begin(BoxHandle handle, Point at)
    {
        if (selected is not { } box) return;
        drag = new Drag(box, handle, at);
        overlay.CaptureMouse();
    }

    private void OnMove(object sender, MouseEventArgs e)
    {
        if (drag is not { } current) return;
        var at = e.GetPosition(overlay);
        if (!current.Started && BoxDrag.IsClick(at.X - current.From.X, at.Y - current.From.Y)) return;
        current.Started = true;
        Show(current.Geometry = Dragged(current, at));
    }

    private void OnUp(object sender, MouseButtonEventArgs e)
    {
        if (drag is not { } current) return;
        End();
        if (!current.Started) return; // a click: the press already selected the box
        e.Handled = true;
        if (!current.Box.Dropped(current.Geometry)) Show(current.Box.Geometry);
    }

    private RectRelative Dragged(Drag current, Point at)
    {
        var size = canvas();
        var dx = (at.X - current.From.X) / Math.Max(1, size.Width);
        var dy = (at.Y - current.From.Y) / Math.Max(1, size.Height);
        var keepShape = current.Box.KeepShape && Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        return BoxDrag.Resize(current.Box.Geometry, current.Handle, dx, dy, keepShape);
    }

    /// <summary>Ends the drag first, so letting go of the mouse doesn't cancel it a second time.</summary>
    private void End()
    {
        drag = null;
        if (overlay.IsMouseCaptured) overlay.ReleaseMouseCapture();
    }

    private void Show(RectRelative g)
    {
        var r = ToCanvas(g);
        LayHandles(r);
        selected?.Follow(r);
    }

    private void LayHandles(Rect r)
    {
        var half = HandleSize / 2;
        foreach (var (element, x, y) in handles)
        {
            Canvas.SetLeft(element, r.X + x * r.Width - half);
            Canvas.SetTop(element, r.Y + y * r.Height - half);
        }
    }

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private sealed record Selected(RectRelative Geometry, Func<RectRelative, bool> Dropped, Action<Rect> Follow, bool KeepShape);

    private sealed class Drag(Selected box, BoxHandle handle, Point from)
    {
        public Selected Box { get; } = box;
        public BoxHandle Handle { get; } = handle;
        public Point From { get; } = from;
        public bool Started { get; set; }
        public RectRelative Geometry { get; set; } = box.Geometry;
    }
}
