using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The move bar and resize grip of a box on an editor canvas: a detached Text Box in the Show editor (C2.3 decision 7)
/// and a Template Box in the Template editor (C3.1 decision 4). The box moves only when a drag ends, as one change.
/// </summary>
internal static class BoxHandles
{
    /// <summary>Adds the handles for <paramref name="r"/>; <paramref name="moved"/> gets the new rectangle (canvas units) when a drag ends.</summary>
    public static void Add(Canvas overlay, Rect r, Action<Rect> moved)
    {
        var move = new Thumb { Width = Math.Max(20, r.Width), Height = 8, Cursor = Cursors.SizeAll, Opacity = 0.7, ToolTip = "Drag to move" };
        var resize = new Thumb { Width = 12, Height = 12, Cursor = Cursors.SizeNWSE, ToolTip = "Drag to resize" };
        Panel.SetZIndex(move, 20);
        Panel.SetZIndex(resize, 20);
        Place(overlay, move, r.X, r.Y - 8);
        Place(overlay, resize, r.Right - 6, r.Bottom - 6);

        var dx = 0.0;
        var dy = 0.0;
        move.DragDelta += (_, e) =>
        {
            dx += e.HorizontalChange;
            dy += e.VerticalChange;
            Canvas.SetLeft(move, r.X + dx);
            Canvas.SetTop(move, r.Y - 8 + dy);
        };
        move.DragCompleted += (_, _) => moved(new Rect(r.X + dx, r.Y + dy, r.Width, r.Height));
        resize.DragDelta += (_, e) =>
        {
            dx += e.HorizontalChange;
            dy += e.VerticalChange;
            Canvas.SetLeft(resize, r.Right - 6 + dx);
            Canvas.SetTop(resize, r.Bottom - 6 + dy);
        };
        resize.DragCompleted += (_, _) => moved(new Rect(r.X, r.Y, Math.Max(10, r.Width + dx), Math.Max(10, r.Height + dy)));
    }

    private static void Place(Canvas overlay, UIElement element, double x, double y)
    {
        Canvas.SetLeft(element, x);
        Canvas.SetTop(element, y);
        overlay.Children.Add(element);
    }
}
