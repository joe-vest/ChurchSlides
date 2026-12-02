using System.Diagnostics;
using NAudio.Wave;

namespace ChurchSlides.Audio;

/// <summary>
/// Reads a seeked file for the output, first waiting out NAudio 3.3's <c>Mp3FileReader</c> quirk (C4.1 decision 8): straight
/// after some seeks, reads return zeros without moving the reader, for about 50 ms of wall time, then the right audio.
/// Played, those zeros would put the output's position ahead of the sound. <see cref="Prime"/> drops them (giving up
/// after <see cref="GiveUpAfter"/>) and keeps the first real block for the output's first read.
/// </summary>
internal sealed class PrimedReader(WaveStream source, Func<TimeSpan> now, Action wait) : IWaveProvider
{
    public static readonly TimeSpan GiveUpAfter = TimeSpan.FromMilliseconds(200);

    private byte[] pending = [];
    private int pendingAt;

    /// <summary>Times the wait on the stopwatch clock and sleeps between tries.</summary>
    public PrimedReader(WaveStream source)
        : this(source, () => Stopwatch.GetElapsedTime(0), () => Thread.Sleep(1))
    {
    }

    public WaveFormat WaveFormat => source.WaveFormat;

    /// <summary>Call after the seek, before the output starts. Reads about 50 ms, dropping silent reads that didn't move.</summary>
    public void Prime()
    {
        var format = source.WaveFormat;
        var block = new byte[Math.Max(format.BlockAlign, format.AverageBytesPerSecond / 20 / format.BlockAlign * format.BlockAlign)];
        var started = now();
        while (true)
        {
            var before = source.Position;
            var read = source.Read(block);
            var stalled = read > 0 && source.Position == before && block.AsSpan(0, read).IndexOfAnyExcept((byte)0) < 0;
            if (!stalled)
            {
                pending = block[..read];
                return;
            }

            if (now() - started >= GiveUpAfter)
                return; // play on: nothing real to keep
            wait();
        }
    }

    public int Read(Span<byte> buffer)
    {
        var taken = 0;
        if (pendingAt < pending.Length)
        {
            taken = Math.Min(buffer.Length, pending.Length - pendingAt);
            pending.AsSpan(pendingAt, taken).CopyTo(buffer);
            pendingAt += taken;
            if (taken == buffer.Length)
                return taken;
        }

        return taken + source.Read(buffer[taken..]);
    }
}
