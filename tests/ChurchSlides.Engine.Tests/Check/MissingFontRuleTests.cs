using System.Collections.Immutable;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using ChurchSlides.Engine.Check;
using static ChurchSlides.Engine.Tests.Check.CheckFixture;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests.Check;

/// <summary>A font drawn on the Service's slides that isn't installed on this computer (CHK-001, SLD-021d, C10.9 decision 8).</summary>
public class MissingFontRuleTests
{
    private const string Installed = "Segoe UI";

    /// <summary>The fixture's Template with the given fonts on its Body and Copyright boxes.</summary>
    private static TemplateSet Templates(string body = Installed, string copyright = Installed)
    {
        var template = Template();
        template = template with
        {
            Boxes =
            [
                template.Boxes[0] with { Defaults = new TextDefaults { FontFamily = body } },
                template.Boxes[1] with { Defaults = new TextDefaults { FontFamily = copyright } },
            ],
        };
        return new TemplateSet([template], [new Category { Id = CategoryId, Name = "Songs" }], TemplateId);
    }

    /// <summary>Only Segoe UI is installed, matched ignoring case as WPF does.</summary>
    private static CheckInput With(CheckInput input, TemplateSet? templates = null) => input with
    {
        Templates = templates ?? Templates(),
        FontInstalled = name => string.Equals(name, Installed, StringComparison.OrdinalIgnoreCase),
    };

    private static Slide SlideOf(int n, params Paragraph[] paragraphs) => Slide(n, "") with
    {
        TextBoxes = [Slide(n, "").TextBoxes[0] with { Content = new RichText { Paragraphs = [.. paragraphs] } }],
    };

    private static Paragraph Para(params Inline[] inlines) => new() { Inlines = [.. inlines] };

    private static TextRun Text(string text, string? font = null) =>
        new() { Text = text, Format = font is null ? null : new RunFormat { FontFamily = font } };

    private static Show SongOf(params Slide[] slides) => Song(10) with { Slides = [.. slides] };

    private static IReadOnlyList<CheckWarning> Fonts(CheckInput input) => Run(input, CheckRules.MissingFont);

    [Fact]
    public void CHK_001_SLD_021d_a_missing_template_font_is_reported()
    {
        var input = With(Input(Service(1, Day, Ref(100, 10)), Song(10, 1)), Templates(body: "Gill Sans"));

        var w = Assert.Single(Fonts(input));

        Assert.Equal("gill sans", w.Target);
        Assert.Equal(
            "Font Gill Sans isn't installed on this computer, so its text will look different here and may not fit (used on 1. Show 10, slide 1 (S1)).",
            w.Message);
        Assert.Equal((I<ServiceItem>(100), I<Slide>(1)), (w.ItemId!.Value, w.SlideId!.Value));
    }

    [Fact]
    public void CHK_001_a_missing_inline_font_is_reported()
    {
        var song = SongOf(SlideOf(1, Para(Text("Amazing "), Text("grace", "Comic Neue"))));

        var w = Assert.Single(Fonts(With(Input(Service(1, Day, Ref(100, 10)), song))));

        Assert.Equal("comic neue", w.Target);
    }

    [Fact]
    public void CHK_001_a_missing_font_is_reported_once_naming_the_first_slide_and_the_count()
    {
        var input = With(Input(Service(1, Day, Ref(100, 10), Ref(101, 11)), Song(10, 1, 2), Song(11, 3)), Templates(body: "Gill Sans"));

        var w = Assert.Single(Fonts(input));

        Assert.Equal(
            "Font Gill Sans isn't installed on this computer, so its text will look different here and may not fit (used on 3 slides, first 1. Show 10, slide 1 (S1)).",
            w.Message);
        Assert.Equal(I<Slide>(1), w.SlideId);
    }

    [Fact]
    public void CHK_001_fonts_in_timer_runs_and_the_copyright_box_are_checked()
    {
        var settings = Settings() with
        {
            Timers = [new CountdownTimer { Name = "Start", Type = TimerType.CountdownDuration, Duration = TimeSpan.FromMinutes(5) }],
        };
        var timer = new TokenRun { Token = new TimerToken { Name = "Start" }, Format = new RunFormat { FontFamily = "Digital" } };
        var song = SongOf(SlideOf(1, Para(timer)));
        var input = With(Input(Service(1, Day, Ref(100, 10)), settings, song), Templates(copyright: "Copperplate"));

        var warnings = Fonts(input);

        Assert.Equal(["digital", "copperplate"], warnings.Select(w => w.Target));
    }

    [Fact]
    public void CHK_001_a_list_marker_font_is_checked()
    {
        // The words are in an installed font; the bullet is drawn in the box's (missing) font.
        var song = SongOf(SlideOf(1, Para(Text("One", Installed)) with { List = ListKind.Bullet, Indent = 1 }));

        var w = Assert.Single(Fonts(With(Input(Service(1, Day, Ref(100, 10)), song), Templates(body: "Gill Sans"))));

        Assert.Equal("gill sans", w.Target);
    }

    [Fact]
    public void CHK_001_skipped_slides_are_not_checked_for_fonts()
    {
        var song = SongOf(SlideOf(1, Para(Text("x", "Comic Neue"))), Slide(2, "Plain"));

        Assert.Empty(Fonts(With(Input(Service(1, Day, Ref(100, 10, skipped: 1)), song))));
    }

    [Fact]
    public void CHK_001_nothing_when_every_font_is_installed()
    {
        var song = SongOf(SlideOf(1, Para(Text("x", "Comic Neue"))));

        // The default FontInstalled says yes to every font.
        Assert.Empty(Fonts(Input(Service(1, Day, Ref(100, 10)), song) with { Templates = Templates(body: "Gill Sans") }));
        Assert.Empty(Fonts(With(Input(Service(1, Day, Ref(100, 10)), Song(10, 1)))));
    }

    [Fact]
    public void CHK_001_font_names_match_ignoring_case()
    {
        // "segoe ui" is installed as "Segoe UI"; two spellings of Gill Sans are one font.
        var song = SongOf(SlideOf(1, Para(Text("a", "segoe ui"), Text("b", "GILL SANS"))), Slide(2, "Plain"));

        var w = Assert.Single(Fonts(With(Input(Service(1, Day, Ref(100, 10)), song), Templates(body: "Gill Sans"))));

        Assert.Equal("gill sans", w.Target);
        Assert.Contains("used on 2 slides, first 1. Show 10, slide 1 (S1)", w.Message);
    }

    [Fact]
    public void CHK_001_an_empty_box_font_is_not_reported()
    {
        var song = SongOf(Slide(1, ""), SlideOf(2, Para()));

        Assert.Empty(Fonts(With(Input(Service(1, Day, Ref(100, 10)), song), Templates(body: "Gill Sans"))));
    }

    [Fact]
    public void CHK_001_the_font_warning_comes_just_before_the_overflow_it_causes()
    {
        var input = With(Input(Service(1, Day, Ref(100, 10)), Presentation(10, 1)), Templates(body: "Gill Sans")) with
        {
            Overflowing = model => [model.TextBoxes[0].SourceId],
        };

        var rules = ServiceCheck.Run(input).Select(w => w.Rule).ToImmutableArray();

        Assert.Equal(rules.IndexOf(CheckRules.Overflow) - 1, rules.IndexOf(CheckRules.MissingFont));
    }
}
