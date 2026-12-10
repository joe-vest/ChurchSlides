using System.Collections.Immutable;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Import;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>New Show from text: the Show made from parsed text (C10.7; IMP-003, TPL-026, TPL-027, SHOW-004).</summary>
public class ShowFactoryTests
{
    private static readonly Template TitleAndBody = Tpl(1) with
    {
        Boxes = [new TemplateBox { Name = "lyrics", Geometry = new RectRelative(0, 0, 1, 0.5) }, .. Tpl(1).Boxes],
    };

    private static readonly TemplateSet Templates = Set([TitleAndBody], libraryDefault: I<Template>(1));

    private static Show Make(string text, ShowKind kind = ShowKind.Song, TemplateSet? templates = null) =>
        ShowFactory.FromText(" Song ", kind, I<Category>(1), ShowText.Parse(text), templates ?? Templates);

    [Fact]
    public void IMP_003_TPL_026_slides_have_bound_boxes_and_the_text_in_the_first_content_box()
    {
        var show = Make("[Verse 1]\nline one\n\nChorus");

        Assert.Equal(["Verse 1", "Chorus"], show.Slides.Select(s => s.Label));
        Assert.All(show.Slides, s => Assert.Equal(["lyrics", "body"], s.TextBoxes.Select(b => b.TemplateBoxName)));
        Assert.All(show.Slides.SelectMany(s => s.TextBoxes), b => Assert.False(b.IsDetached));
        Assert.Equal("line one", show.Slides[0].TextBoxes[0].Content.ToPlainText());
        Assert.Equal("", show.Slides[0].TextBoxes[1].Content.ToPlainText());
        Assert.Equal("", show.Slides[1].TextBoxes[0].Content.ToPlainText());
        Assert.Equal(2, show.Slides.Select(s => s.Id).Distinct().Count());
    }

    [Fact]
    public void IMP_003_lines_become_paragraphs_as_plain_paste_does()
    {
        var show = Make("one\ntwo {{date}}\nthree");

        var content = show.Slides[0].TextBoxes[0].Content;
        var pasted = RichTextEdit.FromPlainText("one\ntwo {{date}}\nthree");
        Assert.Equal(pasted.ToPlainText(), content.ToPlainText());
        Assert.Equal(3, content.Paragraphs.Length);
        Assert.Contains(content.Paragraphs[1].Inlines, i => i is TokenRun);
    }

    [Theory]
    [InlineData(ShowKind.Song, CopyrightPlacement.FirstSlide)]
    [InlineData(ShowKind.Presentation, CopyrightPlacement.None)]
    public void IMP_003_SHOW_004_a_song_gets_the_first_slide_copyright_placement(ShowKind kind, CopyrightPlacement expected)
    {
        var show = Make("words", kind);

        Assert.Equal(expected, show.CopyrightPlacement);
        Assert.Equal(kind, show.Kind);
        Assert.Equal("Song", show.Title);
        Assert.Equal(I<Category>(1), show.CategoryId);
    }

    [Fact]
    public void IMP_003_metadata_is_set_from_the_footer()
    {
        var show = Make("Verse\nwords\n\nCCLI Song # 123\nA | B\n© 2020 Pub");

        Assert.Equal(new SongMetadata { Authors = "A, B", Copyright = "2020 Pub", CcliSongNumber = "123" }, show.Metadata);
        Assert.Null(Make("no footer").Metadata);
    }

    [Fact]
    public void IMP_003_a_template_with_no_content_box_keeps_titles_and_no_text()
    {
        var copyrightOnly = Tpl(1) with { Boxes = [.. Tpl(1).Boxes.Where(b => b.IsCopyrightBox)] };

        var show = Make("[Verse]\nwords", templates: Set([copyrightOnly], libraryDefault: I<Template>(1)));

        var slide = Assert.Single(show.Slides);
        Assert.Equal("Verse", slide.Label);
        Assert.Empty(slide.TextBoxes);
    }

    [Fact]
    public void IMP_003_no_slides_is_refused()
    {
        Assert.Throws<ArgumentException>(() => Make("  \n"));
    }

    // ---- FreeShow import (C10.8a) -----------------------------------------------------------

    private static readonly RichText Bold = new()
    {
        Paragraphs = [new Paragraph { Inlines = [new TextRun { Text = "loud", Format = new RunFormat { Bold = true } }] }, new Paragraph()],
    };

    private static FreeShowShow Imported(string? category = "EasyWorship", SongMetadata? metadata = null) => new(
        "Imported",
        category,
        [new ImportedSlide("Verse 1", "green", false, Bold), new ImportedSlide("Chorus", null, true, RichText.Empty)],
        metadata);

    private static Show FromImport(FreeShowShow source, IEnumerable<string>? tags = null, ShowKind kind = ShowKind.Song) =>
        ShowFactory.FromImport(source, kind, I<Category>(1), Templates, tags ?? []);

    [Fact]
    public void IMP_001_TPL_026_imported_slides_keep_titles_colors_skips_and_text_in_the_first_content_box()
    {
        var show = FromImport(Imported(metadata: new SongMetadata { IsPublicDomain = true }));

        Assert.Equal("Imported", show.Title);
        Assert.Equal(["Verse 1", "Chorus"], show.Slides.Select(s => s.Label));
        Assert.Equal(["green", null], show.Slides.Select(s => s.LabelColor));
        Assert.Equal([false, true], show.Slides.Select(s => s.SkippedByDefault));
        Assert.All(show.Slides, s => Assert.Equal(["lyrics", "body"], s.TextBoxes.Select(b => b.TemplateBoxName)));
        Assert.Equal(Bold, show.Slides[0].TextBoxes[0].Content);
        Assert.Equal(RichText.Empty, show.Slides[1].TextBoxes[0].Content);
        Assert.True(show.Metadata!.IsPublicDomain);
        Assert.Equal(CopyrightPlacement.FirstSlide, show.CopyrightPlacement);
    }

    [Fact]
    public void IMP_001_CAT_008_the_category_name_is_the_only_tag()
    {
        Assert.Equal(["EasyWorship"], FromImport(Imported()).Tags.AsEnumerable());
        Assert.Empty(FromImport(Imported(category: null)).Tags);
    }

    [Fact]
    public void IMP_001_CAT_008_a_tag_in_use_keeps_its_spelling()
    {
        Assert.Equal(["Easyworship"], FromImport(Imported(), tags: ["Hymn", "Easyworship"]).Tags.AsEnumerable());
    }

    [Fact]
    public void IMP_001_an_import_with_no_slides_is_refused()
    {
        Assert.Throws<ArgumentException>(() => FromImport(Imported() with { Slides = ImmutableArray<ImportedSlide>.Empty }));
    }
}
