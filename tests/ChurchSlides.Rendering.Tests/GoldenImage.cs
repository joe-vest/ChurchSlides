using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ChurchSlides.Rendering.Tests;

/// <summary>
/// Compares a render with a hand-checked PNG in Golden/. Set CHURCHSLIDES_UPDATE_GOLDEN=1 to
/// (re)write the files, then open them and check them by eye before committing. Comparison allows
/// small per-pixel differences and a small share of differing pixels, because font smoothing
/// differs a little between Windows builds. On failure the actual render is written next to the
/// golden as name.actual.png.
/// </summary>
internal static class GoldenImage
{
    private const int ChannelTolerance = 48;
    private const double AllowedDifferingShare = 0.01;

    private static string GoldenDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ChurchSlides.slnx")))
            dir = dir.Parent;
        Xunit.Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "tests", "ChurchSlides.Rendering.Tests", "Golden");
    }

    public static void Assert(string name, BitmapSource actual)
    {
        var goldenPath = Path.Combine(GoldenDir(), name + ".png");
        var actualPath = Path.Combine(GoldenDir(), name + ".actual.png");
        if (Environment.GetEnvironmentVariable("CHURCHSLIDES_UPDATE_GOLDEN") == "1")
        {
            Directory.CreateDirectory(GoldenDir());
            Png.Save(actual, goldenPath);
            File.Delete(actualPath);
            return;
        }

        Xunit.Assert.True(File.Exists(goldenPath), $"Golden image Golden/{name}.png is missing. Run with CHURCHSLIDES_UPDATE_GOLDEN=1.");
        var expected = Png.Load(goldenPath);
        var (differing, total) = Compare(expected, actual);
        var share = (double)differing / total;
        if (share > AllowedDifferingShare)
        {
            Png.Save(actual, actualPath);
            Xunit.Assert.Fail($"{name}: {differing} of {total} pixels differ ({share:P2}, allowed {AllowedDifferingShare:P0}). Actual written to {actualPath}.");
        }
        File.Delete(actualPath);
    }

    private static (int Differing, int Total) Compare(BitmapSource expected, BitmapSource actual)
    {
        Xunit.Assert.Equal(expected.PixelWidth, actual.PixelWidth);
        Xunit.Assert.Equal(expected.PixelHeight, actual.PixelHeight);
        var a = Pixels.Bgra(expected);
        var b = Pixels.Bgra(actual);
        var differing = 0;
        for (var i = 0; i < a.Length; i += 4)
        {
            for (var c = 0; c < 4; c++)
            {
                if (Math.Abs(a[i + c] - b[i + c]) > ChannelTolerance)
                {
                    differing++;
                    break;
                }
            }
        }
        return (differing, a.Length / 4);
    }
}

internal static class Png
{
    public static void Save(BitmapSource bitmap, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }

    public static BitmapSource Load(string path)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(path);
        image.EndInit();
        image.Freeze();
        return image;
    }
}

internal static class Pixels
{
    public static byte[] Bgra(BitmapSource source)
    {
        var converted = source.Format == PixelFormats.Pbgra32 || source.Format == PixelFormats.Bgra32
            ? source
            : new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
        var stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        return pixels;
    }

    /// <summary>True if any pixel in the area isn't fully transparent.</summary>
    public static bool AnyInk(BitmapSource source, System.Windows.Int32Rect area)
    {
        var bytes = Bgra(source);
        var stride = source.PixelWidth * 4;
        for (var y = area.Y; y < area.Y + area.Height; y++)
        {
            for (var x = area.X; x < area.X + area.Width; x++)
            {
                if (bytes[(y * stride) + (x * 4) + 3] > 0)
                    return true;
            }
        }
        return false;
    }
}
