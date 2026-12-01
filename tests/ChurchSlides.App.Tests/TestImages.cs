using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ChurchSlides.App.Tests;

/// <summary>Image files for the editors' Add picture tests.</summary>
internal static class TestImages
{
    /// <summary>A grey PNG of the given size at <paramref name="path"/>.</summary>
    public static string Png(string path, int width, int height)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var pixels = Enumerable.Repeat((byte)0x80, width * height * 4).ToArray();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4)));
        using var file = File.Create(path);
        encoder.Save(file);
        return path;
    }
}
