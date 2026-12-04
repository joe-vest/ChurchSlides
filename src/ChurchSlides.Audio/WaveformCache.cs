using System.Security.Cryptography;
using System.Text;

namespace ChurchSlides.Audio;

/// <summary>
/// Waveform peaks kept on this machine (AUD-012, C5.2g decision 4): one file of <see cref="WaveformPeaks.Slices"/>
/// bytes per song, named by <see cref="KeyFor"/>, so a replaced MP3 gets a new name. Past
/// <paramref name="maxBytes"/> the oldest files go first. Never in the Library. Never throws for a bad cache file.
/// </summary>
public sealed class WaveformCache(string folder, long maxBytes)
{
    private const string Extension = ".peaks";

    private readonly Lock gate = new();

    /// <summary>The key for a song: a hash of its Library-relative path (any case, either slash), size and last-write time.</summary>
    public static string KeyFor(string relativePath, long size, DateTime lastWriteUtc)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        var text = $"{relativePath.Replace('\\', '/').ToUpperInvariant()}|{size}|{lastWriteUtc.ToUniversalTime().Ticks}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)), 0, 16);
    }

    /// <summary>The stored peaks, or null when there are none or the file is broken.</summary>
    public byte[]? TryGet(string key)
    {
        try
        {
            var bytes = File.ReadAllBytes(PathOf(key));
            return bytes.Length == WaveformPeaks.Slices ? bytes : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Stores the peaks (written to a temporary file, then moved), then deletes the oldest past the limit.</summary>
    public void Put(string key, byte[] peaks)
    {
        ArgumentNullException.ThrowIfNull(peaks);
        if (peaks.Length != WaveformPeaks.Slices)
            return;
        lock (gate)
        {
            try
            {
                Directory.CreateDirectory(folder);
                var path = PathOf(key);
                var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                File.WriteAllBytes(temp, peaks);
                File.Move(temp, path, overwrite: true);
                Trim();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // A cache that can't be written only means reading the song again next time.
            }
        }
    }

    private string PathOf(string key) => Path.Combine(folder, key + Extension);

    private void Trim()
    {
        var files = new DirectoryInfo(folder).GetFiles("*" + Extension).OrderBy(f => f.LastWriteTimeUtc).ToList();
        var total = files.Sum(f => f.Length);
        foreach (var file in files)
        {
            if (total <= maxBytes)
                break;
            total -= file.Length;
            file.Delete();
        }
    }
}
