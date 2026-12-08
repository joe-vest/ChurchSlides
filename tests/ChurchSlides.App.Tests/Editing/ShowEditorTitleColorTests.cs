using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>
/// Slide title colors in the Show Editor (C10.2c decisions 5-7, SHOW-009) on the sample's Amazing Grace
/// (Verse 1 to Verse 4, all automatic blue).
/// </summary>
public sealed class ShowEditorTitleColorTests : IDisposable
{
    private static readonly string Blue = SlideTitleColors.Blue.Hex;
    private static readonly string Pink = SlideTitleColors.Pink.Hex;

    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-colors-" + Guid.NewGuid().ToString("N"));
    private readonly FolderLibrary library;
    private readonly FileDraftStore drafts;

    public ShowEditorTitleColorTests()
    {
        library = new FolderLibrary(Path.Combine(root, "Library"));
        Assert.Empty(SampleLibrary.Write(library));
        drafts = new FileDraftStore(new LocalDataPaths(Path.Combine(root, "Local")));
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset Now => new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);
    }

    private void Run(Action<ShowEditorViewModel> test) => Sta.Run(() =>
    {
        var session = ShowEditSession.Open(library, drafts, SampleLibrary.AmazingGraceId, new FixedClock(), null, out var problem)
                      ?? throw new InvalidOperationException(problem);
        test(new ShowEditorViewModel(new CatalogShowTarget(session), LoadedLibrary.Load(library), new FakePrompts()));
    });

    /// <summary>Retitles slides 2 and 4 "Chorus", as one Show: Verse 1, Chorus, Verse 3, Chorus.</summary>
    private static void TwoChoruses(ShowEditorViewModel vm)
    {
        vm.SlideIndex = 1;
        vm.SlideLabel = "Chorus";
        vm.SlideIndex = 3;
        vm.SlideLabel = "chorus ";
    }

    [Fact]
    public void SHOW_009_editor_rows_show_the_title_color() => Run(vm =>
    {
        Assert.All(vm.Slides, row => Assert.Equal(Blue, row.TitleColor));

        vm.SlideIndex = 2;
        vm.SlideLabel = "Welcome";
        Assert.Null(vm.Slides[2].TitleColor); // neutral

        vm.SlideLabel = "Bridge";
        Assert.Equal(SlideTitleColors.Purple.Hex, vm.Slides[2].TitleColor);
    });

    [Fact]
    public void SHOW_009_title_color_applies_to_same_title_slides_as_one_undo_step() => Run(vm =>
    {
        TwoChoruses(vm);

        vm.SetTitleColor(1, SlideTitleColors.Pink.Name);

        Assert.Equal([Blue, Pink, Blue, Pink], vm.Slides.Select(r => r.TitleColor));
        Assert.Equal([null, "pink", null, "pink"], vm.Show.Slides.Select(s => s.LabelColor));

        vm.Undo();
        Assert.Equal([null, null, null, null], vm.Show.Slides.Select(s => s.LabelColor));
        Assert.Equal(SlideTitleColors.Red.Hex, vm.Slides[1].TitleColor);
        Assert.Equal(SlideTitleColors.Red.Hex, vm.Slides[3].TitleColor);
    });

    [Fact]
    public void SHOW_009_Automatic_returns_to_the_rule() => Run(vm =>
    {
        TwoChoruses(vm);
        vm.SetTitleColor(3, SlideTitleColors.Pink.Name);

        vm.SetTitleColor(1, null);

        Assert.Equal([null, null, null, null], vm.Show.Slides.Select(s => s.LabelColor));
        Assert.Equal(SlideTitleColors.Red.Hex, vm.Slides[3].TitleColor);
    });

    [Fact]
    public void SHOW_009_title_color_is_off_for_a_slide_with_no_title() => Run(vm =>
    {
        vm.SlideIndex = 0;
        vm.SlideLabel = "  ";

        Assert.False(vm.CanSetTitleColor(0));
        Assert.True(vm.CanSetTitleColor(1));
        Assert.Equal("Give the slide a title first", ShowEditorViewModel.NoTitleColorReason);

        vm.SetTitleColor(0, SlideTitleColors.Pink.Name);
        Assert.Null(vm.Show.Slides[0].LabelColor);
        Assert.Null(vm.Slides[0].TitleColor);
    });

    [Fact]
    public void SHOW_009_the_menu_checks_the_current_choice() => Run(vm =>
    {
        Assert.Null(vm.TitleColorOf(0)); // Automatic

        vm.SetTitleColor(0, SlideTitleColors.Blue.Name); // kept even though it equals the automatic color

        Assert.Equal("blue", vm.TitleColorOf(0));
        Assert.Null(vm.TitleColorOf(1));
        Assert.Equal("blue", vm.Show.Slides[0].LabelColor);
    });

    [Fact]
    public void SHOW_009_duplicate_keeps_the_color() => Run(vm =>
    {
        vm.SetTitleColor(0, SlideTitleColors.Pink.Name);
        vm.SlideIndex = 0;

        vm.DuplicateSlide();

        Assert.Equal("pink", vm.Show.Slides[1].LabelColor);
        Assert.Equal(Pink, vm.Slides[1].TitleColor);
    });
}
