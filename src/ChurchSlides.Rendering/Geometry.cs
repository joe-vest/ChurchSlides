using System.Windows;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Rendering;

/// <summary>A size in device pixels.</summary>
public readonly record struct PixelSize(int Width, int Height);

/// <summary>Where the canvas and a background image go. Pure math (SLD-002, SLD-003, SLD-006).</summary>
public static class Placement
{
    public static double Ratio(CanvasAspect aspect) => aspect switch
    {
        CanvasAspect.Ratio16x9 => 16.0 / 9,
        CanvasAspect.Ratio4x3 => 4.0 / 3,
        _ => 16.0 / 10,
    };

    /// <summary>The canvas size in whole pixels: as large as fits the output at the canvas aspect.</summary>
    public static PixelSize CanvasSize(PixelSize output, CanvasAspect aspect)
    {
        var ratio = Ratio(aspect);
        return output.Width >= output.Height * ratio
            ? new PixelSize((int)Math.Round(output.Height * ratio), output.Height)
            : new PixelSize(output.Width, (int)Math.Round(output.Width / ratio));
    }

    /// <summary>The canvas rectangle in output pixels, centered: letterboxed or pillarboxed in black (SLD-002).</summary>
    public static Rect Canvas(PixelSize output, CanvasAspect aspect)
    {
        var size = CanvasSize(output, aspect);
        return new Rect((output.Width - size.Width) / 2, (output.Height - size.Height) / 2, size.Width, size.Height);
    }

    /// <summary>The image's rectangle relative to the canvas's top-left corner (SLD-006). Fill may extend past the canvas.</summary>
    public static Rect Background(PixelSize image, PixelSize canvas, BackgroundFit fit)
    {
        if (image.Width <= 0 || image.Height <= 0)
            return new Rect(0, 0, 0, 0);
        if (fit == BackgroundFit.Stretch)
            return new Rect(0, 0, canvas.Width, canvas.Height);

        var scaleX = (double)canvas.Width / image.Width;
        var scaleY = (double)canvas.Height / image.Height;
        var scale = fit == BackgroundFit.Fit ? Math.Min(scaleX, scaleY) : Math.Max(scaleX, scaleY);
        var width = image.Width * scale;
        var height = image.Height * scale;
        return new Rect((canvas.Width - width) / 2, (canvas.Height - height) / 2, width, height);
    }
}
