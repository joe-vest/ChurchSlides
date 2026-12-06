using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Text;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Scripture.References;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Split-to-fit Scripture slides against a fake measure (C7.2 decisions 3 to 8).</summary>
public sealed class ScriptureGeneratorTests
{
    /// <summary>"abcdefgh." repeated: nine characters a verse, ten with the space between verses.</summary>
    private const string Nine = "abcdefgh.";

    private static ScriptureSpec Spec(bool numbers = false, bool referenceLine = true) => new()
    {
        BibleId = "x",
        Reference = "",
        ShowVerseNumbers = numbers,
        ShowReferenceLine = referenceLine,
        TemplateId = ScriptureTestBible.ScriptureTemplateId,
    };

    private static GeneratedSlides Generate(ScriptureTestBible bible, string reference, ScriptureSpec? spec = null, bool withReferenceBox = true)
    {
        var passage = ReferenceParser.Parse(reference, bible.Cache.Index).Passage!;
        return ScriptureGenerator.Generate(spec ?? Spec(), bible.Bible, bible.Cache, passage, bible.Fit(withReferenceBox));
    }

    private static SlideTextBox VerseBox(Slide slide) => slide.TextBoxes.Single(b => b.TemplateBoxName == "Body");

    private static string VerseText(Slide slide) => VerseBox(slide).Content.ToPlainText();

    private static string ReferenceLine(Slide slide) => slide.TextBoxes.Single(b => b.TemplateBoxName == "Reference").Content.ToPlainText();

    private static ScriptureTestBible Equal(int count) => new([.. Enumerable.Range(1, count).Select(v => (1, v, Nine))]);

    [Fact]
    public void SCR_017_verses_fill_a_slide_and_the_next_verse_starts_a_new_one_never_cut()
    {
        using var bible = Equal(3);
        bible.Capacity = 25; // two verses (19 characters) fit, three (29) don't

        var slides = Generate(bible, "Testbook 1:1-3").Show.Slides;

        Assert.Equal([$"{Nine} {Nine}", Nine], slides.Select(VerseText));
        Assert.Equal(["Testbook 1:1–2", "Testbook 1:3"], slides.Select(s => s.Label));
    }

    [Fact]
    public void SCR_019_five_equal_verses_where_four_fit_give_three_and_two()
    {
        using var bible = Equal(5);
        bible.Capacity = 39; // four verses are exactly 39

        var slides = Generate(bible, "Testbook 1:1-5").Show.Slides;

        Assert.Equal(["Testbook 1:1–3", "Testbook 1:4–5"], slides.Select(s => s.Label));
    }

    [Fact]
    public void SCR_019_balancing_never_makes_more_slides_than_greedy_packing()
    {
        using var bible = new ScriptureTestBible((1, 1, "Short one."), (1, 2, new string('x', 30) + "."), (1, 3, "Tiny."), (1, 4, "Also short."));
        bible.Capacity = 45;

        var slides = Generate(bible, "Testbook 1:1-4").Show.Slides;

        // Greedy: 1+2 (42) | 3+4 (17): two slides; balanced keeps two, and every verse stays whole.
        Assert.Equal(2, slides.Length);
        Assert.All(slides, s => Assert.True(VerseText(s).Length <= 45));
    }

    [Fact]
    public void SCR_018_a_long_verse_breaks_at_a_sentence_end_else_a_clause_else_a_word_and_repeats_its_number()
    {
        using var bible = new ScriptureTestBible((1, 5, "First sentence here. Second part; third bit, and more words go on."));
        bible.Capacity = 30;

        var slides = Generate(bible, "Testbook 1:5", Spec(numbers: true)).Show.Slides;

        Assert.Equal(["5 First sentence here.", "5 Second part; third bit,", "5 and more words go on."], slides.Select(VerseText));
        Assert.All(slides, s => Assert.Equal("Testbook 1:5", s.Label));
        Assert.All(slides, s => Assert.Equal("Testbook 1:5 (TST)", ReferenceLine(s)));
    }

    [Fact]
    public void SCR_018_a_verse_without_punctuation_breaks_at_words()
    {
        using var bible = new ScriptureTestBible((1, 1, "aaa bbb ccc ddd eee fff"));
        bible.Capacity = 10;

        Assert.Equal(["aaa bbb", "ccc ddd", "eee fff"], Generate(bible, "Testbook 1:1").Show.Slides.Select(VerseText));
    }

    [Fact]
    public void SCR_018_a_word_too_long_for_a_slide_stays_alone_on_its_slide()
    {
        using var bible = new ScriptureTestBible((1, 1, "Supercalifragilistic is long"));
        bible.Capacity = 10;

        Assert.Equal(["Supercalifragilistic", "is long"], Generate(bible, "Testbook 1:1").Show.Slides.Select(VerseText));
    }

    [Fact]
    public void SCR_018_the_piece_after_a_split_verse_shares_a_slide_with_the_next_verse_and_both_are_named()
    {
        using var bible = new ScriptureTestBible((1, 1, "One two three. Four."), (1, 2, "Five."));
        bible.Capacity = 16;

        var slides = Generate(bible, "Testbook 1:1-2").Show.Slides;

        Assert.Equal(["One two three.", "Four. Five."], slides.Select(VerseText));
        Assert.Equal(["Testbook 1:1", "Testbook 1:1–2"], slides.Select(s => s.Label));
    }

    [Fact]
    public void SCR_020_each_semicolon_segment_starts_a_slide()
    {
        using var bible = Equal(3);

        var slides = Generate(bible, "Testbook 1:1; 1:2-3").Show.Slides;

        Assert.Equal(["Testbook 1:1", "Testbook 1:2–3"], slides.Select(s => s.Label));
    }

    [Fact]
    public void SCR_009_verse_numbers_are_smaller_runs_before_each_verse_and_off_when_turned_off()
    {
        using var bible = Equal(2);

        var on = VerseBox(Generate(bible, "Testbook 1:1-2", Spec(numbers: true)).Show.Slides[0]);
        var off = VerseBox(Generate(bible, "Testbook 1:1-2", Spec(numbers: false)).Show.Slides[0]);

        var runs = Assert.Single(on.Content.Paragraphs).Inlines.Cast<TextRun>().ToList();
        Assert.Equal(["1", $" {Nine} ", "2", $" {Nine}"], runs.Select(r => r.Text));
        Assert.Equal(0.03, runs[0].Format!.FontSize!.Value, 6);
        Assert.Null(runs[1].Format);
        Assert.Equal($"{Nine} {Nine}", off.Content.ToPlainText());
    }

    [Fact]
    public void SCR_010_each_slide_has_its_own_reference_line_with_the_abbreviation()
    {
        using var bible = Equal(4);
        bible.Capacity = 19;

        var slides = Generate(bible, "Testbook 1:1-4").Show.Slides;

        Assert.Equal(["Testbook 1:1–2 (TST)", "Testbook 1:3–4 (TST)"], slides.Select(ReferenceLine));
    }

    [Fact]
    public void SCR_010_with_the_reference_line_off_the_reference_box_stays_empty()
    {
        using var bible = Equal(1);

        var made = Generate(bible, "Testbook 1:1", Spec(referenceLine: false));

        Assert.Equal("", ReferenceLine(made.Show.Slides[0]));
        Assert.False(made.NoReferenceBox);
    }

    [Fact]
    public void SCR_010_a_Template_without_a_reference_box_makes_the_slides_without_the_line_and_says_so()
    {
        using var bible = Equal(1);

        var made = Generate(bible, "Testbook 1:1", withReferenceBox: false);

        Assert.True(made.NoReferenceBox);
        Assert.Equal(Nine, VerseText(Assert.Single(made.Show.Slides)));
    }

    [Fact]
    public void SCR_008_SCR_013_SCR_016_the_Show_is_a_Presentation_in_the_Scripture_Category_with_the_items_Template_and_no_copyright()
    {
        using var bible = Equal(2);

        var show = Generate(bible, "Testbook 1:1-2").Show;

        Assert.Equal(ShowKind.Presentation, show.Kind);
        Assert.Equal(BuiltInCategories.ScriptureId, show.CategoryId);
        Assert.Equal(ScriptureTestBible.ScriptureTemplateId, show.DefaultTemplateId);
        Assert.Equal(CopyrightPlacement.None, show.CopyrightPlacement);
        Assert.Equal("Testbook 1:1–2", show.Title);
    }

    [Fact]
    public void SCR_002_slides_get_the_cleaned_up_text()
    {
        using var bible = new ScriptureTestBible((1, 1, "A PSALM.The Word [was] there."));

        Assert.Equal("A PSALM. The Word was there.", VerseText(Generate(bible, "Testbook 1:1").Show.Slides[0]));
    }

    [Fact]
    public void SCR_008_slide_Ids_are_new_on_each_generation()
    {
        using var bible = Equal(1);

        Assert.NotEqual(Generate(bible, "Testbook 1:1").Show.Slides[0].Id, Generate(bible, "Testbook 1:1").Show.Slides[0].Id);
    }
}
