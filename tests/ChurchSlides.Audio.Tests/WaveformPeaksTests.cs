using NAudio.Wave;

namespace ChurchSlides.Audio.Tests;

/// <summary>The waveform's peaks: one loudest sample per slice, streamed (AUD-012, C5.2g decision 2).</summary>
public sealed class WaveformPeaksTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "churchslides-peaks-" + Guid.NewGuid().ToString("N"));

    public WaveformPeaksTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    /// <summary>Hands out a fixed array of interleaved samples in small reads, as a decoder does.</summary>
    private sealed class ArraySamples(float[] samples, int channels, Action? onRead = null) : ISampleProvider
    {
        private int position;

        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(1000, channels);

        public int Reads { get; private set; }

        public int Read(Span<float> buffer)
        {
            Reads++;
            onRead?.Invoke();
            var n = Math.Min(Math.Min(buffer.Length, 37 * channels), samples.Length - position);
            samples.AsSpan(position, n).CopyTo(buffer);
            position += n;
            return n;
        }
    }

    [Fact]
    public void AUD_012_each_slice_keeps_its_loudest_sample()
    {
        // 4 slices of 100 samples: quiet, loud, silent, a single negative spike.
        var samples = new float[400];
        for (var i = 0; i < 100; i++) samples[i] = i % 2 == 0 ? 0.25f : -0.1f;
        for (var i = 100; i < 200; i++) samples[i] = 1f;
        samples[350] = -0.5f;

        var peaks = WaveformPeaks.Compute(new ArraySamples(samples, 1), samples.Length, slices: 4);

        Assert.Equal(new byte[] { 64, 255, 0, 128 }, peaks);
    }

    [Fact]
    public void AUD_012_gives_2000_slices_by_default()
    {
        var samples = Enumerable.Repeat(0.5f, 10_000).ToArray();

        var peaks = WaveformPeaks.Compute(new ArraySamples(samples, 1), samples.Length);

        Assert.Equal(WaveformPeaks.Slices, peaks.Length);
        Assert.All(peaks, p => Assert.Equal(128, p));
    }

    [Fact]
    public void AUD_012_stereo_takes_the_louder_channel()
    {
        // Two slices of 2 frames: left loud then right loud.
        var samples = new[] { 0.8f, 0.1f, 0.8f, 0.1f, 0.2f, -0.6f, 0.2f, -0.6f };

        var peaks = WaveformPeaks.Compute(new ArraySamples(samples, 2), samples.Length, slices: 2);

        Assert.Equal(new byte[] { 204, 153 }, peaks);
    }

    [Fact]
    public void AUD_012_fewer_samples_than_slices_still_fills_every_slice()
    {
        var samples = new[] { 1f, 0f, 0.5f };

        var peaks = WaveformPeaks.Compute(new ArraySamples(samples, 1), samples.Length, slices: 6);

        Assert.Equal(new byte[] { 255, 255, 0, 0, 128, 128 }, peaks);
    }

    [Fact]
    public void AUD_012_more_samples_than_announced_land_in_the_last_slice()
    {
        // An MP3's announced length is an estimate; the extra goes to the end, not past it.
        var samples = new float[300];
        samples[299] = 1f;

        var peaks = WaveformPeaks.Compute(new ArraySamples(samples, 1), totalSamples: 200, slices: 2);

        Assert.Equal(new byte[] { 0, 255 }, peaks);
    }

    [Fact]
    public void AUD_012_cancelling_stops_reading()
    {
        using var cancel = new CancellationTokenSource();
        var source = new ArraySamples(new float[100_000], 1, onRead: () => cancel.Cancel());

        Assert.ThrowsAny<OperationCanceledException>(() => WaveformPeaks.Compute(source, 100_000, cancel: cancel.Token));
        Assert.Equal(1, source.Reads);
    }

    [Fact]
    public void SAFE_006_a_missing_file_has_no_peaks() =>
        Assert.Null(WaveformPeaks.Read(Path.Combine(folder, "gone.mp3")));

    [Fact]
    public void SAFE_006_a_file_that_is_not_an_mp3_has_no_peaks()
    {
        var path = Path.Combine(folder, "notes.mp3");
        File.WriteAllText(path, "not audio at all");

        Assert.Null(WaveformPeaks.Read(path));
    }
}
