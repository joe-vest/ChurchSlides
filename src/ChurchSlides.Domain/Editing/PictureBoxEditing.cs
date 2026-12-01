using System.Collections.Immutable;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Editing;

/// <summary>
/// The Picture Box rules both editors share (SLD-032, SLD-033; C3.1M decision 11). Each returns the changed list.
/// An index outside the list throws. Boxes stay inside the canvas, at least <see cref="TemplateEditing.MinBoxSize"/> each way.
/// </summary>
public static class PictureBoxEditing
{
    /// <summary>The longer side of a new picture, as a fraction of the canvas (decision 8).</summary>
    public const double NewSize = 0.3;

    /// <summary>Adds a picture on top of the others (still below every Text Box).</summary>
    public static ImmutableArray<SlidePictureBox> Add(ImmutableArray<SlidePictureBox> boxes, SlidePictureBox box) =>
        boxes.Add(box with { Geometry = TemplateEditing.Clamp(box.Geometry) });

    /// <summary>Moves or resizes a picture, kept inside the canvas.</summary>
    public static ImmutableArray<SlidePictureBox> Move(ImmutableArray<SlidePictureBox> boxes, int index, RectRelative geometry) =>
        boxes.SetItem(index, At(boxes, index) with { Geometry = TemplateEditing.Clamp(geometry) });

    public static ImmutableArray<SlidePictureBox> SetFit(ImmutableArray<SlidePictureBox> boxes, int index, BackgroundFit fit) =>
        boxes.SetItem(index, At(boxes, index) with { Fit = fit });

    public static ImmutableArray<SlidePictureBox> Remove(ImmutableArray<SlidePictureBox> boxes, int index) => boxes.RemoveAt(index);

    /// <summary>
    /// A box centered on the canvas, shaped like the image on screen, as large as fits in <see cref="NewSize"/> of the
    /// canvas each way. <paramref name="canvasRatio"/> is width over height. An unknown image size gives a square.
    /// </summary>
    public static RectRelative NewGeometry(int imageWidth, int imageHeight, double canvasRatio)
    {
        var imageRatio = imageWidth > 0 && imageHeight > 0 ? (double)imageWidth / imageHeight : 1;
        var (width, height) = imageRatio >= canvasRatio
            ? (NewSize, NewSize * canvasRatio / imageRatio)
            : (NewSize * imageRatio / canvasRatio, NewSize);
        return new RectRelative((1 - width) / 2, (1 - height) / 2, width, height);
    }

    private static SlidePictureBox At(ImmutableArray<SlidePictureBox> boxes, int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, boxes.Length);
        return boxes[index];
    }
}
