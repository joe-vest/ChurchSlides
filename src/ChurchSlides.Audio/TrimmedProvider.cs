using NAudio.Wave;

namespace ChurchSlides.Audio;

/// <summary>
/// Ends exactly at Trim End (AUD-003), counted in samples from where playback started, or runs to the file's end when
/// there is no Trim End. Ending makes the output stop by itself, which raises AudioEnded (ACT-016).
/// </summary>
internal sealed class TrimmedProvider(ISampleProvider source, TimeSpan from, TimeSpan? until) : ISampleProvider
{
    private long? left = until is { } end
        ? (long)Math.Max(0, Math.Round((end - from).TotalSeconds * source.WaveFormat.SampleRate)) * source.WaveFormat.Channels
        : null;

    public WaveFormat WaveFormat => source.WaveFormat;

    public int Read(Span<float> buffer)
    {
        if (left is { } l && buffer.Length > l)
            buffer = buffer[..(int)l];
        if (buffer.IsEmpty)
            return 0;

        var read = source.Read(buffer);
        left -= read;
        return read;
    }
}
