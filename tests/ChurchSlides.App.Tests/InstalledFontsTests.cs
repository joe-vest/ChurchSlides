namespace ChurchSlides.App.Tests;

/// <summary>The fonts WPF can draw on this computer (C10.9 decision 3).</summary>
public class InstalledFontsTests
{
    [Fact]
    public void SLD_021d_names_are_A_to_Z_once_each_and_match_ignoring_case()
    {
        var fonts = new InstalledFonts(["Segoe UI", "arial", "Georgia", "Arial"]);

        Assert.Equal(["arial", "Georgia", "Segoe UI"], fonts.Names);
        Assert.True(fonts.Contains("ARIAL"));
        Assert.True(fonts.Contains("segoe ui"));
        Assert.False(fonts.Contains("Gill Sans"));
    }

    [Fact]
    public void SLD_021d_this_computer_has_some_fonts() =>
        Assert.Contains("Segoe UI", InstalledFonts.FromSystem().Names);
}
