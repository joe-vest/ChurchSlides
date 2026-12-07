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
}
