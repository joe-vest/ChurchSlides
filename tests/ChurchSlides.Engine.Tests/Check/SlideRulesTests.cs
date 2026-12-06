using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Check;
using static ChurchSlides.Engine.Tests.Check.CheckFixture;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests.Check;

public class SlideRulesTests
{
    private static Show SongWith(int id, params (int Slide, string Text)[] slides) =>
        Song(id) with { Slides = [.. slides.Select(s => Slide(s.Slide, s.Text))] };

    [Fact]
    public void CHK_001_VAR_005_one_warning_per_empty_Variable_however_many_slides_use_it()
    {
        var song = SongWith(10, (1, "{{host}}"), (2, "Hello {{HOST}}"), (3, "{{host}} and {{host}}"));
        var service = Service(1, Day, Ref(100, 10)) with { Variables = [new Variable { Name = "host", Value = "" }] };

        var w = Assert.Single(Run(Input(service, song), CheckRules.Variable));

        Assert.Equal("host", w.Target);
        Assert.Equal("Variable host is empty (used on 3 slides, first 1. Show 10, slide 1 (S1)).", w.Message);
        Assert.Equal((I<ServiceItem>(100), I<Slide>(1)), (w.ItemId!.Value, w.SlideId!.Value));
    }

    [Fact]
    public void CHK_001_VAR_005_an_undefined_Variable_is_reported_once()
    {
        var song = SongWith(10, (1, "x"), (2, "{{Reader}}"));

        var w = Assert.Single(Run(Input(Service(1, Day, Ref(100, 10)), song), CheckRules.Variable));

        Assert.Equal("reader", w.Target);
        Assert.Equal("Variable Reader isn't defined in this Service (used on 1. Show 10, slide 2 (S2)).", w.Message);
    }

    [Fact]
    public void SLD_028_overflow_from_the_measurer_names_slide_and_box()
    {
        var input = Input(Service(1, Day, Ref(100, 10)), Song(10, 1, 2)) with
        {
            Overflowing = model => model.TextBoxes.Where(b => b.SourceId == I<SlideTextBox>(2) || b.IsCopyright).Select(b => b.SourceId),
        };

        var warnings = Run(input, CheckRules.Overflow);

        // Slide 1 carries the copyright notice (FirstSlide), so it overflows there; slide 2's text overflows.
        Assert.Equal(2, warnings.Count);
        Assert.Equal($"{I<ServiceItem>(100)}/{I<Slide>(1)}/copyright", warnings[0].Target);
        Assert.Equal("1. Show 10, slide 1 (S1): the copyright notice doesn't fit its box.", warnings[0].Message);
        Assert.Equal($"{I<ServiceItem>(100)}/{I<Slide>(2)}/{I<SlideTextBox>(2)}", warnings[1].Target);
        Assert.Equal("1. Show 10, slide 2 (S2): text doesn't fit its box.", warnings[1].Message);
        Assert.Equal(I<Slide>(2), warnings[1].SlideId);
    }

    [Fact]
    public void TPL_027_a_box_mismatch_is_reported()
    {
        var song = Song(10, 1);
        song = song with { Slides = [song.Slides[0] with { TextBoxes = [song.Slides[0].TextBoxes[0] with { TemplateBoxName = "Verse" }] }] };

        var w = Assert.Single(Run(Input(Service(1, Day, Ref(100, 10)), song), CheckRules.Template));

        Assert.Equal("1. Show 10, slide 1 (S1): the Template has no box named Verse, so its text is in the first box.", w.Message);
        Assert.Equal(I<Slide>(1), w.SlideId);
    }

    [Fact]
    public void TPL_014_a_missing_Template_is_reported_once()
    {
        var song = Song(10, 1, 2) with { DefaultTemplateId = I<Template>(77) };

        var w = Assert.Single(Run(Input(Service(1, Day, Ref(100, 10)), song), CheckRules.Template));

        Assert.Equal(I<Template>(77).ToString(), w.Target);
        Assert.Equal("1. Show 10, slide 1 (S1): a Template it uses no longer exists.", w.Message);
    }

    [Fact]
    public void TMR_009_a_Timer_token_not_alone_and_an_undefined_Timer_are_reported()
    {
        var settings = Settings() with
        {
            Timers = [new CountdownTimer { Name = "Start", Type = TimerType.CountdownDuration, Duration = TimeSpan.FromMinutes(5) }],
        };
        var song = SongWith(10, (1, "Starts in {{timer:Start}}"), (2, "{{timer:Missing}}"));

        var warnings = Run(Input(Service(1, Day, Ref(100, 10)), settings, song), CheckRules.TimerToken);

        Assert.Equal(
            ["1. Show 10, slide 1 (S1): Timer Start must be alone in its Text Box.", "1. Show 10, slide 2 (S2): Timer Missing isn't defined."],
            warnings.Select(w => w.Message));
        Assert.Equal("missing", warnings[1].Target);
    }

    [Fact]
    public void LIB_011_SLD_031_missing_background_Picture_Box_logo_and_audio_are_reported()
    {
        var present = LibraryRelativePath.Create("media/images/ok.jpg");
        var song = Song(10, 1) with
        {
            Audio = new AudioTrack { MediaPath = LibraryRelativePath.Create("media/audio/song.mp3"), Cues = [] },
        };
        song = song with
        {
            Slides =
            [
                song.Slides[0] with
                {
                    BackgroundOverride = new Background { Kind = MediaKind.Image, MediaPath = LibraryRelativePath.Create("media/images/Back.jpg") },
                    PictureBoxes =
                    [
                        new SlidePictureBox { Geometry = new RectRelative(0, 0, 0.2, 0.2), MediaPath = LibraryRelativePath.Create("media/images/pic.png") },
                        new SlidePictureBox { Geometry = new RectRelative(0, 0, 0.2, 0.2), MediaPath = present },
                    ],
                },
            ],
        };
        var settings = Settings() with { LogoPath = LibraryRelativePath.Create("media/images/logo.png") };
        var input = Input(Service(1, Day, Ref(100, 10)), settings, song) with { MediaExists = path => path == present };

        var warnings = Run(input, CheckRules.MissingMedia);

        Assert.Equal(
        [
            "The logo media/images/logo.png is missing.",
            "1. Show 10: the audio file media/audio/song.mp3 is missing.",
            "1. Show 10, slide 1 (S1): the image media/images/Back.jpg is missing.",
            "1. Show 10, slide 1 (S1): the image media/images/pic.png is missing.",
        ], warnings.Select(w => w.Message));
        Assert.Equal("media/images/back.jpg", warnings[2].Target);
    }

    [Fact]
    public void LIB_011_a_missing_image_used_on_many_slides_is_one_warning()
    {
        var song = Song(10, 1, 2, 3);
        var background = new Background { Kind = MediaKind.Image, MediaPath = LibraryRelativePath.Create("media/images/gone.jpg") };
        song = song with { Slides = [.. song.Slides.Select(s => s with { BackgroundOverride = background })] };
        var input = Input(Service(1, Day, Ref(100, 10)), song) with { MediaExists = _ => false };

        var w = Assert.Single(Run(input, CheckRules.MissingMedia));

        Assert.Equal(I<Slide>(1), w.SlideId);
    }

    [Fact]
    public void CHK_001_skipped_slides_are_not_checked()
    {
        var song = SongWith(10, (1, "ok"), (2, "{{nobody}} {{timer:Nope}}"));
        var input = Input(Service(1, Day, Ref(100, 10, skipped: 2)), song) with
        {
            Overflowing = model => model.TextBoxes.Where(b => b.SourceId == I<SlideTextBox>(2)).Select(b => b.SourceId),
        };

        Assert.Empty(Run(input));
    }
}
