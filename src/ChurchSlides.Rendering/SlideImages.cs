using System.Collections.Immutable;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Rendering;

/// <summary>
/// The decoded images one slide needs: the background at canvas size and each picture at its box's size, in the order
/// of <see cref="RenderModel.Pictures"/> (SLD-031, C3.1M decision 6). Null is a missing or unreadable file.
/// </summary>
public sealed record SlideImages(BitmapSource? Background, ImmutableArray<BitmapSource?> Pictures)
{
    public static SlideImages None { get; } = new(null, []);

    /// <summary>The picture for <see cref="RenderModel.Pictures"/>[<paramref name="index"/>], or null when it isn't loaded.</summary>
    public BitmapSource? Picture(int index) => index < Pictures.Length ? Pictures[index] : null;

    /// <summary>Loads every image through the cache, in parallel. Never throws for a bad file (the cache gives Missing).</summary>
    public static async Task<SlideImages> LoadAsync(ImageCache cache, RenderModel model, PixelSize output, CanvasAspect aspect)
    {
        var canvas = Placement.CanvasSize(output, aspect);
        var background = model.Background is { Kind: MediaKind.Image, MediaPath: { } path }
            ? cache.GetAsync(path, canvas)
            : Task.FromResult(ImageResult.Missing);
        var pictures = model.Pictures.Select(p => cache.GetAsync(p.MediaPath, BoxSize(p.Geometry, canvas))).ToList();

        var all = await Task.WhenAll(pictures.Prepend(background)).ConfigureAwait(false);
        return new SlideImages(all[0].Image, [.. all.Skip(1).Select(r => r.Image)]);
    }

    /// <summary>A box's size in canvas pixels, at least one pixel each way.</summary>
    public static PixelSize BoxSize(RectRelative geometry, PixelSize canvas) => new(
        Math.Max(1, (int)Math.Round(geometry.Width * canvas.Width)),
        Math.Max(1, (int)Math.Round(geometry.Height * canvas.Height)));
}
