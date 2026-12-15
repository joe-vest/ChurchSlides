using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The entries of the Align, Vertical and Line spacing drop-downs (C11.3 decision 8, SLD-023).</summary>
public class BoxSettingChoicesTests
{
    private static string Spacing(double s) => BoxSettingChoices.SpacingName(s);

    [Fact]
    public void SLD_023_the_template_entry_names_the_templates_value_and_comes_first()
    {
        var align = BoxSettingChoices.HAlign(null, HorizontalAlign.Center);
        Assert.Equal(["Template (Center)", "Left", "Center", "Right"], align.Entries.Select(e => e.Name));
        Assert.Equal([null, HorizontalAlign.Left, HorizontalAlign.Center, HorizontalAlign.Right], align.Entries.Select(e => e.Value));

        var vertical = BoxSettingChoices.VAlign(null, VerticalAlign.Top);
        Assert.Equal(["Template (Top)", "Top", "Middle", "Bottom"], vertical.Entries.Select(e => e.Name));

        var spacing = BoxSettingChoices.LineSpacing(null, 1.0);
        Assert.Equal([$"Template ({Spacing(1.0)})", Spacing(0.8), Spacing(1.0), Spacing(1.2), Spacing(1.5), Spacing(2.0)], spacing.Entries.Select(e => e.Name));
    }

    [Fact]
    public void SLD_023_a_box_on_template_checks_the_template_entry_and_shows_the_templates_icon()
    {
        var align = BoxSettingChoices.HAlign(null, HorizontalAlign.Right);
        Assert.Equal(0, align.Checked);
        Assert.Equal("Icon.AlignRight", align.ShownIcon);
        Assert.Equal("Icon.AlignRight", align.Entries[0].Icon);
    }

    [Fact]
    public void SLD_023_a_box_with_its_own_value_checks_it_and_shows_its_icon()
    {
        var align = BoxSettingChoices.HAlign(HorizontalAlign.Left, HorizontalAlign.Center);
        Assert.Equal(HorizontalAlign.Left, align.CheckedEntry.Value);
        Assert.Equal("Icon.AlignLeft", align.ShownIcon);

        var vertical = BoxSettingChoices.VAlign(VerticalAlign.Bottom, VerticalAlign.Middle);
        Assert.Equal(VerticalAlign.Bottom, vertical.CheckedEntry.Value);
        Assert.Equal("Icon.AlignBottom", vertical.ShownIcon);

        var spacing = BoxSettingChoices.LineSpacing(1.5, 1.0);
        Assert.Equal(1.5, spacing.CheckedEntry.Value);
        Assert.Equal(BoxSettingChoices.SpacingIcon, spacing.ShownIcon);
    }

    [Fact]
    public void SLD_023_a_spacing_not_in_the_list_is_listed_in_order_and_checked()
    {
        var spacing = BoxSettingChoices.LineSpacing(1.3, 1.0);
        Assert.Equal([null, 0.8, 1.0, 1.2, 1.3, 1.5, 2.0], spacing.Entries.Select(e => e.Value));
        Assert.Equal(1.3, spacing.CheckedEntry.Value);

        var template = BoxSettingChoices.LineSpacing(1.75);
        Assert.Equal([0.8, 1.0, 1.2, 1.5, 1.75, 2.0], template.Entries.Select(e => e.Value));
        Assert.Equal(1.75, template.CheckedEntry.Value);
        Assert.Equal(Spacing(1.75), template.CheckedEntry.Name);
    }

    [Fact]
    public void SLD_023_the_template_editors_choices_have_no_template_entry()
    {
        var align = BoxSettingChoices.HAlign(HorizontalAlign.Center);
        Assert.Equal(["Left", "Center", "Right"], align.Entries.Select(e => e.Name));
        Assert.Equal(HorizontalAlign.Center, align.CheckedEntry.Value);
        Assert.Equal("Icon.AlignCenter", align.ShownIcon);

        var vertical = BoxSettingChoices.VAlign(VerticalAlign.Middle);
        Assert.Equal(["Top", "Middle", "Bottom"], vertical.Entries.Select(e => e.Name));
        Assert.Equal("Icon.AlignMiddle", vertical.ShownIcon);

        var spacing = BoxSettingChoices.LineSpacing(1.2);
        Assert.DoesNotContain(spacing.Entries, e => e.Value is null);
        Assert.Equal(1.2, spacing.CheckedEntry.Value);
    }
}
