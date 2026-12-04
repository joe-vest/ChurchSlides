using NAudio.Wave;

namespace ChurchSlides.Audio;

/// <summary>
/// The peaks behind the Audio tab's waveform (AUD-012, C5.2g decision 2): the song split into equal slices, each
/// keeping its loudest absolute sample (the louder channel) as 0..255. Streams through the samples, so memory stays
/// flat however long the song (rule 6).
/// </summary>
public static class WaveformPeaks
{
    /// <summary>Enough detail for a timeline up to about 2,000 px.</summary>
    public const int Slices = 2000;

    private const int BufferFrames = 16 * 1024;

    /// <summary>
    /// Slices <paramref name="samples"/> by <paramref name="totalSamples"/> (interleaved, as Read returns them).
    /// More samples than announced land in the last slice; fewer than <paramref name="slices"/> still fill every slice.
    /// Throws <see cref="OperationCanceledException"/> when cancelled.
    /// </summary>
    public static byte[] Compute(ISampleProvider samples, long totalSamples, int slices = Slices, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(samples);
        ArgumentOutOfRangeException.ThrowIfLessThan(slices, 1);
        var channels = samples.WaveFormat.Channels;
        var totalFrames = Math.Max(1, totalSamples / channels);
        var loudest = new float[slices];
        var buffer = new float[BufferFrames * channels];
        long frame = 0;

        while (true)
        {
            cancel.ThrowIfCancellationRequested();
            var read = samples.Read(buffer);
            if (read <= 0)
                break;
            for (var i = 0; i + channels <= read; i += channels, frame++)
            {
                var peak = 0f;
                for (var c = 0; c < channels; c++)
                    peak = Math.Max(peak, Math.Abs(buffer[i + c]));

                // A frame covers its slice, or every slice it spans when there are fewer frames than slices.
                var first = (int)Math.Min(slices - 1, frame * slices / totalFrames);
                var end = (int)Math.Min(slices, Math.Max(first + 1, (frame + 1) * slices / totalFrames));
                for (var s = first; s < end; s++)
                    loudest[s] = Math.Max(loudest[s], peak);
            }
        }

        return [.. loudest.Select(p => (byte)Math.Round(Math.Min(1f, p) * 255, MidpointRounding.AwayFromZero))];
    }

    /// <summary>The peaks of the MP3 at <paramref name="path"/>, or null when it is missing or unreadable (SAFE-006).</summary>
    public static byte[]? Read(string path, CancellationToken cancel = default)
    {
        if (!File.Exists(path)) return null;
        try
        {
            using var reader = new Mp3FileReader(path);
            var totalSamples = reader.Length / (reader.WaveFormat.BitsPerSample / 8);
            return Compute(reader.ToSampleProvider(), totalSamples, Slices, cancel);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException or ArgumentException or FormatException)
        {
            return null; // the ruler still shows, with the "Audio file missing" message (C5.2g decision 6)
        }
    }
}
