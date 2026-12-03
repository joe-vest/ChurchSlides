using ChurchSlides.Domain.Time;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Resolved slides for the Output, built from the presentation state and cached per slide (ARCH 5.1).</summary>
public class SlideModelsTests
{
    private static readonly DateOnly Day = new(2026, 12, 6);

    private static (SlideModels Models, PresentationSession Session) Rig(TestLibrary lib)
    {
        var loaded = LoadedLibrary.Load(lib.Library);
        var service = loaded.FindService(I<Service>(1))!;
        return (new SlideModels(loaded), new PresentationSession(service, loaded.FindShow, () => [], e => throw e, new SystemClock()));
    }

    private static SlideRef R(int item, int slide) => new(I<ServiceItem>(item), I<Slide>(slide));

    private static string Text(RenderModel model, bool copyright = false) =>
        string.Concat(model.TextBoxes.Where(b => b.IsCopyright == copyright)
            .SelectMany(b => b.Paragraphs).SelectMany(p => p.Runs).OfType<RenderTextRun>().Select(r => r.Text));

    [Fact]
    public void CCLI_004_copyright_goes_on_the_first_displayed_slide_when_the_first_is_skipped()
    {
        using var lib = new TestLibrary().With(Template(), Show(10, 1, 2, 3), Service(1, Day, Ref(100, 10, skipped: 1)));
        var (models, session) = Rig(lib);

        Assert.DoesNotContain(models.For(session.State, R(100, 1))!.TextBoxes, b => b.IsCopyright);
        Assert.Contains(models.For(session.State, R(100, 2))!.TextBoxes, b => b.IsCopyright);
        Assert.DoesNotContain(models.For(session.State, R(100, 3))!.TextBoxes, b => b.IsCopyright);
    }

    [Fact]
    public void VAR_003_variables_come_from_the_presented_service()
    {
        using var lib = new TestLibrary().With(
            Template(),
            Show(10, 1) with { Slides = [Slide(1, "Today: {{preacher}}")] },
            Service(1, Day, Ref(100, 10)));
        var (models, session) = Rig(lib);

        Assert.Equal("Today: Pastor Ana", Text(models.For(session.State, R(100, 1))!));
    }

    [Fact]
    public void LIVE_040_the_cache_returns_the_same_model_until_cleared()
    {
        using var lib = new TestLibrary().With(Template(), Show(10, 1), Service(1, Day, Ref(100, 10)));
        var (models, session) = Rig(lib);

        var first = models.For(session.State, R(100, 1));
        Assert.Same(first, models.For(session.State, R(100, 1)));

        models.Clear();
        var after = models.For(session.State, R(100, 1));
        Assert.NotSame(first, after);
        Assert.Equal("Slide 1", Text(after!));
    }

    [Fact]
    public void SVC_026_a_slide_that_is_not_in_the_service_gives_no_model()
    {
        using var lib = new TestLibrary().With(Template(), Show(10, 1), Service(1, Day, Ref(100, 10), Ref(101, 99)));
        var (models, session) = Rig(lib);

        Assert.Null(models.For(session.State, R(100, 2)));
        Assert.Null(models.For(session.State, R(101, 1))); // a missing Show
    }
}
