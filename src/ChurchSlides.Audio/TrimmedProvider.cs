using NAudio.Wave;

namespace ChurchSlides.Audio;

/// <summary>
/// Ends exactly at Trim End (AUD-003), counted in samples from where playback started, or runs to the file's end when
/// there is no Trim End. Ending makes the output stop by itself, which raises AudioEnded (ACT-016). Over the last
/// <c>endFade</c> before Trim End the gain ramps to zero (AUD-022, C10.3 decision 5); a file playing to its own end
/// (no Trim End, or one past the file's <c>length</c> by more than the fade) doesn't fade.
/// </summary>
internal sealed class TrimmedProvider : ISampleProvider
{
    private readonly ISampleProvider source;
    private readonly long fadeFrames;
    private long? left;

    public TrimmedProvider(ISampleProvider source, TimeSpan from, TimeSpan? until, TimeSpan endFade = default, TimeSpan? length = null)
    {
        this.source = source;
        var format = source.WaveFormat;
        left = until is { } end ? (long)Math.Max(0, Math.Round((end - from).TotalSeconds * format.SampleRate)) * format.Channels : null;
        if (until is { } u && endFade > TimeSpan.Zero && (length is not { } l || u - l <= endFade))
            fadeFrames = (long)Math.Round(endFade.TotalSeconds * format.SampleRate);
    }

    public WaveFormat WaveFormat => source.WaveFormat;

    public int Read(Span<float> buffer)
    {
        if (left is { } l && buffer.Length > l)
            buffer = buffer[..(int)l];
        if (buffer.IsEmpty)
            return 0;

        var read = source.Read(buffer);
        if (left is { } before && fadeFrames > 0)
        {
            var channels = WaveFormat.Channels;
            for (var i = 0; i < read; i++)
            {
                var framesLeft = (before - i + channels - 1) / channels;
                if (framesLeft <= fadeFrames)
                    buffer[i] *= GainProvider.Ramp(framesLeft, fadeFrames);
            }
        }
        left -= read;
        return read;
    }
}
