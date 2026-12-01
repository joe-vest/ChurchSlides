using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using static ChurchSlides.Rendering.Tests.Models;

namespace ChurchSlides.Rendering.Tests;

public sealed class PreRenderTests : IDisposable
{
    private readonly TempFolders folders = new();
    private readonly RenderThread thread = new();
    private readonly ImageCache images;

    public PreRenderTests() => images = new ImageCache(folders.Cache, folders.Library, 48L << 20);

    public void Dispose()
    {
        thread.Dispose();
        folders.Dispose();
    }

    private PreRenderWindow NewWindow() => new(thread, images, new PixelSize(480, 300), CanvasAspect.Ratio16x10);

    private static RenderModel Numbered(int n) => Slide(Solid("#000040"), Box(Main, Lines($"Slide {n}")));

    [Fact]
    public async Task ARCH_4_1_render_thread_runs_work_on_its_own_sta_thread()
    {
        var (id, apartment) = await thread.InvokeAsync(() => (Environment.CurrentManagedThreadId, Thread.CurrentThread.GetApartmentState()));

        Assert.NotEqual(Environment.CurrentManagedThreadId, id);
        Assert.Equal(ApartmentState.STA, apartment);
    }

    [Fact]
    public async Task SLD_025_each_render_reports_its_time_on_the_render_thread()
    {
        var timed = new List<(RenderModel Model, TimeSpan Time)>();
        var window = new PreRenderWindow(thread, images, new PixelSize(480, 300), CanvasAspect.Ratio16x10, (m, t) => { lock (timed) timed.Add((m, t)); });
        var model = Numbered(1);

        await window.GetAsync(model);

        var (reported, time) = Assert.Single(timed);
        Assert.Same(model, reported);
        Assert.True(time > TimeSpan.Zero);
    }

    [Fact]
    public async Task PLT_006_get_renders_on_the_render_thread_not_the_callers()
    {
        // xUnit test threads are MTA, where RenderTargetBitmap throws: rendering here would fail.
        Assert.NotEqual(ApartmentState.STA, Thread.CurrentThread.GetApartmentState());

        var slide = await NewWindow().GetAsync(Numbered(1));

        Assert.Equal(480, slide.Text.PixelWidth);
        Assert.True(slide.Text.IsFrozen);
    }

    [Fact]
    public async Task PLT_006_keep_holds_current_next_and_previous()
    {
        var window = NewWindow();
        var models = new[] { Numbered(1), Numbered(2), Numbered(3) };

        window.Keep(models[1], models[2], models[0]);

        Assert.Equal(3, window.HeldCount);
        foreach (var m in models)
            Assert.Same(await window.GetAsync(m), await window.GetAsync(m));
    }

    [Fact]
    public async Task PLT_006_moving_on_one_slide_renders_only_the_new_neighbour()
    {
        var window = NewWindow();
        var m = Enumerable.Range(1, 4).Select(Numbered).ToArray();
        window.Keep(m[1], m[2], m[0]);
        var two = await window.GetAsync(m[1]);
        var three = await window.GetAsync(m[2]);

        window.Keep(m[2], m[3], m[1]);

        Assert.Equal(3, window.HeldCount);
        Assert.Same(two, await window.GetAsync(m[1]));
        Assert.Same(three, await window.GetAsync(m[2]));
        Assert.False(window.Holds(m[0]));
        Assert.True(window.Holds(m[3]));
    }

    [Fact]
    public async Task PLT_006_held_renders_are_keyed_by_reference_not_by_equal_content()
    {
        var window = NewWindow();
        var a = Numbered(1);
        var b = a with { }; // equal, but a different model object (for example after a Library refresh)
        window.Keep(a);

        Assert.True(window.Holds(a));
        Assert.False(window.Holds(b));
        Assert.NotSame(await window.GetAsync(a), await window.GetAsync(b));
    }

    [Fact]
    public async Task SLD_007_image_backgrounds_come_from_the_image_cache_at_canvas_size()
    {
        TestImages.Save(TestImages.Solid(1600, 1000, Colors.Red), folders.InLibrary("Media/bg.png"), new PngBitmapEncoder());
        var model = Slide(new Background { Kind = MediaKind.Image, MediaPath = LibraryRelativePath.Create("Media/bg.png"), Fit = BackgroundFit.Fill });

        var slide = await NewWindow().GetAsync(model);

        Assert.False(slide.Background.Missing);
        Assert.Equal(480, slide.Background.Image!.PixelWidth);
    }

    [Fact]
    public async Task LIB_011_a_missing_background_renders_as_missing()
    {
        var slide = await NewWindow().GetAsync(Slide(Image(BackgroundFit.Fill), Box(Main, Lines("x"))));
        Assert.True(slide.Background.Missing);
    }

    [Fact]
    public async Task LIVE_004_thumbnail_aspect_follows_the_canvas_setting()
    {
        var model = Numbered(1);
        foreach (var (aspect, width, height) in new[] { (CanvasAspect.Ratio16x10, 160, 100), (CanvasAspect.Ratio16x9, 160, 90), (CanvasAspect.Ratio4x3, 133, 100) })
        {
            var thumbnail = await new Thumbnails(thread, images, aspect, 16L << 20).GetAsync(model);
            Assert.Equal((width, height), (thumbnail.PixelWidth, thumbnail.PixelHeight));
            Assert.True(thumbnail.IsFrozen);
        }
    }

    [Fact]
    public async Task LIVE_004_thumbnails_are_cached_and_the_cap_is_respected()
    {
        const long cap = 200_000; // a 160×100 thumbnail is 64,000 bytes: three fit
        var thumbnails = new Thumbnails(thread, images, CanvasAspect.Ratio16x10, cap);
        var model = Numbered(1);
        Assert.Same(await thumbnails.GetAsync(model), await thumbnails.GetAsync(model));

        for (var i = 0; i < 20; i++)
        {
            await thumbnails.GetAsync(Numbered(i));
            Assert.InRange(thumbnails.CachedBytes, 0, cap);
        }
    }

    [Fact]
    public async Task LIVE_012_logo_is_fitted_in_the_canvas_on_black()
    {
        TestImages.Save(TestImages.Solid(200, 200, Colors.Red), folders.InLibrary("logo.png"), new PngBitmapEncoder());

        var logo = await LogoLayer.GetAsync(images, LibraryRelativePath.Create("logo.png"), new PixelSize(1920, 1080), CanvasAspect.Ratio16x10);

        Assert.Equal(Colors.Black, logo.Fill);
        Assert.NotNull(logo.Image);
        Assert.Equal(new System.Windows.Rect(96 + 324, 0, 1080, 1080), logo.ImageRect);
    }

    [Fact]
    public async Task LIVE_012_no_logo_set_is_black()
    {
        var logo = await LogoLayer.GetAsync(images, null, new PixelSize(1920, 1080), CanvasAspect.Ratio16x10);

        Assert.Equal(Colors.Black, logo.Fill);
        Assert.Null(logo.Image);
        Assert.False(logo.Missing);
    }

    [Fact]
    public async Task LIB_011_a_missing_logo_file_is_black_and_reported()
    {
        var logo = await LogoLayer.GetAsync(images, LibraryRelativePath.Create("gone.png"), new PixelSize(1920, 1080), CanvasAspect.Ratio16x10);

        Assert.Equal(Colors.Black, logo.Fill);
        Assert.Null(logo.Image);
        Assert.True(logo.Missing);
    }
}
