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
}
