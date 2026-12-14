namespace ChurchSlides.App.Tests;

/// <summary>Which display the Output goes on, and how (C2.2 decision 6).</summary>
public class OutputPlacementTests
{
    private static readonly DisplayInfo Primary = new(@"\\.\DISPLAY2", new PixelRect(0, 0, 1440, 900), IsPrimary: true, RefreshHz: 60);
    private static readonly DisplayInfo Projector = new(@"\\.\DISPLAY1", new PixelRect(1440, 0, 1024, 768), IsPrimary: false, RefreshHz: 60);
    private static readonly DisplayInfo Third = new(@"\\.\DISPLAY3", new PixelRect(-1920, 0, 1920, 1080), IsPrimary: false, RefreshHz: 50);

    [Fact]
    public void LIVE_001_the_chosen_display_gets_a_full_screen_output()
    {
        var placement = OutputPlacement.Choose([Primary, Projector, Third], @"\\.\DISPLAY3");

        Assert.True(placement.FullScreen);
        Assert.Equal(Third, placement.Display);
        Assert.Equal(Third.Bounds, placement.Bounds);
        Assert.Null(placement.Notice);
    }

    [Fact]
    public void LIVE_001_display_names_match_without_regard_to_case()
    {
        var placement = OutputPlacement.Choose([Primary, Projector], @"\\.\display1");

        Assert.True(placement.FullScreen);
        Assert.Equal(Projector, placement.Display);
    }

    [Fact]
    public void LIVE_001_unset_uses_the_first_display_that_is_not_the_primary()
    {
        var placement = OutputPlacement.Choose([Primary, Projector, Third], null);

        Assert.True(placement.FullScreen);
        Assert.Equal(Projector, placement.Display);
        Assert.Equal(new PixelSize(1024, 768), placement.Size);
    }

    [Fact]
    public void LIVE_002_a_missing_chosen_display_gives_a_window_on_the_primary_with_a_notice()
    {
        var placement = OutputPlacement.Choose([Primary, Projector], @"\\.\DISPLAY7");

        Assert.False(placement.FullScreen);
        Assert.Equal(Primary, placement.Display);
        Assert.Equal(@"The Output display \\.\DISPLAY7 isn't connected. When you present, the Output opens in a window on the main display.", placement.Notice);
    }

    [Fact]
    public void LIVE_002_only_one_display_gives_a_half_size_window_centered_on_it_with_a_notice()
    {
        var placement = OutputPlacement.Choose([Primary], null);

        Assert.False(placement.FullScreen);
        Assert.Equal(new PixelRect(360, 225, 720, 450), placement.Bounds);
        Assert.Equal("No second display found. When you present, the Output opens in a window on the main display.", placement.Notice);
    }

    [Fact]
    public void LIVE_002_a_display_coming_back_moves_the_output_full_screen_again()
    {
        var unplugged = OutputPlacement.Choose([Primary], @"\\.\DISPLAY1");

        var back = OutputPlacement.Choose([Primary, Projector], @"\\.\DISPLAY1");

        Assert.False(unplugged.FullScreen);
        Assert.True(back.FullScreen);
        Assert.Equal(Projector, back.Display);
    }

    [Fact]
    public void LIVE_002_no_displays_at_all_still_gives_a_window()
    {
        var placement = OutputPlacement.Choose([], null);

        Assert.False(placement.FullScreen);
        Assert.True(placement.Size.Width > 0 && placement.Size.Height > 0);
    }
}
