using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ChurchSlides.Rendering.Tests;

/// <summary>Image files made in code (no photos in the repository). No STA needed.</summary>
internal static class TestImages
{
    /// <summary>Left half one color, right half another, so rotations and flips show.</summary>
    public static BitmapSource Halves(int width, int height, Color left, Color right, byte alpha = 255)
    {
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var c = x < width / 2 ? left : right;
                var i = ((y * width) + x) * 4;
                pixels[i] = c.B;
                pixels[i + 1] = c.G;
                pixels[i + 2] = c.R;
                pixels[i + 3] = alpha;
            }
        }
        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        bitmap.Freeze();
        return bitmap;
    }

    public static BitmapSource Solid(int width, int height, Color color, byte alpha = 255) => Halves(width, height, color, color, alpha);

    public static void Save(BitmapSource source, string path, BitmapEncoder encoder)
    {
        if (encoder is JpegBitmapEncoder or BmpBitmapEncoder)
            source = new FormatConvertedBitmap(source, PixelFormats.Bgr24, null, 0);
        encoder.Frames.Add(BitmapFrame.Create(source));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = File.Create(path);
        encoder.Save(stream);
    }

    /// <summary>A JPEG stored as given, with an EXIF orientation tag saying how to turn it (as phones do).</summary>
    public static void SaveJpegWithOrientation(BitmapSource source, string path, ushort orientation)
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery("/app1/ifd/{ushort=274}", orientation);
        var encoder = new JpegBitmapEncoder { QualityLevel = 95 };
        encoder.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(source, PixelFormats.Bgr24, null, 0), null, metadata, null));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = File.Create(path);
        encoder.Save(stream);
    }

    /// <summary>The color at a pixel, as (R, G, B, A).</summary>
    public static (byte R, byte G, byte B, byte A) At(BitmapSource source, int x, int y)
    {
        var bytes = Pixels.Bgra(new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0));
        var i = ((y * source.PixelWidth) + x) * 4;
        return (bytes[i + 2], bytes[i + 1], bytes[i], bytes[i + 3]);
    }

    public static bool IsReddish(BitmapSource s, int x, int y)
    {
        var (r, g, b, _) = At(s, x, y);
        return r > 180 && g < 80 && b < 80;
    }

    public static bool IsBluish(BitmapSource s, int x, int y)
    {
        var (r, g, b, _) = At(s, x, y);
        return b > 180 && r < 80 && g < 80;
    }
}

/// <summary>A temporary Library folder and cache folder, deleted afterwards.</summary>
internal sealed class TempFolders : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "churchslides-render-" + Guid.NewGuid().ToString("N"));
    public string Library => Path.Combine(Root, "Library");
    public string Cache => Path.Combine(Root, "cache", "images");

    public TempFolders()
    {
        Directory.CreateDirectory(Library);
        Directory.CreateDirectory(Cache);
    }

    public string InLibrary(string relative) => Path.Combine(Library, relative.Replace('/', Path.DirectorySeparatorChar));

    public void Dispose()
    {
        try { Directory.Delete(Root, recursive: true); }
        catch (IOException) { }
    }
}
