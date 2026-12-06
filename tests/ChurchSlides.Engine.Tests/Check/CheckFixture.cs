using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine.Check;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests.Check;

/// <summary>Builds a <see cref="CheckInput"/> from objects in memory, with <see cref="TestLibrary"/>'s small-number Ids.</summary>
internal static class CheckFixture
{
    public static readonly DateOnly Day = new(2026, 12, 6);

    public static CheckInput Input(Service service, params Show[] shows) => Input(service, Settings(), shows);

    public static CheckInput Input(Service service, LibrarySettings settings, params Show[] shows) => new()
    {
        Service = service,
        FindShow = id => shows.FirstOrDefault(s => s.Id == id),
        Templates = new TemplateSet([Template()], [new Category { Id = CategoryId, Name = "Songs" }], TemplateId),
        Settings = settings,
    };

    /// <summary>A Song with full details and a CCLI number, so the song rules are quiet.</summary>
    public static Show Song(int id, params int[] slides)
    {
        var show = Show(id, slides);
        return show with { Metadata = show.Metadata! with { CcliSongNumber = "22025" } };
    }

    public static Show Presentation(int id, params int[] slides) =>
        Show(id, slides) with { Kind = ShowKind.Presentation, Metadata = null, CopyrightPlacement = CopyrightPlacement.None };

    public static IReadOnlyList<CheckWarning> Run(CheckInput input, string? rule = null) =>
        [.. ServiceCheck.Run(input).Where(w => rule is null || w.Rule == rule)];

    public static Show WithSlideActions(Show show, int slide, params TriggeredAction[] actions) => show with
    {
        Slides = [.. show.Slides.Select(s => s.Id == I<Slide>(slide) ? s with { Actions = [.. actions] } : s)],
    };

    public static TriggeredAction OnDisplayed(Command command, double delaySeconds = 0) => new()
    {
        Trigger = new SlideDisplayed(),
        Delay = TimeSpan.FromSeconds(delaySeconds),
        Commands = [command],
    };

    public static GoToSlide GoTo(int slide, int? item = null) =>
        new() { Target = new SlideTarget(I<Slide>(slide), item is { } i ? I<ServiceItem>(i) : null) };
}
