using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Rendering;

/// <summary>
/// Small slide pictures for the operator's list (LIVE-004): about 160×100 at the canvas aspect,
/// from the same renderer (SLD-026) with a small decode of the background, kept in a byte-capped
/// cache keyed by <see cref="RenderModel"/> reference.
/// </summary>
public sealed class Thumbnails(RenderThread thread, ImageCache images, CanvasAspect aspect, long maxBytes)
{
    private static readonly PixelSize Bounds = new(160, 100);

    private readonly ByteCappedCache<RenderModel, BitmapSource> cache =
        new(maxBytes, b => (long)b.PixelWidth * b.PixelHeight * 4, ReferenceEqualityComparer.Instance);

    public long CachedBytes => cache.Bytes;

    public async Task<BitmapSource> GetAsync(RenderModel model)
    {
        if (cache.TryGet(model, out var thumbnail))
            return thumbnail;

        thumbnail = await RenderAsync(thread, images, model, Bounds, aspect).ConfigureAwait(false);
        cache.Add(model, thumbnail);
        return thumbnail;
    }

    /// <summary>One frozen picture of a slide, as large as fits <paramref name="bounds"/> at the canvas aspect.</summary>
    internal static async Task<BitmapSource> RenderAsync(RenderThread thread, ImageCache images, RenderModel model, PixelSize bounds, CanvasAspect aspect)
    {
        var size = Placement.CanvasSize(bounds, aspect);
        var slide = await PreRenderWindow.RenderAsync(thread, images, model, size, aspect).ConfigureAwait(false);
        return await thread.InvokeAsync(() =>
        {
            var bitmap = new RenderTargetBitmap(size.Width, size.Height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(SlideVisual.Create(slide, size));
            bitmap.Freeze();
            return (BitmapSource)bitmap;
        }).ConfigureAwait(false);
    }
}
