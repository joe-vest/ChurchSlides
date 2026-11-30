using System.Collections.Concurrent;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain;

namespace ChurchSlides.Rendering;

/// <summary>A decoded, frozen image, or Missing for a file that is gone or unreadable (LIB-011).</summary>
public sealed record ImageResult(BitmapSource? Image)
{
    public static readonly ImageResult Missing = new((BitmapSource?)null);

    public bool IsMissing => Image is null;
}

/// <summary>
/// Decodes Library images at the size they're shown (SLD-007, ARCH 7.3). The first time an image
/// is needed at a size, a downscaled copy is written to the cache folder, keyed by a hash of the
/// file's content and the size, so it survives renames and sync tools re-stamping files. Later
/// requests decode the small copy. Recently used images stay in memory up to a byte cap
/// (PLT-005). Full-size originals are never kept. Decoding runs on the thread pool.
/// </summary>
public sealed class ImageCache(string cacheFolder, string libraryRoot, long maxBytes)
{
    private const int JpegQuality = 90;

    private readonly ByteCappedCache<(string Hash, PixelSize Size), BitmapSource> memory =
        new(maxBytes, image => (long)image.PixelWidth * image.PixelHeight * 4);

    private readonly ConcurrentDictionary<string, (long Length, DateTime Written, string Hash)> hashes = new(StringComparer.OrdinalIgnoreCase);

    // One lock per cached copy (image and size): requests for the same new image at once raced writing it (found in C2.2c).
    private readonly ConcurrentDictionary<string, Lock> copyLocks = new();

    /// <summary>Bytes of decoded images held in memory.</summary>
    public long CachedBytes => memory.Bytes;

    /// <summary>
    /// The image at <paramref name="path"/>, decoded large enough to cover <paramref name="targetSize"/>
    /// (so one copy serves Fit, Fill and Stretch) and never scaled up. Never throws for a bad file.
    /// </summary>
    public Task<ImageResult> GetAsync(LibraryRelativePath path, PixelSize targetSize) => Task.Run(() => Get(path, targetSize));

    private ImageResult Get(LibraryRelativePath path, PixelSize targetSize)
    {
        if (path.Value is null)
            return ImageResult.Missing;
        try
        {
            var file = new FileInfo(path.ResolveUnder(libraryRoot));
            if (!file.Exists)
                return ImageResult.Missing;

            byte[]? original = null;
            if (!hashes.TryGetValue(file.FullName, out var known) || known.Length != file.Length || known.Written != file.LastWriteTimeUtc)
            {
                original = File.ReadAllBytes(file.FullName);
                known = (file.Length, file.LastWriteTimeUtc, Convert.ToHexString(SHA256.HashData(original), 0, 16));
                hashes[file.FullName] = known;
            }

            var key = (known.Hash, targetSize);
            if (memory.TryGet(key, out var cached))
                return new ImageResult(cached);

            var copyName = $"{known.Hash}-{targetSize.Width}x{targetSize.Height}";
            byte[] bytes;
            lock (copyLocks.GetOrAdd(copyName, _ => new Lock())) // one writer per copy; a reader never meets a half-made or moving file
            {
                var copy = new[] { ".jpg", ".png" }.Select(ext => Path.Combine(cacheFolder, copyName + ext)).FirstOrDefault(File.Exists)
                    ?? MakeCopy(original ?? File.ReadAllBytes(file.FullName), targetSize, Path.Combine(cacheFolder, copyName));
                bytes = File.ReadAllBytes(copy);
            }

            var image = Decode(bytes);
            memory.Add(key, image);
            return new ImageResult(image);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Unreadable, locked, corrupt or an unsupported format (WebP without the codec): all Missing (LIB-011, SLD-008).
            return ImageResult.Missing;
        }
    }

    /// <summary>Decodes the original straight to the cached size, turns it upright and saves it. Returns the copy's path.</summary>
    private static string MakeCopy(byte[] original, PixelSize target, string pathWithoutExtension)
    {
        var header = BitmapFrame.Create(new MemoryStream(original), BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
        var orientation = Orientation(header);
        var turned = orientation >= 5; // 90° either way: stored width is shown height
        var (shownWidth, shownHeight) = turned ? (header.PixelHeight, header.PixelWidth) : (header.PixelWidth, header.PixelHeight);
        var scale = Math.Min(1.0, Math.Max((double)target.Width / shownWidth, (double)target.Height / shownHeight));

        var decoded = Decode(original, decodeWidth: Math.Max(1, (int)Math.Round(header.PixelWidth * scale)));
        var upright = Upright(decoded, orientation);

        var transparent = HasTransparency(upright);
        BitmapEncoder encoder = transparent ? new PngBitmapEncoder() : new JpegBitmapEncoder { QualityLevel = JpegQuality };
        encoder.Frames.Add(BitmapFrame.Create(transparent ? upright : new FormatConvertedBitmap(upright, PixelFormats.Bgr24, null, 0)));

        var path = pathWithoutExtension + (transparent ? ".png" : ".jpg");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var stream = File.Create(temp))
            encoder.Save(stream);
        File.Move(temp, path, overwrite: true);
        return path;
    }

    private static BitmapSource Decode(byte[] bytes, int decodeWidth = 0)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        image.StreamSource = new MemoryStream(bytes);
        if (decodeWidth > 0)
            image.DecodePixelWidth = decodeWidth;
        image.EndInit();
        image.Freeze();
        return image;
    }

    /// <summary>The EXIF orientation (1-8), or 1 when there is none.</summary>
    private static int Orientation(BitmapFrame frame)
    {
        try
        {
            return frame.Metadata is BitmapMetadata m && m.GetQuery("/app1/ifd/{ushort=274}") is ushort value and >= 1 and <= 8 ? value : 1;
        }
        catch (Exception e) when (e is NotSupportedException or InvalidOperationException or ArgumentException)
        {
            return 1;
        }
    }

    /// <summary>Applies an EXIF orientation, so photos stored sideways show the right way up.</summary>
    private static BitmapSource Upright(BitmapSource source, int orientation)
    {
        Transform? transform = orientation switch
        {
            2 => new ScaleTransform(-1, 1),
            3 => new RotateTransform(180),
            4 => new ScaleTransform(1, -1),
            5 => new TransformGroup { Children = { new RotateTransform(90), new ScaleTransform(-1, 1) } },
            6 => new RotateTransform(90),
            7 => new TransformGroup { Children = { new RotateTransform(270), new ScaleTransform(-1, 1) } },
            8 => new RotateTransform(270),
            _ => null,
        };
        if (transform is null)
            return source;
        var turned = new TransformedBitmap(source, transform);
        turned.Freeze();
        return turned;
    }

    private static bool HasTransparency(BitmapSource source)
    {
        var bgra = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        var pixels = new byte[bgra.PixelWidth * bgra.PixelHeight * 4];
        bgra.CopyPixels(pixels, bgra.PixelWidth * 4, 0);
        for (var i = 3; i < pixels.Length; i += 4)
        {
            if (pixels[i] != 255)
                return true;
        }
        return false;
    }
}
