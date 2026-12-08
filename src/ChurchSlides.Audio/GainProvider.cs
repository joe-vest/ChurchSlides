using NAudio.Wave;

namespace ChurchSlides.Audio;

/// <summary>
/// The track's volume (AUD-023) and the stop fade (AUD-022) in one stage (C10.3 decision 4): every sample × volume ×
/// ramp. <see cref="SetVolume"/> and <see cref="BeginFade"/> are called on the UI thread and picked up by the next
/// <see cref="Read"/> on the audio thread. When the fade reaches zero it returns 0, so the output stops by itself.
/// </summary>
internal sealed class GainProvider(ISampleProvider source, double volume) : ISampleProvider
{
    private float volume = Clamp(volume);
    private long pendingFade;
    private long fadeTotal;
    private long fadeLeft = -1; // samples; -1: not fading

    public WaveFormat WaveFormat => source.WaveFormat;

    /// <summary>Clamped to 0..1: a hand-edited file can't make a song louder.</summary>
    public void SetVolume(double value) => Volatile.Write(ref volume, Clamp(value));

    /// <summary>Ramps from the current volume to silence over <paramref name="length"/>, then ends. Once only.</summary>
    public void BeginFade(TimeSpan length) =>
        Interlocked.Exchange(ref pendingFade, Math.Max(1, (long)Math.Round(length.TotalSeconds * WaveFormat.SampleRate)) * WaveFormat.Channels);

    /// <summary>The fade's gain with <paramref name="left"/> of <paramref name="total"/> frames to go: (fraction left)² (C10.3 decision 6).</summary>
    public static float Ramp(long left, long total)
    {
        var fraction = (float)left / total;
        return fraction * fraction;
    }

    public int Read(Span<float> buffer)
    {
        if (Interlocked.Exchange(ref pendingFade, 0) is > 0 and var pending && fadeLeft < 0)
            (fadeTotal, fadeLeft) = (pending, pending);
        if (fadeLeft == 0)
            return 0;
        if (fadeLeft > 0 && buffer.Length > fadeLeft)
            buffer = buffer[..(int)fadeLeft];

        var read = source.Read(buffer);
        var gain = Volatile.Read(ref volume);
        if (fadeLeft < 0)
        {
            if (gain < 1)
            {
                foreach (ref var sample in buffer[..read])
                    sample *= gain;
            }
            return read;
        }

        var channels = WaveFormat.Channels;
        var totalFrames = fadeTotal / channels;
        for (var i = 0; i < read; i++, fadeLeft--)
            buffer[i] *= gain * Ramp((fadeLeft + channels - 1) / channels, totalFrames);
        return read;
    }

    private static float Clamp(double value) => (float)Math.Clamp(double.IsNaN(value) ? 1 : value, 0, 1);
}
