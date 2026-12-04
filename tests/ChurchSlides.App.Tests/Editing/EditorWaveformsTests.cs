using ChurchSlides.App.Editing;
using ChurchSlides.Audio;
using ChurchSlides.Domain;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The editors' waveform source over a real cache folder (AUD-012, C5.2g decisions 3, 4, 6).</summary>
public sealed class EditorWaveformsTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-waveforms-" + Guid.NewGuid().ToString("N"));
    private readonly string library;
    private readonly string cacheFolder;
    private readonly EditorWaveforms waveforms;

    public EditorWaveformsTests()
    {
        library = Path.Combine(root, "Library");
        cacheFolder = Path.Combine(root, "cache");
        Directory.CreateDirectory(Path.Combine(library, "media", "audio"));
        waveforms = new EditorWaveforms(new WaveformCache(cacheFolder, 1_000_000), library);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private static LibraryRelativePath File(string name) => LibraryRelativePath.Create("media/audio/" + name);

    [Fact]
    public void AUD_012_cached_peaks_are_found_by_the_files_path_size_and_date()
    {
        var path = Path.Combine(library, "media", "audio", "river.mp3");
        System.IO.File.WriteAllBytes(path, [1, 2, 3]);
        var info = new FileInfo(path);
        var peaks = Enumerable.Repeat((byte)5, WaveformPeaks.Slices).ToArray();
        new WaveformCache(cacheFolder, 1_000_000).Put(WaveformCache.KeyFor("media/audio/river.mp3", info.Length, info.LastWriteTimeUtc), peaks);

        Assert.Equal(peaks, waveforms.Cached(File("river.mp3")));

        System.IO.File.WriteAllBytes(path, [1, 2, 3, 4]); // replaced
        Assert.Null(waveforms.Cached(File("river.mp3")));
    }

    [Fact]
    public void AUD_012_presenting_is_reported_once_per_change()
    {
        var changes = 0;
        waveforms.PresentingChanged += () => changes++;

        waveforms.SetPresenting(true);
        waveforms.SetPresenting(true);
        waveforms.SetPresenting(false);

        Assert.Equal(2, changes);
        Assert.False(waveforms.IsPresenting);
    }

    [Fact]
    public void SAFE_006_a_missing_file_has_no_peaks_and_no_cache_entry()
    {
        Assert.Null(waveforms.Cached(File("gone.mp3")));
        Assert.Null(waveforms.Read(File("gone.mp3"), CancellationToken.None));
        Assert.False(Directory.Exists(cacheFolder));
    }

    [Fact]
    public async Task SAFE_006_an_unreadable_file_has_no_peaks_and_no_cache_entry()
    {
        System.IO.File.WriteAllText(Path.Combine(library, "media", "audio", "notes.mp3"), "not audio at all");

        Assert.Null(await waveforms.ReadAsync(File("notes.mp3"), CancellationToken.None));
        Assert.False(Directory.Exists(cacheFolder));
    }
}
