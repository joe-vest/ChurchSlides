namespace ChurchSlides.App.Tests;

public sealed class SystemReadoutTests
{
    [Fact]
    public void PLT_005_the_readout_shows_working_set_cpu_and_the_last_fade() =>
        Assert.Equal(
            "Working set 182 MB · CPU 4% · Last fade: 2 of 18 frames dropped (longest 50 ms)",
            SystemReadout.Format(182L << 20, 4.2, new FadeFrames(16, 2, 50.4)));

    [Fact]
    public void PLT_005_before_the_first_fade_the_readout_says_so() =>
        Assert.EndsWith("Last fade: none yet", SystemReadout.Format(100L << 20, 0, null));
}
