using System.Windows;
using System.Windows.Media;

namespace ChurchSlides.Rendering;

/// <summary>
/// Composes a <see cref="RenderedSlide"/> into one visual, layer by layer: black, background, text
/// (FUT-003). The harness and thumbnails use it, and the Output uses the same layering.
/// </summary>
public static class SlideVisual
{
    private static readonly Pen SlotPen = Paint.Frozen(new Pen(Paint.Brush("#80FFFFFF"), 1) { DashStyle = DashStyles.Dash });

    /// <param name="showLiveSlots">Outline the Timer slots (for the harness; the Output draws digits there instead).</param>
    public static DrawingVisual Create(RenderedSlide slide, PixelSize output, bool showLiveSlots = false)
    {
        var visual = new DrawingVisual();
        using var dc = visual.RenderOpen();
        dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, output.Width, output.Height));

        dc.PushClip(new RectangleGeometry(slide.Canvas));
        dc.DrawRectangle(Paint.Frozen(new SolidColorBrush(slide.Background.Fill)), null, slide.Canvas);
        if (slide.Background.Image is { } image)
            dc.DrawImage(image, slide.Background.ImageRect);
        dc.Pop();

        dc.DrawImage(slide.Text, slide.Canvas);
        if (showLiveSlots)
        {
            foreach (var slot in slide.LiveSlots)
            {
                var r = slot.Bounds;
                r.Offset(slide.Canvas.X, slide.Canvas.Y);
                dc.DrawRectangle(null, SlotPen, r);
            }
        }
        return visual;
    }
}
