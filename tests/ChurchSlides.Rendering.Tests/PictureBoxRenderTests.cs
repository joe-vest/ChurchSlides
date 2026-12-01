using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using static ChurchSlides.Rendering.Tests.Models;

namespace ChurchSlides.Rendering.Tests;

/// <summary>Picture Boxes in the renderer and the image loading (C3.1Ma: SLD-030, SLD-031; decisions 2, 5, 6, 7).</summary>
public sealed class PictureBoxRenderTests : IDisposable
{
    // A 1440×900 output is exactly a 16:10 canvas, so canvas pixels are output pixels.
    private static readonly PixelSize Output = new(1440, 900);

    // 0.2 × 1440 = 288 wide, 0.4 × 900 = 360 tall: a box taller than wide.
    private static readonly RectRelative Tall = new(0.1, 0.1, 0.2, 0.4);
    private static readonly Rect TallPixels = new(144, 90, 288, 360);

    private readonly TempFolders folders = new();

    public void Dispose() => folders.Dispose();

    private static RenderModel WithPictures(Background background, IEnumerable<RenderPicture> pictures, params RenderTextBox[] boxes) =>
        Slide(background, boxes) with { Pictures = [.. pictures] };

    private static RenderPicture Pic(RectRelative geometry, BackgroundFit fit = BackgroundFit.Fit, string file = "media/images/logo.png") =>
        new(geometry, LibraryRelativePath.Create(file), fit);

    private static RenderedSlide Render(RenderModel model, params BitmapSource?[] pictures) =>
        SlideRenderer.Render(model, Output, CanvasAspect.Ratio16x10, new SlideImages(null, [.. pictures]));

    private static Color Pixel(BitmapSource bitmap, double x, double y)
    {
        var bgra = new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        var pixel = new byte[4];
        bgra.CopyPixels(new Int32Rect((int)x, (int)y, 1, 1), pixel, 4, 0);
        return Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
    }

    private static void AssertNear(Color expected, Color actual, int tolerance = 6) =>
        Assert.True(
            Math.Abs(expected.A - actual.A) <= tolerance && Math.Abs(expected.R - actual.R) <= tolerance
            && Math.Abs(expected.G - actual.G) <= tolerance && Math.Abs(expected.B - actual.B) <= tolerance,
            $"expected {expected}, got {actual}");

    // A 200×100 image, red left half and blue right half.
    private static BitmapSource Wide() => TestImages.Halves(200, 100, Colors.Red, Colors.Blue);

    // ---- Fit, Fill and Stretch inside the box (decision 5) ----

    [Fact]
    public void SLD_030_fit_keeps_the_whole_picture_centered_in_the_box_and_leaves_the_rest_clear()
    {
        Sta.Run(() =>
        {
            var text = Render(WithPictures(Solid("#000000"), [Pic(Tall)]), Wide()).Text;

            // Fit: 288 wide → 144 tall, centered: rows 198..342.
            AssertNear(Colors.Red, Pixel(text, TallPixels.X + 10, 270));
            AssertNear(Colors.Blue, Pixel(text, TallPixels.Right - 10, 270));
            Assert.Equal(0, Pixel(text, TallPixels.X + 10, TallPixels.Y + 20).A); // above the picture, inside the box
        });
    }

    [Fact]
    public void SLD_030_fill_covers_the_box_and_is_clipped_to_it()
    {
        Sta.Run(() =>
        {
            var text = Render(WithPictures(Solid("#000000"), [Pic(Tall, BackgroundFit.Fill)]), Wide()).Text;

            // Fill: 360 tall → 720 wide, centered on the box: the box shows the middle, red then blue.
            AssertNear(Colors.Red, Pixel(text, TallPixels.X + 10, TallPixels.Y + 10));
            AssertNear(Colors.Blue, Pixel(text, TallPixels.Right - 10, TallPixels.Bottom - 10));
            Assert.Equal(0, Pixel(text, TallPixels.X - 5, 270).A); // nothing spills left
            Assert.Equal(0, Pixel(text, TallPixels.Right + 5, 270).A); // or right
        });
    }

    [Fact]
    public void SLD_030_stretch_fills_the_box_exactly()
    {
        Sta.Run(() =>
        {
            var text = Render(WithPictures(Solid("#000000"), [Pic(Tall, BackgroundFit.Stretch)]), Wide()).Text;

            AssertNear(Colors.Red, Pixel(text, TallPixels.X + 2, TallPixels.Y + 2));
            AssertNear(Colors.Blue, Pixel(text, TallPixels.Right - 2, TallPixels.Bottom - 2));
            Assert.Equal(0, Pixel(text, TallPixels.X + 2, TallPixels.Bottom + 3).A);
        });
    }

    // ---- Drawing order, missing files, transparency, Clear (decisions 2, 4, 7) ----

    [Fact]
    public void SLD_030_a_picture_under_a_text_box_is_covered_by_its_text()
    {
        Sta.Run(() =>
        {
            var full = new RectRelative(0, 0, 1, 1);
            var box = Box(full, [Para(Text("█", Style(0.9, "#00FF00")))]);
            var text = Render(WithPictures(Solid("#000000"), [Pic(full, BackgroundFit.Stretch)], box), TestImages.Solid(10, 10, Colors.Red)).Text;

            AssertNear(Colors.Lime, Pixel(text, 720, 450)); // the middle of the block character
            AssertNear(Colors.Red, Pixel(text, 5, 5)); // the picture shows where there is no text
        });
    }

    [Fact]
    public void SLD_030_a_later_picture_is_drawn_over_an_earlier_one()
    {
        Sta.Run(() =>
        {
            var text = Render(
                WithPictures(Solid("#000000"), [Pic(Tall, BackgroundFit.Stretch), Pic(Tall, BackgroundFit.Stretch)]),
                TestImages.Solid(10, 10, Colors.Red),
                TestImages.Solid(10, 10, Colors.Blue)).Text;

            AssertNear(Colors.Blue, Pixel(text, 288, 270));
        });
    }

    [Fact]
    public void SLD_030_LIB_011_a_missing_picture_fills_its_box_with_the_missing_grey()
    {
        Sta.Run(() =>
        {
            var text = Render(WithPictures(Solid("#336699"), [Pic(Tall)]), [null]).Text;

            AssertNear(BackgroundLayer.MissingFill, Pixel(text, 288, 270));
            Assert.Equal(0, Pixel(text, TallPixels.Right + 5, 270).A);
        });
    }

    [Fact]
    public void SLD_030_with_no_images_given_every_picture_draws_grey_and_nothing_throws()
    {
        Sta.Run(() =>
        {
            var slide = SlideRenderer.Render(WithPictures(Solid("#000000"), [Pic(Tall)]), Output, CanvasAspect.Ratio16x10, SlideImages.None);
            AssertNear(BackgroundLayer.MissingFill, Pixel(slide.Text, 288, 270));
        });
    }

    [Fact]
    public void SLD_031_a_transparent_png_keeps_its_transparency()
    {
        Sta.Run(() =>
        {
            var halfClear = TestImages.Halves(100, 100, Colors.Red, Colors.Red, alpha: 0);
            var text = Render(WithPictures(Solid("#000000"), [Pic(Tall, BackgroundFit.Stretch)]), halfClear).Text;

            Assert.Equal(0, Pixel(text, 288, 270).A);
        });
    }

    [Fact]
    public void SLD_030_LIVE_011_pictures_are_in_the_text_layer_so_clear_shows_the_bare_background()
    {
        Sta.Run(() =>
        {
            var slide = Render(WithPictures(Solid("#336699"), [Pic(Tall, BackgroundFit.Stretch)]), TestImages.Solid(10, 10, Colors.Red));

            AssertNear(Colors.Red, Pixel(slide.Text, 288, 270));
            Assert.Null(slide.Background.Image); // Clear draws only this layer
            Assert.Equal(Color.FromRgb(0x33, 0x66, 0x99), slide.Background.Fill);
        });
    }

    [Fact]
    public void SLD_030_a_slide_without_pictures_renders_as_before()
    {
        Sta.Run(() =>
        {
            var model = Slide(Solid("#1B2A49"), Box(Main, Lines(Verse)));
            var before = SlideRenderer.Render(model, Output, CanvasAspect.Ratio16x10, SlideImages.None).Text;
            var withEmpty = SlideRenderer.Render(model with { Pictures = [] }, Output, CanvasAspect.Ratio16x10, new SlideImages(null, [])).Text;

            Assert.Equal(Pixel(before, 720, 300), Pixel(withEmpty, 720, 300));
        });
    }

    // ---- SlideImages (decision 6) ----

    private LibraryRelativePath AddImage(string relative, BitmapSource image)
    {
        TestImages.Save(image, folders.InLibrary(relative), new PngBitmapEncoder());
        return LibraryRelativePath.Create(relative);
    }

    [Fact]
    public async Task SLD_031_each_picture_is_asked_of_the_cache_at_its_box_pixel_size()
    {
        AddImage("media/images/logo.png", TestImages.Halves(2000, 2000, Colors.Red, Colors.Blue));
        var cache = new ImageCache(folders.Cache, folders.Library, 48L << 20);
        var model = WithPictures(Solid("#000000"), [Pic(Tall), Pic(new RectRelative(0.5, 0.5, 0.1, 0.1))]);

        var images = await SlideImages.LoadAsync(cache, model, Output, CanvasAspect.Ratio16x10);

        Assert.Null(images.Background);
        Assert.Equal(2, images.Pictures.Length);
        var names = Directory.GetFiles(folders.Cache).Select(Path.GetFileNameWithoutExtension).ToList();
        Assert.Contains(names, n => n!.EndsWith("-288x360", StringComparison.Ordinal));
        Assert.Contains(names, n => n!.EndsWith("-144x90", StringComparison.Ordinal));
        Assert.Equal(360, images.Pictures[0]!.PixelHeight); // covers the box, not the 2000-pixel original
    }

    [Fact]
    public async Task SLD_031_a_missing_picture_file_gives_null_without_throwing()
    {
        var cache = new ImageCache(folders.Cache, folders.Library, 48L << 20);
        var model = WithPictures(Solid("#000000"), [Pic(Tall, file: "media/images/gone.png")]);

        var images = await SlideImages.LoadAsync(cache, model, Output, CanvasAspect.Ratio16x10);

        Assert.Null(Assert.Single(images.Pictures));
    }

    [Fact]
    public async Task SLD_007_the_background_still_comes_at_canvas_size()
    {
        var path = AddImage("media/images/bg.png", TestImages.Solid(3000, 1875, Colors.Red));
        var cache = new ImageCache(folders.Cache, folders.Library, 48L << 20);
        var model = Slide(new Background { Kind = MediaKind.Image, MediaPath = path, Fit = BackgroundFit.Fill });

        var images = await SlideImages.LoadAsync(cache, model, Output, CanvasAspect.Ratio16x10);

        Assert.Equal(1440, images.Background!.PixelWidth);
        Assert.Empty(images.Pictures);
    }
}
