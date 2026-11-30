using System.Windows;
using System.Windows.Media;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Rendering;

/// <summary>The Logo screen (LIVE-012): the Library's logo fitted in the canvas on black. No logo set, or a missing file, shows black.</summary>
public static class LogoLayer
{
    /// <returns>A layer drawn like a background. <see cref="BackgroundLayer.Missing"/> is set when a logo is set but its file can't be read (LIB-011).</returns>
    public static async Task<BackgroundLayer> GetAsync(ImageCache images, LibraryRelativePath? logo, PixelSize output, CanvasAspect aspect)
    {
        if (logo is not { } path)
            return new BackgroundLayer(Colors.Black, null, Rect.Empty, false);

        var image = (await images.GetAsync(path, Placement.CanvasSize(output, aspect)).ConfigureAwait(false)).Image;
        if (image is null)
            return new BackgroundLayer(Colors.Black, null, Rect.Empty, true);

        var fitted = new Background { Kind = MediaKind.Image, MediaPath = path, Fit = BackgroundFit.Fit };
        return BackgroundLayer.For(fitted, image, Placement.Canvas(output, aspect));
    }
}
