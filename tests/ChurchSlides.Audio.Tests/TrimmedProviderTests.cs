using NAudio.Wave;

namespace ChurchSlides.Audio.Tests;

/// <summary>Trim End is enforced in samples (AUD-003, C4.1 decision 8).</summary>
public sealed class TrimmedProviderTests
{
    private static long Count(ISampleProvider provider)
    {
        var buffer = new float[333];
        long total = 0;
        for (int read; (read = provider.Read(buffer)) > 0;)
            total += read;
        return total;
    }

    [Fact]
    public void AUD_003_ends_exactly_at_trim_end()
    {
        using var stream = new FakeStream(TimeSpan.FromSeconds(10)) { CurrentTime = TimeSpan.FromSeconds(2) };

        var trimmed = new TrimmedProvider(stream.ToSampleProvider(), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5.5));

        Assert.Equal(3500, Count(trimmed)); // 3.5 s at 1000 samples a second
    }

    [Fact]
    public void AUD_003_no_trim_end_plays_to_the_file_end()
    {
        using var stream = new FakeStream(TimeSpan.FromSeconds(10)) { CurrentTime = TimeSpan.FromSeconds(2) };

        var trimmed = new TrimmedProvider(stream.ToSampleProvider(), TimeSpan.FromSeconds(2), null);

        Assert.Equal(8000, Count(trimmed));
    }

    [Fact]
    public void AUD_003_trim_end_beyond_the_file_plays_to_the_file_end()
    {
        using var stream = new FakeStream(TimeSpan.FromSeconds(10));

        var trimmed = new TrimmedProvider(stream.ToSampleProvider(), TimeSpan.Zero, TimeSpan.FromSeconds(60));

        Assert.Equal(10000, Count(trimmed));
    }

    // ---- AUD-022: the fade before Trim End ---------------------------------------------------------

    private static readonly float Full = FakeStream.Sample / 32768f;
    private static readonly TimeSpan Fade = TimeSpan.FromSeconds(0.5);

    private static List<float> ReadAll(ISampleProvider provider)
    {
        var all = new List<float>();
        var buffer = new float[333];
        for (int read; (read = provider.Read(buffer)) > 0;)
            all.AddRange(buffer[..read]);
        return all;
    }

    [Fact]
    public void AUD_022_the_last_half_second_before_trim_end_ramps_to_zero()
    {
        using var stream = new FakeStream(TimeSpan.FromSeconds(10));

        var samples = ReadAll(new TrimmedProvider(stream.ToSampleProvider(), TimeSpan.Zero, TimeSpan.FromSeconds(3), Fade, stream.TotalTime));

        Assert.Equal(3000, samples.Count);
        Assert.Equal(Full, samples[2499], 6);
        Assert.Equal(Full, samples[2500], 6); // 500 of 500 frames left
        Assert.Equal(Full * 0.25f, samples[2750], 6); // 250 left: (1/2)²
        Assert.True(samples[2999] < Full * 0.0001);
    }

    [Fact]
    public void AUD_022_no_trim_end_means_no_fade_at_the_file_end()
    {
        using var stream = new FakeStream(TimeSpan.FromSeconds(2));

        var samples = ReadAll(new TrimmedProvider(stream.ToSampleProvider(), TimeSpan.Zero, null, Fade, stream.TotalTime));

        Assert.Equal(Full, samples[^1], 6);
    }

    [Fact]
    public void AUD_022_trim_end_past_the_file_end_does_not_fade()
    {
        using var stream = new FakeStream(TimeSpan.FromSeconds(2));

        var samples = ReadAll(new TrimmedProvider(stream.ToSampleProvider(), TimeSpan.Zero, TimeSpan.FromSeconds(60), Fade, stream.TotalTime));

        Assert.Equal(2000, samples.Count);
        Assert.Equal(Full, samples[^1], 6);
    }

    [Fact]
    public void AUD_022_starting_inside_the_last_half_second_starts_part_way_down()
    {
        using var stream = new FakeStream(TimeSpan.FromSeconds(10)) { CurrentTime = TimeSpan.FromSeconds(2.75) };

        var samples = ReadAll(new TrimmedProvider(stream.ToSampleProvider(), TimeSpan.FromSeconds(2.75), TimeSpan.FromSeconds(3), Fade, stream.TotalTime));

        Assert.Equal(250, samples.Count);
        Assert.Equal(Full * 0.25f, samples[0], 6);
    }
}
