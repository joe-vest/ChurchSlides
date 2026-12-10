using ChurchSlides.App.Editing;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The font menus of the Show Editor and Template Editor (SLD-021e, C10.9 decision 6).</summary>
public sealed class FontMenuTests
{
    private static readonly InstalledFonts Installed = new(["Segoe UI", "Arial", "Georgia"]);

    [Fact]
    public void SLD_021e_menu_lists_standard_fonts_divider_then_installed()
    {
        var menu = FontMenu.Build(["Georgia", "Arial"], Installed);

        Assert.Equal(["Georgia", "Arial", "", "Arial", "Georgia", "Segoe UI"], menu.Select(i => i.Name));
        Assert.Equal([false, false, true, false, false, false], menu.Select(i => i.IsDivider));
        Assert.Equal([true, true, false, false, false, false], menu.Select(i => i.IsStandard));
        Assert.NotEqual(menu[0], menu[4]); // the standard Georgia and the A–Z one are separate items, so each can be picked
    }

    [Fact]
    public void SLD_021e_menu_marks_a_standard_font_not_installed()
    {
        var menu = FontMenu.Build(["Gill Sans", "georgia"], Installed);

        Assert.Equal(["Gill Sans (not installed on this computer)", "georgia"], menu.Take(2).Select(i => i.Display));
        Assert.DoesNotContain(menu.Skip(3), i => i.Name == "Gill Sans");
    }

    [Fact]
    public void SLD_021e_no_standard_fonts_means_no_divider()
    {
        var menu = FontMenu.Build([], Installed);

        Assert.Equal(["Arial", "Georgia", "Segoe UI"], menu.Select(i => i.Display));
        Assert.DoesNotContain(menu, i => i.IsDivider);
    }
}
