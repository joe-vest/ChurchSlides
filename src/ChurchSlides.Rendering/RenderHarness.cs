using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Rendering;

/// <summary>
/// Renders a slide headlessly, with no window (DEVELOPMENT-PLAN 1.6). <see cref="RenderTargetBitmap"/>
/// always draws in software, so results don't depend on the graphics card. Call on an STA thread.
/// </summary>
public static class RenderHarness
{
    public static BitmapSource Render(RenderModel model, PixelSize output, CanvasAspect aspect, SlideImages images)
    {
        var slide = SlideRenderer.Render(model, output, aspect, images);
        var bitmap = new RenderTargetBitmap(output.Width, output.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(SlideVisual.Create(slide, output, showLiveSlots: true));
        bitmap.Freeze();
        return bitmap;
    }

    public static void RenderToPng(RenderModel model, PixelSize output, CanvasAspect aspect, SlideImages images, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(Render(model, output, aspect, images)));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
