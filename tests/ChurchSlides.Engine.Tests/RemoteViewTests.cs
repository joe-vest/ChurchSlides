using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine.Remote;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>What the phone remote shows (C8.1 decisions 2, 3 and 6; REM-006, Q-011).</summary>
public class RemoteViewTests
{
    private static readonly DateOnly Day = new(2026, 12, 6);

    private static (SlideModels Models, PresentationSession Session) Rig(TestLibrary lib)
    {
        var loaded = LoadedLibrary.Load(lib.Library);
        var service = loaded.FindService(I<Service>(1))!;
        return (new SlideModels(loaded), new PresentationSession(service, loaded.FindShow, () => [], e => throw e, new SystemClock()));
    }

    private static RemoteState View(SlideModels models, PresentationSession session) =>
        RemoteView.State(session.State, slide => models.For(session.State, slide));

    private static RemoteAppState AppView(SlideModels models, PresentationSession session) =>
        RemoteView.AppState(session.State, "r1", slide => models.For(session.State, slide));

    private static RunStyle Style => new() { FontFamily = "Georgia", FontSize = 0.05, ColorHex = "#000000", Bold = false, Italic = false };

    private static RenderTextBox Box(bool copyright, params RenderParagraph[] paragraphs) => new()
    {
        IsCopyright = copyright,
        Geometry = new RectRelative(0, 0, 1, 1),
        HAlign = HorizontalAlign.Center,
        VAlign = VerticalAlign.Middle,
        LineSpacing = 1,
        Paragraphs = [.. paragraphs],
    };

    private static RenderParagraph P(params RenderRun[] runs) => new() { Runs = [.. runs] };

    private static RenderTextRun T(string text) => new() { Style = Style, Text = text };

    private static RenderModel Model(params RenderTextBox[] boxes) => new()
    {
        TemplateId = TemplateId,
        Background = new Background { Kind = MediaKind.SolidColor, ColorHex = "#000000" },
        TextBoxes = [.. boxes],
    };

    [Fact]
    public void Q_011_text_resolves_Variables_and_metadata_and_shows_Timers_by_name()
    {
        using var lib = new TestLibrary().With(
            Template(),
            Show(10, 1) with { Slides = [Slide(1, "Today: {{preacher}}")] },
            Service(1, Day, Ref(100, 10)));
        var (models, session) = Rig(lib);

        Assert.Equal("Today: Pastor Ana", RemoteView.TextOf(models.For(session.State, new(I<ServiceItem>(100), I<Slide>(1)))!));

        var timer = new RenderTimerRun { Style = Style, TimerName = "Countdown" };
        Assert.Equal("Starts in ⏱ Countdown", RemoteView.TextOf(Model(Box(false, P(T("Starts in "), timer)))));
    }

    [Fact]
    public void REM_006_text_leaves_out_copyright_and_joins_boxes_with_a_blank_line()
    {
        var model = Model(
            Box(false, P(T("Amazing grace")), P(T("How sweet "), T("the sound"))),
            Box(true, P(T("© 2020 Someone"))),
            Box(false, P(T("  "))),
            Box(false, new RenderParagraph { Marker = "•", Runs = [T("Point")] }));

        Assert.Equal("Amazing grace\nHow sweet the sound\n\n• Point", RemoteView.TextOf(model));
        Assert.Equal("", RemoteView.TextOf(Model(Box(true, P(T("© only"))))));
    }

    [Fact]
    public void REM_006_state_has_Show_title_slide_n_of_m_mode_and_screen()
    {
        using var lib = new TestLibrary().With(Template(), Show(10, 1, 2, 3), Service(1, Day, Ref(100, 10)));
        var (models, session) = Rig(lib);
        session.StartPresenting(ServiceMode.Live, CommandOrigin.Operator);
        session.Next(CommandOrigin.Operator);
        session.SetScreen(ScreenState.Black, CommandOrigin.Operator);

        var view = View(models, session);

        Assert.True(view.Open);
        Assert.True(view.Presenting);
        Assert.Equal("live", view.Mode);
        Assert.Equal("black", view.Screen);
        var current = view.Current!;
        Assert.Equal(I<ServiceItem>(100).ToString(), current.Item);
        Assert.Equal(I<Slide>(2).ToString(), current.Slide);
        Assert.Equal("Show 10", current.Show);
        Assert.Equal((2, 3), (current.Number, current.Count));
        Assert.Equal("S2", current.Title);
        Assert.Equal("Slide 2", current.Text);
    }

    [Fact]
    public void REM_006_next_names_its_Show_only_when_it_is_another_Show()
    {
        using var lib = new TestLibrary().With(Template(), Show(10, 1, 2), Show(20, 3), Service(1, Day, Ref(100, 10), Ref(200, 20)));
        var (models, session) = Rig(lib);
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);

        var first = View(models, session);
        Assert.Equal("rehearse", first.Mode);
        Assert.Equal(new RemoteNext(null, "S2", "Slide 2"), first.Next);

        session.Next(CommandOrigin.Operator);
        Assert.Equal(new RemoteNext("Show 20", "S3", "Slide 3"), View(models, session).Next);

        session.Next(CommandOrigin.Operator);
        Assert.Null(View(models, session).Next); // the end of the Service
    }

    [Fact]
    public void REM_006_not_presenting_shows_the_selected_slide()
    {
        using var lib = new TestLibrary().With(Template(), Show(10, 1, 2), Service(1, Day, Ref(100, 10)));
        var (models, session) = Rig(lib);
        session.Select(I<ServiceItem>(100), I<Slide>(2), CommandOrigin.Operator);

        var view = View(models, session);

        Assert.True(view.Open);
        Assert.False(view.Presenting);
        Assert.Null(view.Mode);
        Assert.Equal("S2", view.Current!.Title);
        Assert.Equal((2, 2), (view.Current.Number, view.Current.Count));
        Assert.Null(view.Next);
    }

    [Fact]
    public void REM_006_no_session_is_not_open()
    {
        var view = RemoteView.State(null, _ => null);

        Assert.False(view.Open);
        Assert.False(view.Presenting);
        Assert.Null(view.Current);
    }

    [Fact]
    public void REM_006_untitled_slide_is_called_Slide_n()
    {
        using var lib = new TestLibrary().With(
            Template(),
            Show(10, 1) with { Slides = [Slide(1, "One"), Slide(2, "Two") with { Label = " " }] },
            Service(1, Day, Ref(100, 10)));
        var (models, session) = Rig(lib);
        session.StartPresenting(ServiceMode.Live, CommandOrigin.Operator);
        session.Next(CommandOrigin.Operator);

        Assert.Equal("Slide 2", View(models, session).Current!.Title);
    }

    [Fact]
    public void REM_006_slide_with_no_model_has_no_text()
    {
        Assert.Equal("", RemoteView.TextOf(null));
        Assert.Equal("", RemoteView.TextOf(Model()));
    }

    // ---- C11.4a: the state programs read (REM-013, decision 9) ----

    [Fact]
    public void REM_013_state_has_the_previous_current_and_next_slide_with_their_ids()
    {
        using var lib = new TestLibrary().With(Template(), Show(10, 1, 2), Show(20, 3), Service(1, Day, Ref(100, 10), Ref(200, 20)));
        var (models, session) = Rig(lib);
        session.StartPresenting(ServiceMode.Live, CommandOrigin.Operator);
        session.Next(CommandOrigin.Operator);
        session.SetScreen(ScreenState.Logo, CommandOrigin.Operator);

        var view = AppView(models, session);

        Assert.Equal((true, true, "live", "logo", "r1"), (view.Open, view.Presenting, view.Mode, view.Screen, view.Revision));
        Assert.Equal(new RemoteSlide(I<ServiceItem>(100).ToString(), I<Slide>(1).ToString(), "Show 10", 1, 2, "S1", "Slide 1"), view.Previous);
        Assert.Equal(new RemoteSlide(I<ServiceItem>(100).ToString(), I<Slide>(2).ToString(), "Show 10", 2, 2, "S2", "Slide 2"), view.Current);
        Assert.Equal(new RemoteSlide(I<ServiceItem>(200).ToString(), I<Slide>(3).ToString(), "Show 20", 1, 1, "S3", "Slide 3"), view.Next);

        session.Next(CommandOrigin.Operator);
        Assert.Null(AppView(models, session).Next); // the end of the Service
    }

    [Fact]
    public void REM_013_not_presenting_has_only_the_selected_slide()
    {
        using var lib = new TestLibrary().With(Template(), Show(10, 1, 2, 3), Service(1, Day, Ref(100, 10)));
        var (models, session) = Rig(lib);
        session.Select(I<ServiceItem>(100), I<Slide>(2), CommandOrigin.Operator);

        var view = AppView(models, session);

        Assert.Equal((true, false, null, "normal"), (view.Open, view.Presenting, view.Mode, view.Screen));
        Assert.Equal("S2", view.Current!.Title);
        Assert.Null(view.Previous);
        Assert.Null(view.Next);
    }

    [Fact]
    public void REM_013_no_Service_open_has_only_the_revision() =>
        Assert.Equal(new RemoteAppState { Revision = "r1" }, RemoteView.AppState(null, "r1", _ => null));

    // ---- C8.1b: the Slides screen's outline (REM-011, decision 4) ----

    private static string TitleOf(ServiceItem item, Domain.Navigation.SequenceItem entry) =>
        entry.Show?.Title ?? (item is PlaceholderItem p ? p.Placeholder.Label : "Unknown Show");

    [Fact]
    public void REM_011_outline_lists_every_entry_with_choosable_flags()
    {
        var placeholder = new PlaceholderItem { Id = I<ServiceItem>(300), Placeholder = new PlaceholderSpec { Label = "Sermon" } };
        using var lib = new TestLibrary().With(
            Template(),
            Show(10, 1, 2),
            Show(30),
            Service(1, Day, Ref(100, 10), placeholder, Ref(200, 99), Ref(400, 30)));
        var (models, session) = Rig(lib);

        var outline = RemoteView.Outline(session.State, slide => models.For(session.State, slide), TitleOf);

        Assert.Equal([1, 2, 3, 4], outline.Items.Select(i => i.Number));
        Assert.Equal([I<ServiceItem>(100).ToString(), I<ServiceItem>(300).ToString(), I<ServiceItem>(200).ToString(), I<ServiceItem>(400).ToString()], outline.Items.Select(i => i.Item));
        Assert.Equal(["Show 10", "Sermon", "Unknown Show", "Show 30"], outline.Items.Select(i => i.Title));
        Assert.Equal([true, false, false, false], outline.Items.Select(i => i.Choosable)); // a Placeholder, a missing Show and a Show with no slides can't be chosen
        Assert.Equal(2, outline.Items[0].Slides.Count);
        Assert.All(outline.Items.Skip(1), i => Assert.Empty(i.Slides));
    }

    [Fact]
    public void REM_011_outline_slides_have_number_title_text_and_skipped()
    {
        using var lib = new TestLibrary().With(
            Template(),
            Show(10, 1) with { Slides = [Slide(1, "Welcome, {{preacher}}"), Slide(2, "Two") with { Label = "" }, Slide(3, "Three")] },
            Service(1, Day, Ref(100, 10, 2)));
        var (models, session) = Rig(lib);

        var slides = RemoteView.Outline(session.State, slide => models.For(session.State, slide), TitleOf).Items[0].Slides;

        Assert.Equal(
            [
                new RemoteCard(I<Slide>(1).ToString(), 1, "S1", "Welcome, Pastor Ana", false, null),
                new RemoteCard(I<Slide>(2).ToString(), 2, "Slide 2", "Two", true, null),
                new RemoteCard(I<Slide>(3).ToString(), 3, "S3", "Three", false, null),
            ],
            slides);
    }

    [Fact]
    public void REM_011_no_session_has_an_empty_outline() =>
        Assert.Empty(RemoteView.Outline(null, _ => null, TitleOf).Items);

    // ---- C10.2c: title colors on the cards (SHOW-009, REM-011) ----

    [Fact]
    public void REM_011_cards_carry_their_title_color()
    {
        using var lib = new TestLibrary().With(
            Template(),
            Show(10, 1) with
            {
                Slides =
                [
                    Slide(1, "One") with { Label = "Verse 1" },
                    Slide(2, "Two") with { Label = "Chorus", LabelColor = "pink" },
                    Slide(3, "Three") with { Label = "Welcome" },
                ],
            },
            Service(1, Day, Ref(100, 10)));
        var (models, session) = Rig(lib);

        var slides = RemoteView.Outline(session.State, slide => models.For(session.State, slide), TitleOf).Items[0].Slides;

        Assert.Equal(["#1A73E8", "#C2185B", null], slides.Select(s => s.Color));
    }

    [Fact]
    public void SHOW_009_a_Show_Copy_keeps_its_slides_colors()
    {
        var copy = new ShowCopyItem
        {
            Id = I<ServiceItem>(100),
            LocalShow = Show(10, 1) with { Slides = [Slide(1, "One") with { Label = "Bridge" }, Slide(2, "Two") with { Label = "Bridge", LabelColor = "teal" }] },
        };
        using var lib = new TestLibrary().With(Template(), Service(1, Day, copy));
        var (models, session) = Rig(lib);

        var slides = RemoteView.Outline(session.State, slide => models.For(session.State, slide), TitleOf).Items[0].Slides;

        Assert.Equal(["#8430CE", "#3F7F7F"], slides.Select(s => s.Color));
    }
}
