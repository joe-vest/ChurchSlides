using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Editing;

/// <summary>What a drag on a selected box holds: its frame (a move) or one of its eight handles (C11.3 decision 14).</summary>
public enum BoxHandle { Move, TopLeft, Top, TopRight, Right, BottomRight, Bottom, BottomLeft, Left }

/// <summary>
/// The math of moving and resizing a box on an editor canvas (C11.3 decision 14), in canvas fractions: the box stays
/// inside the canvas and at least <see cref="MinSize"/> each way, as <see cref="TemplateEditing.Clamp"/> keeps it.
/// </summary>
public static class BoxDrag
{
    public const double MinSize = TemplateEditing.MinBoxSize;

    /// <summary>A drag shorter than this many pixels each way is a click, not a move.</summary>
    public const double ClickPixels = 2;

    public static bool IsClick(double dxPixels, double dyPixels) => Math.Abs(dxPixels) < ClickPixels && Math.Abs(dyPixels) < ClickPixels;

    /// <summary>The box moved by (<paramref name="dx"/>, <paramref name="dy"/>), its size kept.</summary>
    public static RectRelative Move(RectRelative start, double dx, double dy) =>
        start with { X = Within(start.X + dx, 0, 1 - start.Width), Y = Within(start.Y + dy, 0, 1 - start.Height) };

    /// <summary>
    /// The box with the sides <paramref name="handle"/> holds moved by the drag. With <paramref name="keepShape"/> a corner
    /// scales the box about the opposite corner (Shift on a picture); a side handle ignores it.
    /// </summary>
    public static RectRelative Resize(RectRelative start, BoxHandle handle, double dx, double dy, bool keepShape = false)
    {
        if (handle == BoxHandle.Move) return Move(start, dx, dy);
        var h = handle is BoxHandle.TopLeft or BoxHandle.Left or BoxHandle.BottomLeft ? -1 : handle is BoxHandle.TopRight or BoxHandle.Right or BoxHandle.BottomRight ? 1 : 0;
        var v = handle is BoxHandle.TopLeft or BoxHandle.Top or BoxHandle.TopRight ? -1 : handle is BoxHandle.BottomLeft or BoxHandle.Bottom or BoxHandle.BottomRight ? 1 : 0;
        double left = start.X, top = start.Y, right = start.X + start.Width, bottom = start.Y + start.Height;

        if (keepShape && h != 0 && v != 0)
        {
            var width = Math.Max(start.Width, 1e-9);
            var height = Math.Max(start.Height, 1e-9);
            var scale = Math.Max((width + h * dx) / width, (height + v * dy) / height);
            var most = Math.Min((h > 0 ? 1 - left : right) / width, (v > 0 ? 1 - top : bottom) / height);
            var least = Math.Max(MinSize / width, MinSize / height);
            scale = Within(scale, least, Math.Max(least, most));
            width *= scale;
            height *= scale;
            return new RectRelative(h > 0 ? left : right - width, v > 0 ? top : bottom - height, width, height);
        }

        if (h < 0) left = Within(left + dx, 0, right - MinSize);
        if (h > 0) right = Within(right + dx, left + MinSize, 1);
        if (v < 0) top = Within(top + dy, 0, bottom - MinSize);
        if (v > 0) bottom = Within(bottom + dy, top + MinSize, 1);
        return new RectRelative(left, top, right - left, bottom - top);
    }

    /// <summary>Like <see cref="Math.Clamp(double, double, double)"/>, but the low end wins when the range is empty.</summary>
    private static double Within(double value, double low, double high) => Math.Max(low, Math.Min(value, high));
}
