namespace ChurchSlides.Audio.Tests;

/// <summary>The guard against <c>Mp3FileReader</c>'s silent reads after a seek (C4.1 decision 8, STATUS C0.4a).</summary>
public sealed class PrimedReaderTests
{
    private static PrimedReader Primed(FakeStream stream) => new(stream, () => stream.Now, () => { });

    [Fact]
    public void AUD_018_silent_reads_after_a_seek_are_dropped()
    {
        using var stream = new FakeStream(TimeSpan.FromSeconds(10)) { StallReads = 5 };
        stream.CurrentTime = TimeSpan.FromSeconds(2);
        var reader = Primed(stream);

        reader.Prime();
        var buffer = new byte[400];
        var read = reader.Read(buffer);

        Assert.Equal(0, stream.StallsLeft);
        Assert.Equal(buffer.Length, read);
        Assert.All(Enumerable.Range(0, read / 2), i => Assert.Equal(FakeStream.Sample, BitConverter.ToInt16(buffer, i * 2)));
        Assert.Equal(TimeSpan.FromSeconds(2.2), stream.CurrentTime); // nothing real was lost: 0.2 s read, 0.2 s on
    }

    [Fact]
    public void AUD_018_gives_up_after_200_ms_and_plays_on()
    {
        using var stream = new FakeStream(TimeSpan.FromSeconds(10)) { StallReads = 1000 };
        stream.CurrentTime = TimeSpan.FromSeconds(2);
        var reader = Primed(stream);

        reader.Prime();

        Assert.Equal(PrimedReader.GiveUpAfter, stream.Now);
        Assert.Equal(100, reader.Read(new byte[100])); // the output gets what the reader gives
    }

    [Fact]
    public void AUD_018_a_reader_that_does_not_stall_loses_nothing()
    {
        using var stream = new FakeStream(TimeSpan.FromSeconds(1));
        var reader = Primed(stream);

        reader.Prime();
        var total = 0;
        var buffer = new byte[300];
        for (int read; (read = reader.Read(buffer)) > 0;)
            total += read;

        Assert.Equal(stream.Length, total);
    }
}
