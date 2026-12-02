using NAudio.Wave;

namespace ChurchSlides.Audio.Tests;

/// <summary>
/// A 16-bit mono "file" at 1000 samples a second with every sample 1000, so lengths and positions are easy to count.
/// <see cref="StallReads"/> reads after a seek return zeros without moving, as <c>Mp3FileReader</c> 3.3 does after some
/// seeks; each one advances <see cref="Now"/> by 10 ms, standing in for wall time.
/// </summary>
internal sealed class FakeStream(TimeSpan length) : WaveStream
{
    public const short Sample = 1000;

    private long position;

    public override WaveFormat WaveFormat { get; } = new(1000, 16, 1);

    public override long Length => (long)(length.TotalSeconds * WaveFormat.AverageBytesPerSecond);

    public override long Position
    {
        get => position;
        set
        {
            position = value;
            StallsLeft = StallReads;
        }
    }

    public int StallReads { get; set; }

    public int StallsLeft { get; private set; }

    public TimeSpan Now { get; private set; }

    public bool IsDisposed { get; private set; }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        if (StallsLeft > 0)
        {
            StallsLeft--;
            Now += TimeSpan.FromMilliseconds(10);
            buffer.Clear();
            return buffer.Length;
        }

        var count = (int)Math.Min(buffer.Length, Length - position) & ~1;
        for (var i = 0; i < count; i += 2)
            BitConverter.TryWriteBytes(buffer[i..], Sample);
        position += count;
        return count;
    }

    protected override void Dispose(bool disposing)
    {
        IsDisposed = true;
        base.Dispose(disposing);
    }
}
