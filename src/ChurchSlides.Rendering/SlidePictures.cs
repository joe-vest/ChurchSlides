using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Rendering;

/// <summary>
/// Slide pictures as JPEGs for programs (REM-014, C11.4 decisions 14 to 16), from the same renderer (SLD-026). Only the
/// JPEG bytes are kept, in a byte-capped cache keyed by <see cref="RenderModel"/> reference and size. One picture is made
/// at a time, so however many are asked for, at most one small job is ahead of the Output's on the render thread (PLT-006).
/// </summary>
public sealed class SlidePictures(RenderThread thread, ImageCache images, Thumbnails thumbnails, CanvasAspect aspect, long maxBytes)
{
    private const int JpegQuality = 85;
    private static readonly PixelSize MediumBounds = new(320, 200);

    // RenderModel is a record that compares by content: the cache must go by reference
    private readonly ByteCappedCache<RenderModel, byte[]> smalls = new(maxBytes / 4, b => b.Length, ReferenceEqualityComparer.Instance);
    private readonly ByteCappedCache<RenderModel, byte[]> mediums = new(maxBytes - (maxBytes / 4), b => b.Length, ReferenceEqualityComparer.Instance);
    private readonly SemaphoreSlim turn = new(1);

    /// <param name="medium">Fits 320×200; otherwise 160×100, made from the thumbnail Home shows.</param>
    /// <param name="cancel">Gives up a picture still waiting its turn.</param>
    public async Task<byte[]> GetAsync(RenderModel model, bool medium, CancellationToken cancel)
    {
        var cache = medium ? mediums : smalls;
        if (cache.TryGet(model, out var jpeg))
            return jpeg;

        await turn.WaitAsync(cancel).ConfigureAwait(false);
        try
        {
            if (cache.TryGet(model, out jpeg))
                return jpeg; // made while this one waited
            var picture = await (medium ? Thumbnails.RenderAsync(thread, images, model, MediumBounds, aspect) : thumbnails.GetAsync(model)).ConfigureAwait(false);
            jpeg = await thread.InvokeAsync(() => Encode(picture)).ConfigureAwait(false);
            cache.Add(model, jpeg);
            return jpeg;
        }
        finally
        {
            turn.Release();
        }
    }

    private static byte[] Encode(BitmapSource picture)
    {
        var encoder = new JpegBitmapEncoder { QualityLevel = JpegQuality };
        encoder.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(picture, PixelFormats.Bgr24, null, 0)));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }
}
