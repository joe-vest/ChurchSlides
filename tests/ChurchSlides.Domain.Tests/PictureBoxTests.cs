using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Serialization;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>Picture Boxes in the model, the files, the resolver and the shared editing rules (C3.1Ma: SLD-030, SLD-032, SLD-033).</summary>
public class PictureBoxTests
{
    private static readonly RectRelative Corner = new(0.75, 0.05, 0.2, 0.2);

    private static SlidePictureBox Pic(string file = "media/images/logo.png", RectRelative? geometry = null, BackgroundFit fit = BackgroundFit.Fit) =>
        new() { Geometry = geometry ?? Corner, MediaPath = LibraryRelativePath.Create(file), Fit = fit };

    // ---- Files (decision 3) ----

    [Fact]
    public void SLD_030_a_show_with_picture_boxes_round_trips_through_a_show_file()
    {
        var slide = SlideOf(1, Box(Rich(Run("Peace")))) with { PictureBoxes = [Pic(), Pic("media/images/cross.jpg", fit: BackgroundFit.Fill)] };
        var json = VersionedFile.Serialize(ShowOf([slide]));

        var loaded = VersionedFile.Deserialize<Show>(json);

        Assert.Equal(LoadStatus.Ok, loaded.Status);
        Assert.Equal([Pic(), Pic("media/images/cross.jpg", fit: BackgroundFit.Fill)], loaded.Value!.Slides[0].PictureBoxes.ToArray());
        Assert.Equal(json, VersionedFile.Serialize(loaded.Value!));
        Assert.Contains("\"pictureBoxes\"", json);
        Assert.Contains("\"fit\": \"Fill\"", json);
    }

    [Fact]
    public void SLD_033_a_template_with_picture_boxes_round_trips_through_a_template_file()
    {
        var template = Tpl(1) with { PictureBoxes = [Pic()] };
        var json = VersionedFile.Serialize(template);

        var loaded = VersionedFile.Deserialize<Template>(json);

        Assert.Equal(LoadStatus.Ok, loaded.Status);
        Assert.Equal([Pic()], loaded.Value!.PictureBoxes.ToArray());
        Assert.Equal(json, VersionedFile.Serialize(loaded.Value!));
    }

    [Fact]
    public void SLD_030_shows_and_templates_without_pictures_are_written_as_before_and_read_with_an_empty_list()
    {
        var showJson = VersionedFile.Serialize(ShowOf([SlideOf(1)]));
        var templateJson = VersionedFile.Serialize(Tpl(1));

        Assert.DoesNotContain("picture", showJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("picture", templateJson, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(VersionedFile.Deserialize<Show>(showJson).Value!.Slides[0].PictureBoxes.ToArray());
        Assert.Empty(VersionedFile.Deserialize<Template>(templateJson).Value!.PictureBoxes.ToArray());
    }

    // ---- SlideResolver (decision 4) ----

    [Fact]
    public void SLD_030_a_slides_pictures_reach_the_model_in_order()
    {
        var template = Tpl(1);
        var slide = SlideOf(1) with { PictureBoxes = [Pic("media/images/a.png"), Pic("media/images/b.png", fit: BackgroundFit.Stretch)] };

        var model = SlideResolver.Resolve(slide, Ctx(ShowOf([slide], defaultTemplate: template.Id), Set([template])));

        Assert.Equal(
            [new RenderPicture(Corner, LibraryRelativePath.Create("media/images/a.png"), BackgroundFit.Fit),
             new RenderPicture(Corner, LibraryRelativePath.Create("media/images/b.png"), BackgroundFit.Stretch)],
            model.Pictures.ToArray());
    }

    [Fact]
    public void SLD_033_the_templates_pictures_come_first_then_the_slides()
    {
        var template = Tpl(1) with { PictureBoxes = [Pic("media/images/template.png")] };
        var slide = SlideOf(1) with { PictureBoxes = [Pic("media/images/slide.png")] };

        var model = SlideResolver.Resolve(slide, Ctx(ShowOf([slide], defaultTemplate: template.Id), Set([template])));

        Assert.Equal(["media/images/template.png", "media/images/slide.png"], model.Pictures.Select(p => p.MediaPath.Value));
    }

    [Fact]
    public void SLD_033_TPL_003_changing_the_templates_pictures_changes_the_model_with_the_slide_unchanged()
    {
        var slide = SlideOf(1);
        var before = Tpl(1);
        var after = TemplateEditing.SetPictureBoxes(before, [Pic()]);

        var show = ShowOf([slide], defaultTemplate: before.Id);
        Assert.Empty(SlideResolver.Resolve(slide, Ctx(show, Set([before]))).Pictures);
        Assert.Single(SlideResolver.Resolve(slide, Ctx(show, Set([after]))).Pictures);
    }

    [Fact]
    public void SLD_033_the_built_in_plain_template_has_no_pictures() =>
        Assert.Empty(TemplateResolver.Fallback.PictureBoxes.ToArray());

    // ---- PictureBoxEditing (decision 11) ----

    [Fact]
    public void SLD_032_add_appends()
    {
        var boxes = PictureBoxEditing.Add([Pic("media/images/a.png")], Pic("media/images/b.png"));
        Assert.Equal(["media/images/a.png", "media/images/b.png"], boxes.Select(b => b.MediaPath.Value));
    }

    [Theory]
    [InlineData(-0.2, 0.1, 0.3, 0.3, 0, 0.1, 0.3, 0.3)]
    [InlineData(0.9, 0.9, 0.3, 0.3, 0.7, 0.7, 0.3, 0.3)]
    [InlineData(0.5, 0.5, 0.001, 0.0, 0.5, 0.5, 0.02, 0.02)]
    [InlineData(0.2, 0.2, 1.5, 0.3, 0, 0.2, 1, 0.3)]
    public void SLD_032_move_clamps_inside_the_canvas_with_a_2_percent_minimum(
        double x, double y, double w, double h, double ex, double ey, double ew, double eh)
    {
        var moved = PictureBoxEditing.Move([Pic(), Pic()], 1, new RectRelative(x, y, w, h));

        Assert.Equal(Corner, moved[0].Geometry);
        var g = moved[1].Geometry;
        Assert.Equal(ex, g.X, 9);
        Assert.Equal(ey, g.Y, 9);
        Assert.Equal(ew, g.Width, 9);
        Assert.Equal(eh, g.Height, 9);
    }

    [Fact]
    public void SLD_032_set_fit_changes_only_that_picture()
    {
        var boxes = PictureBoxEditing.SetFit([Pic(), Pic()], 0, BackgroundFit.Stretch);
        Assert.Equal([BackgroundFit.Stretch, BackgroundFit.Fit], boxes.Select(b => b.Fit));
    }

    [Fact]
    public void SLD_032_remove_takes_that_picture_out()
    {
        var boxes = PictureBoxEditing.Remove([Pic("media/images/a.png"), Pic("media/images/b.png")], 0);
        Assert.Equal(["media/images/b.png"], boxes.Select(b => b.MediaPath.Value));
    }

    [Fact]
    public void SLD_032_an_index_outside_the_list_throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => PictureBoxEditing.Remove([Pic()], 1));

    [Theory]
    [InlineData(400, 200, 16.0 / 10)] // wide
    [InlineData(200, 400, 16.0 / 10)] // tall
    [InlineData(300, 300, 16.0 / 10)] // square
    [InlineData(400, 200, 4.0 / 3)]
    [InlineData(200, 400, 4.0 / 3)]
    [InlineData(300, 300, 4.0 / 3)]
    public void SLD_032_new_geometry_is_centered_aspect_true_and_30_percent_on_the_longer_side(int width, int height, double canvasRatio)
    {
        var g = PictureBoxEditing.NewGeometry(width, height, canvasRatio);

        Assert.Equal(0.5, g.X + (g.Width / 2), 9);
        Assert.Equal(0.5, g.Y + (g.Height / 2), 9);
        Assert.Equal((double)width / height, g.Width * canvasRatio / g.Height, 9); // the box's shape on screen is the image's
        Assert.Equal(0.3, Math.Max(g.Width, g.Height), 9);
        Assert.True(g.Width <= 0.3 + 1e-9 && g.Height <= 0.3 + 1e-9);
    }

    [Fact]
    public void SLD_032_new_geometry_for_an_unreadable_image_size_is_a_30_percent_square_on_screen()
    {
        var g = PictureBoxEditing.NewGeometry(0, 0, 16.0 / 10);
        Assert.Equal(g.Width * 16.0 / 10, g.Height, 9);
        Assert.Equal(0.3, g.Height, 9);
    }

    [Fact]
    public void SLD_032_show_slides_set_picture_boxes_replaces_that_slides_list()
    {
        var show = ShowOf([SlideOf(1), SlideOf(2)]);

        var changed = ShowSlides.SetPictureBoxes(show, 1, [Pic()]);

        Assert.Empty(changed.Slides[0].PictureBoxes.ToArray());
        Assert.Equal([Pic()], changed.Slides[1].PictureBoxes.ToArray());
    }

    [Fact]
    public void SLD_032_duplicating_a_slide_keeps_its_pictures()
    {
        var show = ShowOf([SlideOf(1) with { PictureBoxes = [Pic()] }]);
        Assert.Equal([Pic()], ShowSlides.Duplicate(show, 0).Slides[1].PictureBoxes.ToArray());
    }
}
