using NAudio.Wave;

namespace ChurchSlides.Audio.Tests;

/// <summary>Volume (AUD-023) and the stop fade (AUD-022) in <see cref="GainProvider"/> (C10.3 decisions 4 and 6).</summary>
public sealed class GainProviderTests
{
    private static readonly float Full = FakeStream.Sample / 32768f;

    private static GainProvider Gain(double volume, bool stereo = false)
    {
        var mono = new FakeStream(TimeSpan.FromSeconds(10)).ToSampleProvider();
        return new(stereo ? mono.ToStereo() : mono, volume);
    }

    private static float[] Read(ISampleProvider provider, int count)
    {
        var buffer = new float[count];
        return buffer[..provider.Read(buffer)];
    }

    private static List<float> ReadAll(ISampleProvider provider)
    {
        var all = new List<float>();
        var buffer = new float[333];
        for (int read; (read = provider.Read(buffer)) > 0;)
            all.AddRange(buffer[..read]);
        return all;
    }

    [Fact]
    public void AUD_023_volume_scales_every_sample()
    {
        Assert.All(Read(Gain(0.8), 500), s => Assert.Equal(Full * 0.8f, s, 6));
    }

    [Theory]
    [InlineData(1.5, 1)]
    [InlineData(-0.2, 0)]
    public void AUD_023_volume_is_clamped_to_0_and_1(double volume, float expected)
    {
        Assert.All(Read(Gain(volume), 100), s => Assert.Equal(Full * expected, s, 6));
    }

    [Fact]
    public void AUD_023_set_volume_applies_from_the_next_read()
    {
        var gain = Gain(1);
        Read(gain, 100);

        gain.SetVolume(0.5);

        Assert.All(Read(gain, 100), s => Assert.Equal(Full * 0.5f, s, 6));
    }

    [Fact]
    public void AUD_022_fade_ramps_down_over_its_length_then_ends()
    {
        var gain = Gain(1);
        Read(gain, 100);

        gain.BeginFade(TimeSpan.FromSeconds(1.5));
        var faded = ReadAll(gain);

        Assert.Equal(1500, faded.Count); // 1.5 s at 1000 a second
        for (var i = 0; i < faded.Count; i += 250)
        {
            var left = (1500f - i) / 1500;
            Assert.Equal(Full * left * left, faded[i], 6);
        }
        Assert.Equal(0, gain.Read(new float[10]));
    }

    [Fact]
    public void AUD_022_fade_starts_from_the_current_volume()
    {
        var gain = Gain(0.5);

        gain.BeginFade(TimeSpan.FromSeconds(1));
        var faded = ReadAll(gain);

        Assert.Equal(Full * 0.5f, faded[0], 6);
        Assert.Equal(Full * 0.5f * 0.25f, faded[500], 6); // half way: (1/2)²
    }

    [Fact]
    public void AUD_022_stereo_frames_fade_together()
    {
        var gain = Gain(1, stereo: true);

        gain.BeginFade(TimeSpan.FromSeconds(1));
        var faded = ReadAll(gain);

        Assert.Equal(2000, faded.Count);
        for (var i = 0; i < faded.Count; i += 2)
            Assert.Equal(faded[i], faded[i + 1]);
    }
}
