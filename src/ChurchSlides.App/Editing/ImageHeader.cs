using System.IO;
using System.Windows.Media.Imaging;

namespace ChurchSlides.App.Editing;

/// <summary>An image file's size in pixels, read from its header without decoding it (C3.1M decision 8).</summary>
internal static class ImageHeader
{
    /// <summary>(0, 0) when the file can't be read as an image; a new Picture Box is then a square.</summary>
    public static (int Width, int Height) SizeOf(string file)
    {
        try
        {
            using var stream = File.OpenRead(file);
            var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0];
            return (frame.PixelWidth, frame.PixelHeight);
        }
        catch (Exception e) when (e is IOException or NotSupportedException or UnauthorizedAccessException or ArgumentException or InvalidOperationException
                                       or System.Runtime.InteropServices.COMException or FileFormatException)
        {
            return (0, 0);
        }
    }
}
