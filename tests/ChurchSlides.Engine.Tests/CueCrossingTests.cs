using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Audio;

namespace ChurchSlides.Engine.Tests;

/// <summary>The crossing rule the service and the cue editor share (C4.2 decision 4, AUD-004, AUD-006, AUD-010).</summary>
public class CueCrossingTests
{
    private static Id<Slide> S(int n) => new(new Guid(n, 0, 0, new byte[8]));

    private static TimeSpan Sec(double s) => TimeSpan.FromSeconds(s);

    // Trim 5-100 s: the Cues at 1 s and 120 s never fire.
    private static readonly AudioTrack Track = new()
    {
        MediaPath = LibraryRelativePath.Create("media/audio/a.mp3"),
        TrimStart = Sec(5),
        TrimEnd = Sec(100),
        Cues = [new Cue(S(3), Sec(30)), new Cue(S(2), Sec(10)), new Cue(S(9), Sec(1)), new Cue(S(4), Sec(120)), new Cue(S(5), Sec(30))],
    };

    [Fact]
    public void AUD_006_crossing_takes_every_cue_reached_and_the_last_one_wins()
    {
        var crossing = new CueCrossing(Track);
        Assert.Equal(Sec(10), crossing.NextAt);

        Assert.Null(crossing.Cross(Sec(9)));
        Assert.Equal(S(2), crossing.Cross(Sec(10)));
        Assert.Null(crossing.Cross(Sec(11)));
        Assert.Equal(S(5), crossing.Cross(Sec(99))); // 30 s holds two Cues: the later in the list wins
        Assert.Null(crossing.NextAt);
        Assert.Null(crossing.Cross(Sec(200)));
    }

    [Fact]
    public void AUD_010_skip_to_passes_cues_behind_the_position_without_reporting_them()
    {
        var crossing = new CueCrossing(Track);

        crossing.SkipTo(Sec(10));

        Assert.Equal(Sec(30), crossing.NextAt);
        Assert.Null(crossing.Cross(Sec(29)));
        Assert.Equal(S(5), crossing.Cross(Sec(30)));
    }
}
