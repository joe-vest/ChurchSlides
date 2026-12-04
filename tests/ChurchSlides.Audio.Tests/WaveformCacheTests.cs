namespace ChurchSlides.Audio.Tests;

/// <summary>Peaks cached on the machine, keyed by path, size and date, trimmed oldest first (AUD-012, C5.2g decision 4).</summary>
public sealed class WaveformCacheTests : IDisposable
{
    private static readonly DateTime Written = new(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);

    private readonly string folder = Path.Combine(Path.GetTempPath(), "churchslides-waveforms-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder))
            Directory.Delete(folder, recursive: true);
    }

    private static byte[] Peaks(byte value) => Enumerable.Repeat(value, WaveformPeaks.Slices).ToArray();

    [Fact]
    public void AUD_012_put_then_get()
    {
        var cache = new WaveformCache(folder, 1_000_000);
        var key = WaveformCache.KeyFor("audio/river.mp3", 4_000_000, Written);

        cache.Put(key, Peaks(7));

        Assert.Equal(Peaks(7), cache.TryGet(key));
        Assert.Equal(Peaks(7), new WaveformCache(folder, 1_000_000).TryGet(key)); // survives a restart
    }

    [Fact]
    public void AUD_012_an_unknown_key_misses() =>
        Assert.Null(new WaveformCache(folder, 1_000_000).TryGet(WaveformCache.KeyFor("audio/river.mp3", 1, Written)));

    [Fact]
    public void AUD_012_a_changed_size_or_date_misses()
    {
        var cache = new WaveformCache(folder, 1_000_000);
        cache.Put(WaveformCache.KeyFor("audio/river.mp3", 4_000_000, Written), Peaks(7));

        Assert.Null(cache.TryGet(WaveformCache.KeyFor("audio/river.mp3", 4_000_001, Written)));
        Assert.Null(cache.TryGet(WaveformCache.KeyFor("audio/river.mp3", 4_000_000, Written.AddSeconds(1))));
        Assert.Null(cache.TryGet(WaveformCache.KeyFor("audio/other.mp3", 4_000_000, Written)));
    }

    [Fact]
    public void AUD_012_the_path_is_compared_without_case_or_slash_differences() =>
        Assert.Equal(WaveformCache.KeyFor("audio/river.mp3", 1, Written), WaveformCache.KeyFor("Audio\\River.MP3", 1, Written));

    [Fact]
    public void AUD_012_the_oldest_go_first_past_the_limit()
    {
        var cache = new WaveformCache(folder, maxBytes: 2 * WaveformPeaks.Slices);
        var keys = Enumerable.Range(0, 3).Select(i => WaveformCache.KeyFor($"audio/{i}.mp3", 1, Written)).ToArray();

        cache.Put(keys[0], Peaks(1));
        File.SetLastWriteTimeUtc(Directory.GetFiles(folder).Single(), Written.AddHours(-2));
        cache.Put(keys[1], Peaks(2));
        File.SetLastWriteTimeUtc(Directory.GetFiles(folder).Single(f => !f.Contains(keys[0], StringComparison.Ordinal)), Written.AddHours(-1));
        cache.Put(keys[2], Peaks(3));

        Assert.Null(cache.TryGet(keys[0]));
        Assert.Equal(Peaks(2), cache.TryGet(keys[1]));
        Assert.Equal(Peaks(3), cache.TryGet(keys[2]));
    }

    [Fact]
    public void AUD_012_a_broken_cache_file_is_ignored_and_replaced()
    {
        var cache = new WaveformCache(folder, 1_000_000);
        var key = WaveformCache.KeyFor("audio/river.mp3", 1, Written);
        cache.Put(key, Peaks(7));
        File.WriteAllBytes(Directory.GetFiles(folder).Single(), [1, 2, 3]);

        Assert.Null(cache.TryGet(key));

        cache.Put(key, Peaks(9));
        Assert.Equal(Peaks(9), cache.TryGet(key));
    }

    [Fact]
    public void AUD_012_peaks_of_the_wrong_length_are_not_stored()
    {
        var cache = new WaveformCache(folder, 1_000_000);
        var key = WaveformCache.KeyFor("audio/river.mp3", 1, Written);

        cache.Put(key, [1, 2, 3]);

        Assert.Null(cache.TryGet(key));
    }
}
