using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain;
using static ChurchSlides.Rendering.Tests.TestImages;

namespace ChurchSlides.Rendering.Tests;

public sealed class ImageCacheTests : IDisposable
{
    private readonly TempFolders folders = new();
    private static readonly PixelSize Canvas = new(320, 200);

    public void Dispose() => folders.Dispose();

    private ImageCache NewCache(long maxBytes = 48L << 20) => new(folders.Cache, folders.Library, maxBytes);

    private LibraryRelativePath Add(string relative, BitmapSource image, BitmapEncoder encoder)
    {
        Save(image, folders.InLibrary(relative), encoder);
        return LibraryRelativePath.Create(relative);
    }

    [Fact]
    public async Task SLD_007_an_image_is_downscaled_to_cover_the_canvas_and_a_copy_is_cached_on_disk()
    {
        var path = Add("Media/big.png", Halves(1600, 1200, Colors.Red, Colors.Blue), new PngBitmapEncoder());

        var result = await NewCache().GetAsync(path, Canvas);

        Assert.False(result.IsMissing);
        Assert.Equal(320, result.Image!.PixelWidth); // covers 320×200 at 4:3 → 320×240
        Assert.Equal(240, result.Image.PixelHeight);
        Assert.True(result.Image.IsFrozen);
        Assert.Single(Directory.GetFiles(folders.Cache));
    }

    [Fact]
    public async Task SLD_007_many_requests_at_once_for_a_new_image_all_get_it()
    {
        for (var round = 0; round < 10; round++)
        {
            var path = Add($"Media/race{round}.jpg", Solid(1600, 1000, Colors.Red), new JpegBitmapEncoder());
            var cache = NewCache();

            var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => cache.GetAsync(path, Canvas)));

            Assert.All(results, r => Assert.False(r.IsMissing)); // the Output and thumbnails ask at once at startup
        }
    }

    [Fact]
    public async Task SLD_007_a_small_image_is_never_scaled_up()
    {
        var path = Add("Media/small.png", Solid(100, 50, Colors.Red), new PngBitmapEncoder());

        var result = await NewCache().GetAsync(path, Canvas);

        Assert.Equal(100, result.Image!.PixelWidth);
    }

    [Fact]
    public async Task SLD_007_a_second_request_reads_the_cached_copy_not_the_original()
    {
        var path = Add("Media/photo.jpg", Solid(640, 400, Colors.Red), new JpegBitmapEncoder());
        await NewCache().GetAsync(path, Canvas);
        var copy = Assert.Single(Directory.GetFiles(folders.Cache));
        Save(Solid(320, 200, Colors.Blue), copy, new JpegBitmapEncoder()); // tamper with the cached copy

        var second = await NewCache().GetAsync(path, Canvas); // a fresh cache: nothing in memory

        Assert.True(IsBluish(second.Image!, 10, 10), "the cached copy was used");
    }

    [Fact]
    public async Task SLD_007_a_changed_file_gives_a_new_copy()
    {
        var path = Add("Media/photo.png", Solid(640, 400, Colors.Red), new PngBitmapEncoder());
        var cache = NewCache();
        await cache.GetAsync(path, Canvas);

        Add("Media/photo.png", Solid(640, 400, Colors.Blue), new PngBitmapEncoder());
        File.SetLastWriteTimeUtc(folders.InLibrary("Media/photo.png"), DateTime.UtcNow.AddMinutes(1));
        var second = await cache.GetAsync(path, Canvas);

        Assert.True(IsBluish(second.Image!, 10, 10));
        Assert.Equal(2, Directory.GetFiles(folders.Cache).Length);
    }

    [Fact]
    public async Task SLD_007_a_different_output_size_gives_a_new_copy()
    {
        var path = Add("Media/photo.png", Solid(1600, 1000, Colors.Red), new PngBitmapEncoder());
        var cache = NewCache();

        var small = await cache.GetAsync(path, Canvas);
        var large = await cache.GetAsync(path, new PixelSize(640, 400));

        Assert.Equal(320, small.Image!.PixelWidth);
        Assert.Equal(640, large.Image!.PixelWidth);
        Assert.Equal(2, Directory.GetFiles(folders.Cache).Length);
    }

    [Fact]
    public async Task SLD_007_the_same_content_under_another_name_shares_the_cached_copy()
    {
        var a = Add("Media/a.png", Solid(640, 400, Colors.Red), new PngBitmapEncoder());
        File.Copy(folders.InLibrary("Media/a.png"), folders.InLibrary("Media/b.png"));
        var cache = NewCache();

        await cache.GetAsync(a, Canvas);
        await cache.GetAsync(LibraryRelativePath.Create("Media/b.png"), Canvas);

        Assert.Single(Directory.GetFiles(folders.Cache));
    }

    [Fact]
    public async Task PLT_005_the_memory_cache_evicts_the_least_recently_used_image()
    {
        // Each 320×200 image is 256,000 bytes; the cap holds two.
        var cache = NewCache(600_000);
        var paths = Enumerable.Range(0, 3).Select(i => Add($"Media/{i}.png", Solid(320, 200, Color.FromRgb((byte)(i * 60), 0, 0)), new PngBitmapEncoder())).ToArray();

        var first = await cache.GetAsync(paths[0], Canvas);
        await cache.GetAsync(paths[1], Canvas);
        Assert.Same(first.Image, (await cache.GetAsync(paths[0], Canvas)).Image); // 0 is now the most recent
        await cache.GetAsync(paths[2], Canvas); // evicts 1

        Assert.Same(first.Image, (await cache.GetAsync(paths[0], Canvas)).Image);
        Assert.Equal(512_000, cache.CachedBytes);
    }

    [Fact]
    public async Task PLT_005_fifty_requests_over_twenty_images_never_exceed_the_cap()
    {
        const long cap = 1_000_000;
        var cache = NewCache(cap);
        var paths = Enumerable.Range(0, 20).Select(i => Add($"Media/{i}.jpg", Solid(800, 500, Color.FromRgb((byte)(i * 12), 100, 0)), new JpegBitmapEncoder())).ToArray();
        var random = new Random(7);

        for (var i = 0; i < 50; i++)
        {
            var result = await cache.GetAsync(paths[random.Next(paths.Length)], Canvas);
            Assert.False(result.IsMissing);
            Assert.InRange(cache.CachedBytes, 0, cap);
        }
    }

    [Fact]
    public async Task SLD_008_jpeg_png_bmp_and_gif_decode()
    {
        var cache = NewCache();
        var formats = new (string Name, Func<BitmapEncoder> Encoder)[]
        {
            ("Media/x.jpg", () => new JpegBitmapEncoder()),
            ("Media/x.png", () => new PngBitmapEncoder()),
            ("Media/x.bmp", () => new BmpBitmapEncoder()),
            ("Media/x.gif", () => new GifBitmapEncoder()),
        };
        foreach (var (name, encoder) in formats)
        {
            var result = await cache.GetAsync(Add(name, Halves(400, 250, Colors.Red, Colors.Blue), encoder()), Canvas);
            Assert.False(result.IsMissing, name);
            Assert.True(IsReddish(result.Image!, 5, 5), name);
            Assert.True(IsBluish(result.Image!, 315, 5), name);
        }
    }

    [Fact]
    public async Task SLD_008_png_transparency_is_kept()
    {
        var path = Add("Media/logo.png", Solid(320, 200, Colors.White, alpha: 0), new PngBitmapEncoder());

        var result = await NewCache().GetAsync(path, Canvas);

        Assert.Equal(0, At(result.Image!, 10, 10).A);
        Assert.EndsWith(".png", Assert.Single(Directory.GetFiles(folders.Cache)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(6)] // turn 90° clockwise: the left half ends up on top
    [InlineData(8)] // turn 90° anticlockwise: the left half ends up at the bottom
    [InlineData(3)] // turn 180°: left and right swap
    public async Task SLD_007_a_photo_with_an_exif_orientation_comes_out_the_right_way_up(ushort orientation)
    {
        SaveJpegWithOrientation(Halves(400, 200, Colors.Red, Colors.Blue), folders.InLibrary("Media/phone.jpg"), orientation);

        var image = (await NewCache().GetAsync(LibraryRelativePath.Create("Media/phone.jpg"), new PixelSize(1000, 1000))).Image!;

        switch (orientation)
        {
            case 6:
                Assert.Equal((200, 400), (image.PixelWidth, image.PixelHeight));
                Assert.True(IsReddish(image, 100, 20) && IsBluish(image, 100, 380));
                break;
            case 8:
                Assert.Equal((200, 400), (image.PixelWidth, image.PixelHeight));
                Assert.True(IsBluish(image, 100, 20) && IsReddish(image, 100, 380));
                break;
            default:
                Assert.Equal((400, 200), (image.PixelWidth, image.PixelHeight));
                Assert.True(IsBluish(image, 20, 100) && IsReddish(image, 380, 100));
                break;
        }
    }

    [Fact]
    public async Task LIB_011_a_missing_file_is_missing_and_does_not_throw()
    {
        var result = await NewCache().GetAsync(LibraryRelativePath.Create("Media/not-there.jpg"), Canvas);
        Assert.True(result.IsMissing);
    }

    [Fact]
    public async Task LIB_011_a_corrupt_file_is_missing_and_does_not_throw()
    {
        File.WriteAllText(folders.InLibrary("broken.jpg"), "this is not an image");
        var result = await NewCache().GetAsync(LibraryRelativePath.Create("broken.jpg"), Canvas);
        Assert.True(result.IsMissing);
        Assert.Empty(Directory.GetFiles(folders.Cache));
    }

    [Fact]
    public async Task LIB_011_an_empty_path_is_missing()
    {
        var result = await NewCache().GetAsync(default, Canvas);
        Assert.True(result.IsMissing);
    }

    [Fact]
    public async Task LIB_011_a_deleted_original_is_missing_even_when_a_cached_copy_exists()
    {
        var path = Add("Media/photo.png", Solid(640, 400, Colors.Red), new PngBitmapEncoder());
        var cache = NewCache();
        await cache.GetAsync(path, Canvas);
        File.Delete(folders.InLibrary("Media/photo.png"));

        Assert.True((await cache.GetAsync(path, Canvas)).IsMissing);
    }
}
