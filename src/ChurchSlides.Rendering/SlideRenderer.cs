using System.Collections.Immutable;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Rendering;

/// <summary>
/// The background layer: a fill for the canvas and, for an image, the decoded image and where it
/// goes (in output pixels; Fill may extend past the canvas, so draw it clipped to the canvas). Not a
/// second full-size bitmap (C2.1 decision 1).
/// </summary>
public sealed record BackgroundLayer(Color Fill, BitmapSource? Image, Rect ImageRect, bool Missing)
{
    /// <summary>Shown for a missing or unreadable image (LIB-011). Not black, so it can't be taken for the Black button.</summary>
    public static readonly Color MissingFill = Color.FromRgb(0x20, 0x20, 0x20);

    public static BackgroundLayer For(Background background, BitmapSource? image, Rect canvas)
    {
        if (background.Kind != MediaKind.Image)
            return new(Paint.Color(background.ColorHex, Colors.Black), null, Rect.Empty, false);
        if (image is null)
            return new(MissingFill, null, Rect.Empty, true);

        var rect = Placement.Background(new PixelSize(image.PixelWidth, image.PixelHeight), new PixelSize((int)canvas.Width, (int)canvas.Height), background.Fit);
        rect.Offset(canvas.X, canvas.Y);
        return new(Colors.Black, image, rect, false);
    }
}

/// <summary>
/// One slide ready to show: layers kept apart so Clear can hide the text and keep the background
/// (LIVE-011) and a video layer can be added later (FUT-003).
/// </summary>
/// <param name="Canvas">The canvas rectangle in output pixels (SLD-002).</param>
/// <param name="Text">Canvas-sized, transparent, frozen.</param>
/// <param name="LiveSlots">Timer slots in canvas pixels.</param>
/// <param name="Overflowing">Text Boxes whose text doesn't fit (SLD-028). Null is the copyright box.</param>
public sealed record RenderedSlide(
    Rect Canvas,
    BackgroundLayer Background,
    BitmapSource Text,
    ImmutableArray<LiveSlot> LiveSlots,
    ImmutableArray<Id<SlideTextBox>?> Overflowing);

/// <summary>Turns a resolved <see cref="RenderModel"/> into a <see cref="RenderedSlide"/>. Call on an STA thread (the render thread, ARCH 4.1).</summary>
public static class SlideRenderer
{
    private static readonly Brush MissingBrush = Paint.Frozen(new SolidColorBrush(BackgroundLayer.MissingFill));

    public static RenderedSlide Render(RenderModel model, PixelSize output, CanvasAspect aspect, SlideImages images)
    {
        var canvasRect = Placement.Canvas(output, aspect);
        var canvas = new PixelSize((int)canvasRect.Width, (int)canvasRect.Height);
        var boxes = model.TextBoxes.Select(b => TextLayout.Layout(b, canvas)).ToList();

        var visual = new ContainerVisual();
        if (!model.Pictures.IsEmpty)
            visual.Children.Add(Pictures(model.Pictures, images, canvas));
        foreach (var box in boxes)
        {
            var boxVisual = new DrawingVisual { Effect = ShadowEffect(box.Box.Shadow, canvas.Height) };
            var pen = OutlinePen(box.Box.Outline, canvas.Height);
            using (var dc = boxVisual.RenderOpen())
            {
                foreach (var paragraph in box.Paragraphs)
                {
                    if (paragraph.Marker is { } marker) DrawText(dc, marker, paragraph.MarkerOrigin, pen);
                    DrawText(dc, paragraph.Text, paragraph.Origin, paragraph.HasTimer ? null : pen);
                }
            }
            visual.Children.Add(boxVisual);
        }
        var text = new RenderTargetBitmap(Math.Max(1, canvas.Width), Math.Max(1, canvas.Height), 96, 96, PixelFormats.Pbgra32);
        text.Render(visual);
        text.Freeze();

        return new RenderedSlide(
            canvasRect,
            BackgroundLayer.For(model.Background, images.Background, canvasRect),
            text,
            [.. boxes.SelectMany(b => b.LiveSlots)],
            [.. boxes.Where(b => b.Overflows).Select(b => b.Box.SourceId)]);
    }

    /// <summary>
    /// SLD-030, decisions 2 and 5: pictures go into the text layer under every Text Box (so Clear hides them too), each
    /// placed in its box as a background is in the canvas and clipped to the box. A missing one is the missing grey.
    /// </summary>
    private static DrawingVisual Pictures(ImmutableArray<RenderPicture> pictures, SlideImages images, PixelSize canvas)
    {
        var visual = new DrawingVisual();
        using var dc = visual.RenderOpen();
        for (var i = 0; i < pictures.Length; i++)
        {
            var g = pictures[i].Geometry;
            var size = SlideImages.BoxSize(g, canvas);
            var box = new Rect(Math.Round(g.X * canvas.Width), Math.Round(g.Y * canvas.Height), size.Width, size.Height);
            if (images.Picture(i) is not { } image)
            {
                dc.DrawRectangle(MissingBrush, null, box);
                continue;
            }

            var rect = Placement.Background(new PixelSize(image.PixelWidth, image.PixelHeight), size, pictures[i].Fit);
            rect.Offset(box.X, box.Y);
            dc.PushClip(new RectangleGeometry(box));
            dc.DrawImage(image, rect);
            dc.Pop();
        }
        return visual;
    }

    /// <summary>
    /// Draws text, outlined when <paramref name="outline"/> is given (SLD-025a, decision 2): the letters' geometry
    /// stroked first, then the text on top, so the fill covers the inner half of the stroke and the outline sits outside
    /// the letters. Geometry, not an effect (ARCH 7).
    /// </summary>
    internal static void DrawText(DrawingContext dc, FormattedText text, Point origin, Pen? outline)
    {
        if (outline is not null)
            dc.DrawGeometry(null, outline, text.BuildGeometry(origin));
        dc.DrawText(text, origin);
    }

    /// <summary>
    /// The pen for an outline <see cref="Outline.Thickness"/> wide outside the letters: twice that wide, since the fill
    /// covers its inner half. Round joins, so corners don't spike. Frozen. Null without an outline.
    /// </summary>
    internal static Pen? OutlinePen(Outline? outline, double canvasHeight)
    {
        if (outline is null || outline.Thickness <= 0) return null;
        return Paint.Frozen(new Pen(Paint.Brush(outline.ColorHex), 2 * outline.Thickness * canvasHeight) { LineJoin = PenLineJoin.Round });
    }

    /// <summary>
    /// SLD-025: drawn into the text layer here, at pre-render, so a fade costs nothing more. Offsets and blur are fractions
    /// of canvas height; the color's alpha is the shadow's opacity.
    /// </summary>
    internal static DropShadowEffect? ShadowEffect(Shadow? shadow, int canvasHeight)
    {
        if (shadow is null) return null;
        var color = Paint.Color(shadow.ColorHex, Colors.Black);
        var effect = new DropShadowEffect
        {
            Color = Color.FromRgb(color.R, color.G, color.B),
            Opacity = color.A / 255.0,
            ShadowDepth = Math.Sqrt((shadow.OffsetX * shadow.OffsetX) + (shadow.OffsetY * shadow.OffsetY)) * canvasHeight,
            Direction = Math.Atan2(-shadow.OffsetY, shadow.OffsetX) * 180 / Math.PI, // WPF angles turn anticlockwise from the right
            BlurRadius = shadow.Blur * canvasHeight,
            RenderingBias = RenderingBias.Quality,
        };
        effect.Freeze();
        return effect;
    }
}
