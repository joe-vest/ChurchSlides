using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using static ChurchSlides.Rendering.Tests.Models;

namespace ChurchSlides.Rendering.Tests;

/// <summary>The pictures programs ask for (C11.4 decisions 14 to 16).</summary>
public sealed class SlidePicturesTests : IDisposable
{
    private readonly TempFolders folders = new();
    private readonly RenderThread thread = new();
    private readonly ImageCache images;

    public SlidePicturesTests() => images = new ImageCache(folders.Cache, folders.Library, 48L << 20);

    public void Dispose()
    {
        thread.Dispose();
        folders.Dispose();
    }

    private SlidePictures New(CanvasAspect aspect = CanvasAspect.Ratio16x9, Thumbnails? thumbnails = null) =>
        new(thread, images, thumbnails ?? new Thumbnails(thread, images, aspect, 16L << 20), aspect, 4L << 20);

    private static RenderModel Numbered(int n) => Slide(Solid("#000040"), Box(Main, Lines($"Slide {n}")));

    private static BitmapFrame Decode(byte[] jpeg) =>
        new JpegBitmapDecoder(new MemoryStream(jpeg), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];

    [Theory]
    [InlineData(CanvasAspect.Ratio16x9, false, 160, 90)]
    [InlineData(CanvasAspect.Ratio16x9, true, 320, 180)]
    [InlineData(CanvasAspect.Ratio4x3, false, 133, 100)]
    [InlineData(CanvasAspect.Ratio4x3, true, 267, 200)]
    public async Task REM_014_both_sizes_are_jpegs_at_the_canvas_aspect(CanvasAspect aspect, bool medium, int width, int height)
    {
        var picture = Decode(await New(aspect).GetAsync(Slide(Solid("#FF0000")), medium, default));

        Assert.Equal((width, height), (picture.PixelWidth, picture.PixelHeight));
        Assert.True(TestImages.IsReddish(picture, width / 2, height / 2));
    }

    [Fact]
    public async Task REM_014_a_second_request_is_not_rendered_again()
    {
        var pictures = New();
        var model = Numbered(1);

        var medium = await pictures.GetAsync(model, true, default);
        var small = await pictures.GetAsync(model, false, default);

        Assert.Same(medium, await pictures.GetAsync(model, true, default));
        Assert.Same(small, await pictures.GetAsync(model, false, default));
        Assert.NotEqual(medium, small);
    }

    [Fact]
    public async Task REM_014_a_small_picture_starts_from_the_thumbnail_Home_has()
    {
        var thumbnails = new Thumbnails(thread, images, CanvasAspect.Ratio16x9, 16L << 20);

        await New(thumbnails: thumbnails).GetAsync(Numbered(1), false, default);
        Assert.Equal(160 * 90 * 4, thumbnails.CachedBytes);

        await New(thumbnails: thumbnails).GetAsync(Numbered(1), true, default);
        Assert.Equal(160 * 90 * 4, thumbnails.CachedBytes); // a medium one doesn't fill Home's cache
    }

    [Fact]
    public async Task REM_014_PLT_006_pictures_are_made_one_at_a_time_and_a_request_given_up_is_not_made()
    {
        // Each slide has its own background, so the image cache folder shows which pictures were started
        var models = Enumerable.Range(1, 5).Select(n =>
        {
            TestImages.Save(TestImages.Solid(400, 225, Color.FromRgb((byte)(n * 40), 0, 0)), folders.InLibrary($"media/{n}.png"), new PngBitmapEncoder());
            return Slide(new Background { Kind = MediaKind.Image, MediaPath = LibraryRelativePath.Create($"media/{n}.png"), Fit = BackgroundFit.Fill });
        }).ToList();
        int Started() => Directory.GetFiles(folders.Cache, "*.jpg").Length;
        using var release = new ManualResetEventSlim();
        var busy = thread.InvokeAsync(() => release.Wait(TimeSpan.FromSeconds(10)));
        using var left = new CancellationTokenSource();
        var pictures = New();

        var asked = models.Select((m, i) => pictures.GetAsync(m, true, i == 4 ? left.Token : default)).ToList();
        for (var i = 0; i < 250 && Started() == 0; i++)
            await Task.Delay(20);
        await Task.Delay(200);
        Assert.Equal(1, Started());
        await left.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => asked[4]);

        release.Set();
        Assert.True(await busy);
        await Task.WhenAll(asked.Take(4));
        Assert.Equal(4, Started());
    }

    [Fact]
    public async Task REM_014_a_failed_picture_does_not_hold_up_the_next()
    {
        var pictures = New();
        var broken = Slide(Solid("#000040"), Box(Main, Lines("x"))) with { TextBoxes = [null!] };

        await Assert.ThrowsAnyAsync<Exception>(() => pictures.GetAsync(broken, true, default));

        Assert.NotEmpty(await pictures.GetAsync(Numbered(1), true, default).WaitAsync(TimeSpan.FromSeconds(5)));
    }
}
