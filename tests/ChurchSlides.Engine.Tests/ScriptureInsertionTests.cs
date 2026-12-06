using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Scripture.Index;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Insert Scripture in a Show (C7.3 decisions 1 to 3, 8; SCR-022).</summary>
public sealed class ScriptureInsertionTests : IDisposable
{
    /// <summary>"abcdefgh." repeated: nine characters a verse, ten with the space between verses.</summary>
    private const string Nine = "abcdefgh.";

    private readonly ScriptureTestBible bible = new([.. Enumerable.Range(1, 4).Select(v => (1, v, Nine))]);

    public ScriptureInsertionTests() => bible.Capacity = 19; // two verses to a slide in the Scripture Template

    public void Dispose() => bible.Dispose();

    private static Id<Template> HostTemplateId => I<Template>(40);

    /// <summary>The host Show's Template: a short "Main" box, never measured as overflowing by the fake.</summary>
    private static Template HostTemplate => new()
    {
        Id = HostTemplateId,
        Name = "Outline",
        Boxes = [new TemplateBox { Name = "Main", Geometry = new RectRelative(0.1, 0.1, 0.8, 0.2) }],
    };

    private static Show Host => new() { Id = I<Show>(1), Title = "Sermon outline", DefaultTemplateId = HostTemplateId };

    private ScriptureSources Sources(Id<Template>? scriptureDefault = null, bool withScriptureTemplate = true, bool withReferenceBox = true) => new(
        id => id == bible.Bible.Id.ToString() ? bible.Bible : null,
        _ => new BibleCacheResult(bible.Cache, null),
        new SlideFit(
            new TemplateSet(
                withScriptureTemplate ? [ScriptureTestBible.ScriptureTemplate(withReferenceBox), HostTemplate] : [HostTemplate],
                [BuiltInCategories.Scripture with { DefaultTemplateId = scriptureDefault }],
                null),
            new LibrarySettings(),
            bible.Overflowing));

    private ScriptureSources WithDefault(bool withReferenceBox = true) => Sources(ScriptureTestBible.ScriptureTemplateId, withReferenceBox: withReferenceBox);

    private ScriptureSpec Spec(string reference, bool numbers = false, bool referenceLine = true) => new()
    {
        BibleId = bible.Bible.Id.ToString(),
        Reference = reference,
        ShowVerseNumbers = numbers,
        ShowReferenceLine = referenceLine,
    };

    private static string Text(Slide slide, string box) => slide.TextBoxes.Single(b => b.TemplateBoxName == box).Content.ToPlainText();

    [Fact]
    public void SCR_022_inserted_slides_carry_the_Scripture_Category_default_as_override()
    {
        var made = ScriptureInsertion.Make(Host, Spec("Testbook 1:1-4"), WithDefault());

        Assert.Null(made.Error);
        Assert.Equal(2, made.Slides.Length);
        Assert.All(made.Slides, s => Assert.Equal(ScriptureTestBible.ScriptureTemplateId, s.TemplateOverrideId));
        Assert.All(made.Slides, s => Assert.Equal(["Body", "Reference"], s.TextBoxes.Select(b => b.TemplateBoxName)));
    }

    [Fact]
    public void SCR_022_fit_is_measured_against_the_override_not_the_host_Template()
    {
        // The host's short box would take all four verses on one slide; the Scripture Template's holds two.
        var made = ScriptureInsertion.Make(Host, Spec("Testbook 1:1-4"), WithDefault());

        Assert.Equal([$"{Nine} {Nine}", $"{Nine} {Nine}"], made.Slides.Select(s => Text(s, "Body")));
    }

    [Fact]
    public void SCR_022_no_override_when_the_Category_has_no_default_and_fit_uses_the_host_Template()
    {
        var made = ScriptureInsertion.Make(Host, Spec("Testbook 1:1-4"), Sources(scriptureDefault: null));

        var slide = Assert.Single(made.Slides);
        Assert.Null(slide.TemplateOverrideId);
        Assert.Equal(string.Join(" ", Enumerable.Repeat(Nine, 4)), Text(slide, "Main"));
        Assert.True(made.NoReferenceBox);
        Assert.Equal(HostTemplateId, ScriptureInsertion.TemplateFor(Host, Sources().Fit.Templates).Id);
    }

    [Fact]
    public void SCR_022_a_deleted_Category_default_is_treated_as_none()
    {
        var sources = Sources(ScriptureTestBible.ScriptureTemplateId, withScriptureTemplate: false);

        var made = ScriptureInsertion.Make(Host, Spec("Testbook 1:1-4"), sources);

        Assert.Null(ScriptureInsertion.Override(sources.Fit.Templates));
        Assert.All(made.Slides, s => Assert.Null(s.TemplateOverrideId));
        Assert.Single(made.Slides);
    }

    [Fact]
    public void SCR_022_slides_are_labelled_with_their_own_reference()
    {
        var made = ScriptureInsertion.Make(Host, Spec("Testbook 1:1-4"), WithDefault());

        Assert.Equal(["Testbook 1:1–2", "Testbook 1:3–4"], made.Slides.Select(s => s.Label));
        Assert.Equal(2, made.Slides.Select(s => s.Id).Distinct().Count());
    }

    [Fact]
    public void SCR_020_each_segment_starts_a_slide_when_inserted()
    {
        var made = ScriptureInsertion.Make(Host, Spec("Testbook 1:1; 1:2-3"), WithDefault());

        Assert.Equal(["Testbook 1:1", "Testbook 1:2–3"], made.Slides.Select(s => s.Label));
    }

    [Fact]
    public void SCR_009_verse_numbers_off_when_asked()
    {
        var on = ScriptureInsertion.Make(Host, Spec("Testbook 1:1", numbers: true), WithDefault());
        var off = ScriptureInsertion.Make(Host, Spec("Testbook 1:1", numbers: false), WithDefault());

        Assert.Equal($"1 {Nine}", Text(on.Slides[0], "Body"));
        Assert.Equal(Nine, Text(off.Slides[0], "Body"));
    }

    [Fact]
    public void SCR_010_reference_line_with_abbreviation()
    {
        var on = ScriptureInsertion.Make(Host, Spec("Testbook 1:1-2"), WithDefault());
        var off = ScriptureInsertion.Make(Host, Spec("Testbook 1:1-2", referenceLine: false), WithDefault());

        Assert.Equal("Testbook 1:1–2 (TST)", Text(on.Slides[0], "Reference"));
        Assert.Equal("", Text(off.Slides[0], "Reference"));
        Assert.False(on.NoReferenceBox);
    }

    [Fact]
    public void SCR_010_no_reference_box_is_flagged()
    {
        var sources = WithDefault(withReferenceBox: false);

        var made = ScriptureInsertion.Make(Host, Spec("Testbook 1:1"), sources);

        Assert.True(made.NoReferenceBox);
        Assert.NotEmpty(made.Slides);
        Assert.False(ScriptureGenerator.HasReferenceBox(ScriptureInsertion.TemplateFor(Host, sources.Fit.Templates)));
        Assert.True(ScriptureGenerator.HasReferenceBox(ScriptureInsertion.TemplateFor(Host, WithDefault().Fit.Templates)));
    }

    [Fact]
    public void SCR_006_bad_reference_gives_the_parser_error_and_no_slides()
    {
        var made = ScriptureInsertion.Make(Host, Spec("Jhon 3:16"), WithDefault());

        Assert.Equal("No book called 'Jhon'.", made.Error);
        Assert.Empty(made.Slides);
    }

    [Fact]
    public void SCR_022_missing_Bible_and_missing_cache_give_the_Scripture_Item_errors()
    {
        var gone = ScriptureInsertion.Make(Host, Spec("Testbook 1:1") with { BibleId = I<Bible>(99).ToString() }, WithDefault());
        var none = ScriptureInsertion.Make(Host, Spec("Testbook 1:1") with { BibleId = "" }, WithDefault());
        var notArrived = ScriptureInsertion.Make(Host, Spec("Testbook 1:1"),
            WithDefault() with { OpenBible = _ => new BibleCacheResult(null, BibleCache.NotArrived) });

        Assert.Equal(ScriptureItems.BibleMissing, gone.Error);
        Assert.Equal(ScriptureItems.NoBible, none.Error);
        Assert.Equal(BibleCache.NotArrived, notArrived.Error);
        Assert.All([gone, none, notArrived], m => Assert.Empty(m.Slides));
    }

    [Fact]
    public void SCR_022_DefaultBible_last_chosen_else_first_by_name_passing_over_a_removed_one()
    {
        var esv = new Bible { Id = I<Bible>(1), Name = "ESV", Abbreviation = "ESV" };
        var amp = new Bible { Id = I<Bible>(3), Name = "Amplified", Abbreviation = "AMP" };

        Assert.Equal(esv.Id.ToString(), ScriptureItems.DefaultBible(esv.Id.ToString(), [amp, esv]));
        Assert.Equal(amp.Id.ToString(), ScriptureItems.DefaultBible(I<Bible>(99).ToString(), [esv, amp]));
        Assert.Equal(amp.Id.ToString(), ScriptureItems.DefaultBible(null, [esv, amp]));
        Assert.Null(ScriptureItems.DefaultBible(esv.Id.ToString(), []));
    }
}
