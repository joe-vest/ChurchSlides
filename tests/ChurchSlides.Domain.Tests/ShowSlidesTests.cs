using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>Slide list operations in the Show editor (C2.4a; SHOW-001, SHOW-002, SHOW-008, TPL-010, TPL-026).</summary>
public class ShowSlidesTests
{
    private static readonly Template TwoBoxes = Tpl(1) with
    {
        Boxes = [new TemplateBox { Name = "title", Geometry = new RectRelative(0, 0, 1, 0.1) }, .. Tpl(1).Boxes],
    };

    private static Show WithBoxes(int count) => ShowOf(Enumerable.Range(1, count).Select(n => SlideOf(n, Box(Rich(Run($"v{n}")), id: n))));

    private static Show Cued(Show show, params int[] slides) => show with
    {
        Audio = new AudioTrack
        {
            MediaPath = LibraryRelativePath.Create("media/audio/song.mp3"),
            Cues = [.. slides.Select(n => new Cue(S(n), TimeSpan.FromSeconds(n)))],
        },
    };

    private static string[] Labels(Show show) => [.. show.Slides.Select(s => s.Label)];

    [Fact]
    public void TPL_026_SHOW_001_add_after_the_current_slide_gives_a_bound_box_per_content_box_and_none_for_copyright()
    {
        var show = ShowSlides.AddAfter(Verses(3), 0, TwoBoxes, "New");

        Assert.Equal(["S1", "New", "S2", "S3"], Labels(show));
        var added = show.Slides[1];
        Assert.Equal(["title", "body"], added.TextBoxes.Select(b => b.TemplateBoxName));
        Assert.All(added.TextBoxes, b => Assert.False(b.IsDetached));
        Assert.All(added.TextBoxes, b => Assert.Empty(b.Content.Paragraphs.SelectMany(p => p.Inlines)));
    }

    [Fact]
    public void SHOW_001_adding_to_an_empty_show_gives_slide_1()
    {
        var show = ShowSlides.AddAfter(ShowOf([]), -1, Tpl(1));

        Assert.Single(show.Slides);
    }

    [Fact]
    public void SHOW_001_add_after_the_last_slide_appends()
    {
        var show = ShowSlides.AddAfter(Verses(2), 1, Tpl(1), "End");

        Assert.Equal(["S1", "S2", "End"], Labels(show));
    }

    [Fact]
    public void DEC_005_SHOW_001_duplicate_inserts_a_copy_after_with_new_slide_and_box_ids_and_no_cues()
    {
        var show = Cued(WithBoxes(3), 2);

        var result = ShowSlides.Duplicate(show, 1);

        Assert.Equal(4, result.Slides.Length);
        var (original, copy) = (result.Slides[1], result.Slides[2]);
        Assert.NotEqual(original.Id, copy.Id);
        Assert.NotEqual(original.TextBoxes[0].Id, copy.TextBoxes[0].Id);
        Assert.Equal(original.Label, copy.Label);
        Assert.Equal(original.TextBoxes[0].Content, copy.TextBoxes[0].Content);
        Assert.Equal([S(2)], result.Audio!.Cues.Select(c => c.SlideId));
    }

    [Fact]
    public void SHOW_001_delete_removes_the_slide_and_its_cues()
    {
        var show = Cued(Verses(3), 1, 2, 3);

        var result = ShowSlides.Delete(show, 1);

        Assert.Equal(["S1", "S3"], Labels(result));
        Assert.Equal([S(1), S(3)], result.Audio!.Cues.Select(c => c.SlideId));
    }

    [Fact]
    public void SHOW_001_deleting_the_only_slide_leaves_an_empty_show()
    {
        Assert.Empty(ShowSlides.Delete(Verses(1), 0).Slides);
    }

    [Theory]
    [InlineData(0, 2, new[] { "S2", "S3", "S1" })]
    [InlineData(2, 0, new[] { "S3", "S1", "S2" })]
    [InlineData(1, 0, new[] { "S2", "S1", "S3" })]
    [InlineData(1, 2, new[] { "S1", "S3", "S2" })]
    public void SHOW_001_move_puts_the_slide_at_the_new_index(int from, int to, string[] expected)
    {
        Assert.Equal(expected, Labels(ShowSlides.Move(Verses(3), from, to)));
    }

    [Theory]
    [InlineData(0, -1)]
    [InlineData(2, 3)]
    [InlineData(1, 1)]
    public void SHOW_001_move_past_the_ends_or_to_the_same_place_does_nothing(int from, int to)
    {
        var show = Verses(3);
        Assert.Same(show, ShowSlides.Move(show, from, to));
    }

    [Fact]
    public void SHOW_002_set_label_changes_only_that_slide()
    {
        var show = ShowSlides.SetLabel(Verses(2), 1, "Chorus");

        Assert.Equal(["S1", "Chorus"], Labels(show));
    }

    [Fact]
    public void TPL_010_set_template_override_on_a_slide_and_clear_it()
    {
        var show = ShowSlides.SetTemplateOverride(Verses(2), 0, I<Template>(7));
        Assert.Equal(I<Template>(7), show.Slides[0].TemplateOverrideId);
        Assert.Null(show.Slides[1].TemplateOverrideId);

        Assert.Null(ShowSlides.SetTemplateOverride(show, 0, null).Slides[0].TemplateOverrideId);
    }

    [Fact]
    public void SLD_006_set_background_override_on_a_slide_and_clear_it()
    {
        var red = new Background { Kind = MediaKind.SolidColor, ColorHex = "#C5221F" };
        var show = ShowSlides.SetBackgroundOverride(Verses(2), 1, red);
        Assert.Null(show.Slides[0].BackgroundOverride);
        Assert.Equal(red, show.Slides[1].BackgroundOverride);

        Assert.Null(ShowSlides.SetBackgroundOverride(show, 1, null).Slides[1].BackgroundOverride);
    }

    [Fact]
    public void SHOW_008_SVC_025_skip_mark_is_refused_on_a_cued_show()
    {
        var result = SkipRules.SetSkippedByDefault(Cued(Verses(3), 1), S(2), true);

        Assert.False(result.Succeeded);
        Assert.False(result.Value.Slides[1].SkippedByDefault);
    }

    [Fact]
    public void An_index_outside_the_list_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ShowSlides.Delete(Verses(2), 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShowSlides.Duplicate(Verses(2), -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShowSlides.AddAfter(Verses(2), 2, Tpl(1)));
    }

    // ---- SCR-022: Insert Scripture (C7.3 decision 4) ----

    private static Slide Labelled(string label) => new() { Id = Id<Slide>.New(), Label = label };

    [Fact]
    public void SCR_022_InsertAfter_puts_slides_after_the_index_in_order()
    {
        var show = ShowSlides.InsertAfter(Verses(3), 1, [Labelled("A"), Labelled("B")]);

        Assert.Equal(["S1", "S2", "A", "B", "S3"], Labels(show));
    }

    [Fact]
    public void SCR_022_InsertAfter_minus_one_puts_them_first()
    {
        var show = ShowSlides.InsertAfter(Verses(2), -1, [Labelled("A"), Labelled("B")]);

        Assert.Equal(["A", "B", "S1", "S2"], Labels(show));
    }

    [Fact]
    public void SCR_022_InsertAfter_into_an_empty_Show()
    {
        var show = ShowSlides.InsertAfter(ShowOf([]), -1, [Labelled("A")]);

        Assert.Equal(["A"], Labels(show));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShowSlides.InsertAfter(Verses(2), 2, [Labelled("A")]));
    }
}
