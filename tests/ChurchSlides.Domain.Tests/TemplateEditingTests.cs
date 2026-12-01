using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>Template and Template Box rules (C3.1a decisions 7 and 9; TPL-001, TPL-002, TPL-014).</summary>
public class TemplateEditingTests
{
    private static Template Of(TemplateEditResult result) => result.Template;

    // ---- New, Duplicate, names -----------------------------------------------------------

    [Fact]
    public void TPL_001_a_new_template_has_a_body_and_a_copyright_box_and_a_new_id()
    {
        var template = TemplateEditing.New("Hymns");

        Assert.Equal("Hymns", template.Name);
        Assert.False(template.Id.IsEmpty);
        Assert.NotEqual(TemplateResolver.Fallback.Id, template.Id);
        Assert.Contains(template.Boxes, b => b.Name == "body" && !b.IsCopyrightBox);
        Assert.Single(template.Boxes, b => b.IsCopyrightBox);
        Assert.Equal(MediaKind.SolidColor, template.Background.Kind);
    }

    [Fact]
    public void TPL_002_duplicate_gets_a_new_id_a_copy_name_and_the_same_background_and_boxes()
    {
        var original = Tpl(1);

        var copy = TemplateEditing.Duplicate(original, [original]);

        Assert.NotEqual(original.Id, copy.Id);
        Assert.Equal("T1 (copy)", copy.Name);
        Assert.Equal(original.Background, copy.Background);
        Assert.Equal(original.Boxes.ToArray(), copy.Boxes.ToArray());
    }

    [Fact]
    public void TPL_002_a_second_duplicate_gets_a_numbered_copy_name()
    {
        var original = Tpl(1);
        var first = TemplateEditing.Duplicate(original, [original]);

        var second = TemplateEditing.Duplicate(original, [original, first]);

        Assert.Equal("T1 (copy 2)", second.Name);
    }

    [Fact]
    public void TPL_002_unique_name_numbers_a_taken_name_ignoring_case()
    {
        Assert.Equal("New Template", TemplateEditing.UniqueName("New Template", [Tpl(1)]));
        Assert.Equal("New Template 2", TemplateEditing.UniqueName("New Template", [Tpl(1) with { Name = "new template" }]));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("t2")]
    public void TPL_002_rename_refuses_an_empty_or_taken_name_ignoring_case(string name)
    {
        var result = TemplateEditing.Rename(Tpl(1), name, [Tpl(1), Tpl(2)]);

        Assert.False(result.Succeeded);
        Assert.Equal("T1", result.Template.Name);
    }

    [Fact]
    public void TPL_002_rename_trims_and_may_change_only_the_case_of_its_own_name()
    {
        Assert.Equal("Hymns", Of(TemplateEditing.Rename(Tpl(1), "  Hymns ", [Tpl(1), Tpl(2)])).Name);
        Assert.Equal("t1", Of(TemplateEditing.Rename(Tpl(1), "t1", [Tpl(1), Tpl(2)])).Name);
    }

    // ---- Boxes ---------------------------------------------------------------------------

    [Fact]
    public void TPL_001_add_box_names_it_box_2_then_box_3_at_the_centre()
    {
        var once = TemplateEditing.AddBox(Tpl(1));
        var twice = TemplateEditing.AddBox(once.Template);

        Assert.True(once.Succeeded);
        Assert.Equal("box 2", once.Template.Boxes[^1].Name);
        Assert.Equal("box 3", twice.Template.Boxes[^1].Name);
        var g = once.Template.Boxes[^1].Geometry;
        Assert.Equal(0.5, g.X + (g.Width / 2), 6);
        Assert.Equal(0.5, g.Y + (g.Height / 2), 6);
        Assert.False(once.Template.Boxes[^1].IsCopyrightBox);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("COPYRIGHT")]
    public void TPL_001_rename_box_refuses_an_empty_or_duplicate_name_ignoring_case(string name)
    {
        var result = TemplateEditing.RenameBox(Tpl(1), "body", name);

        Assert.False(result.Succeeded);
        Assert.Equal("body", result.Template.Boxes[0].Name);
    }

    [Fact]
    public void TPL_001_rename_box_trims_the_name()
    {
        var result = TemplateEditing.RenameBox(Tpl(1), "body", " verse ");

        Assert.True(result.Succeeded);
        Assert.Equal("verse", result.Template.Boxes[0].Name);
    }

    [Fact]
    public void TPL_001_an_unknown_box_is_refused()
    {
        Assert.False(TemplateEditing.RenameBox(Tpl(1), "nope", "x").Succeeded);
        Assert.False(TemplateEditing.RemoveBox(Tpl(1), "nope").Succeeded);
        Assert.False(TemplateEditing.MoveBox(Tpl(1), "nope", new RectRelative(0, 0, 1, 1)).Succeeded);
    }

    [Fact]
    public void TPL_001_removing_the_last_content_box_is_refused()
    {
        var result = TemplateEditing.RemoveBox(Tpl(1), "body");

        Assert.False(result.Succeeded);
        Assert.Equal(2, result.Template.Boxes.Length);
    }

    [Fact]
    public void TPL_001_a_content_box_can_be_removed_while_another_is_left_and_the_copyright_box_always()
    {
        var two = TemplateEditing.AddBox(Tpl(1)).Template;

        Assert.DoesNotContain(Of(TemplateEditing.RemoveBox(two, "BODY")).Boxes, b => b.Name == "body");
        Assert.DoesNotContain(Of(TemplateEditing.RemoveBox(Tpl(1), "copyright")).Boxes, b => b.IsCopyrightBox);
    }

    [Fact]
    public void TPL_001_ticking_a_second_copyright_box_moves_the_mark()
    {
        var two = TemplateEditing.AddBox(Tpl(1)).Template;

        var result = TemplateEditing.SetCopyrightBox(two, "box 2");

        Assert.True(result.Succeeded);
        Assert.Equal("box 2", Assert.Single(result.Template.Boxes, b => b.IsCopyrightBox).Name);
    }

    [Fact]
    public void TPL_001_clearing_the_copyright_box_leaves_none()
    {
        var result = TemplateEditing.SetCopyrightBox(Tpl(1), null);

        Assert.True(result.Succeeded);
        Assert.DoesNotContain(result.Template.Boxes, b => b.IsCopyrightBox);
    }

    [Fact]
    public void TPL_001_marking_the_only_content_box_as_copyright_is_refused()
    {
        var result = TemplateEditing.SetCopyrightBox(Tpl(1), "body");

        Assert.False(result.Succeeded);
        Assert.Equal("copyright", Assert.Single(result.Template.Boxes, b => b.IsCopyrightBox).Name);
    }

    [Theory]
    [InlineData(-0.2, -0.1, 0.5, 0.5, 0, 0, 0.5, 0.5)] // pushed back inside
    [InlineData(0.8, 0.9, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5)] // pulled back from the far edges
    [InlineData(0.1, 0.1, 1.5, 0.001, 0, 0.1, 1, 0.02)] // too wide, too short
    public void TPL_001_a_moved_box_is_clamped_inside_the_canvas_with_a_minimum_size(
        double x, double y, double w, double h, double ex, double ey, double ew, double eh)
    {
        var result = TemplateEditing.MoveBox(Tpl(1), "body", new RectRelative(x, y, w, h));

        Assert.True(result.Succeeded);
        var g = result.Template.Boxes[0].Geometry;
        Assert.Equal(ex, g.X, 6);
        Assert.Equal(ey, g.Y, 6);
        Assert.Equal(ew, g.Width, 6);
        Assert.Equal(eh, g.Height, 6);
    }

    [Fact]
    public void TPL_001_set_defaults_and_background_change_only_what_they_name()
    {
        var defaults = new TextDefaults { FontFamily = "Times New Roman", FontSizeRelative = 0.0889, Bold = true };
        var background = new Background { Kind = MediaKind.SolidColor, ColorHex = "#0B2545" };

        var template = Of(TemplateEditing.SetDefaults(Tpl(1), "Body", defaults));
        template = Of(TemplateEditing.SetBackground(template, background));

        Assert.Equal(defaults, template.Boxes[0].Defaults);
        Assert.Equal(Tpl(1).Boxes[1], template.Boxes[1]);
        Assert.Equal(background, template.Background);
    }
}
