using System.Diagnostics;
using System.Globalization;
using System.IO;
using ChurchSlides.Audio;
using ChurchSlides.Domain;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The Show editors' waveforms (AUD-012, C5.2g decisions 3, 4, 6): peaks from the machine-local cache, else read from
/// the Library's MP3 on a below-normal background thread and cached. The composition sets <see cref="SetPresenting"/>
/// on the UI thread; each read's time goes to the log, for the church PC check.
/// </summary>
public sealed class EditorWaveforms(WaveformCache cache, string libraryRoot, Action<string>? log = null) : IWaveformSource
{
    public bool IsPresenting { get; private set; }

    public event Action? PresentingChanged;

    public void SetPresenting(bool presenting)
    {
        if (presenting == IsPresenting) return;
        IsPresenting = presenting;
        PresentingChanged?.Invoke();
    }

    public byte[]? Cached(LibraryRelativePath file) => KeyOf(file) is { } key ? cache.TryGet(key) : null;

    public Task<byte[]?> ReadAsync(LibraryRelativePath file, CancellationToken cancel)
    {
        var done = new TaskCompletionSource<byte[]?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                done.SetResult(Read(file, cancel));
            }
            catch (OperationCanceledException)
            {
                done.SetCanceled(cancel);
            }
            catch (Exception e)
            {
                done.SetException(e);
            }
        })
        {
            IsBackground = true,
            Priority = ThreadPriority.BelowNormal, // the Output must never stutter (decision 3)
            Name = "Waveform read",
        };
        thread.Start();
        return done.Task;
    }

    /// <summary>Decodes and caches on the calling thread. Nothing is cached for a file that failed (decision 6).</summary>
    internal byte[]? Read(LibraryRelativePath file, CancellationToken cancel)
    {
        if (KeyOf(file) is not { } key) return null;
        var timer = Stopwatch.StartNew();
        var peaks = WaveformPeaks.Read(file.ResolveUnder(libraryRoot), cancel);
        if (peaks is null) return null;
        cache.Put(key, peaks);
        log?.Invoke(string.Create(CultureInfo.InvariantCulture, $"Waveform read in {timer.ElapsedMilliseconds} ms: {file.Value}"));
        return peaks;
    }

    /// <summary>The cache key from the file's path, size and date (decision 4), or null when it is missing.</summary>
    private string? KeyOf(LibraryRelativePath file)
    {
        if (file.Value is null) return null;
        try
        {
            var info = new FileInfo(file.ResolveUnder(libraryRoot));
            return info.Exists ? WaveformCache.KeyFor(file.Value, info.Length, info.LastWriteTimeUtc) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}
