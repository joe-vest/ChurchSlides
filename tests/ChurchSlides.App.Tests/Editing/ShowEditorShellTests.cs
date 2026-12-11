using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Check;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The Show editor shell (C2.4c): slide list operations, Skipped marks, labels, Details and Template choices.</summary>
public sealed class ShowEditorShellTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-shell-" + Guid.NewGuid().ToString("N"));
    private readonly FakeClock clock = new();
    private readonly FakePrompts prompts = new();
    private readonly FolderLibrary library;
    private readonly FileDraftStore drafts;

    public ShowEditorShellTests()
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

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    private static Id<Show> SongId => SampleLibrary.AmazingGraceId;

    private Show OnDisk() => library.Shows.Load(SongId)!.Result.Value!;

    private ShowEditorViewModel Open()
    {
        var loaded = LoadedLibrary.Load(library);
        var session = ShowEditSession.Open(library, drafts, SongId, clock, null, out var problem) ?? throw new InvalidOperationException(problem);
        return new ShowEditorViewModel(session, loaded, prompts);
    }

    private void Run(Action<ShowEditorViewModel> test) => Sta.Run(() => test(Open()));

    private List<Id<Slide>> Ids(ShowEditorViewModel vm) => [.. vm.Show.Slides.Select(s => s.Id)];

    private Id<Template> TemplateNamed(string name) => LoadedLibrary.Load(library).TemplateSet.Templates.Values.Single(t => t.Name == name).Id;

    private static IEnumerable<string> RenderedText(RenderModel model) =>
        model.TextBoxes.SelectMany(b => b.Paragraphs).SelectMany(p => p.Runs).OfType<RenderTextRun>().Select(r => r.Text);

    // ---- Slide list (decision 12) ----

    [Fact]
    public void TPL_026_SHOW_001_add_slide_goes_after_the_current_one_with_bound_boxes_and_is_one_undo_step() => Run(vm =>
    {
        vm.SlideIndex = 1;
        vm.AddSlide();

        Assert.Equal(5, vm.Show.Slides.Length);
        Assert.Equal(5, vm.Slides.Count);
        Assert.Equal(2, vm.SlideIndex);
        Assert.Equal("", vm.CurrentSlide.Label);
        Assert.NotEmpty(vm.CurrentSlide.TextBoxes);
        Assert.All(vm.CurrentSlide.TextBoxes, b => Assert.False(b.IsDetached));
        Assert.All(vm.CurrentSlide.TextBoxes, b => Assert.NotEqual("Copyright", b.TemplateBoxName));
        Assert.Equal(vm.CurrentSlide.TextBoxes[0].Id, vm.SelectedBox!.Id);

        vm.Undo();
        Assert.Equal(4, vm.Show.Slides.Length);
        Assert.Equal(4, vm.Slides.Count);
    });

    [Fact]
    public void SHOW_001_SAFE_003_duplicate_delete_and_move_change_the_list_and_each_undo_in_one_step() => Run(vm =>
    {
        var ids = Ids(vm);
        Assert.False(vm.CanUndo);

        vm.DuplicateSlide();
        Assert.Equal(5, vm.Show.Slides.Length);
        Assert.Equal(1, vm.SlideIndex);
        Assert.NotEqual(ids[0], vm.Show.Slides[1].Id);
        Assert.Equal(vm.Show.Slides[0].TextBoxes[0].Content.ToPlainText(), vm.Show.Slides[1].TextBoxes[0].Content.ToPlainText());
        vm.Undo();
        Assert.Equal(ids, Ids(vm));

        vm.SlideIndex = 1;
        vm.DeleteSlide();
        Assert.Equal([ids[0], ids[2], ids[3]], Ids(vm));
        Assert.Equal(1, vm.SlideIndex);
        vm.Undo();
        Assert.Equal(ids, Ids(vm));

        vm.SlideIndex = 0;
        vm.MoveSlideDown();
        Assert.Equal([ids[1], ids[0], ids[2], ids[3]], Ids(vm));
        Assert.Equal(1, vm.SlideIndex);
        Assert.Equal("Verse 1", vm.Slides[1].Label);
        vm.MoveSlideUp();
        Assert.Equal(ids, Ids(vm));
        Assert.Equal(0, vm.SlideIndex);
        vm.Undo();
        Assert.Equal([ids[1], ids[0], ids[2], ids[3]], Ids(vm));
        vm.Undo();
        Assert.Equal(ids, Ids(vm));
        Assert.False(vm.CanUndo);

        vm.MoveSlideUp(); // at the top: nothing
        Assert.Equal(ids, Ids(vm));
        Assert.False(vm.CanUndo);
    });

    [Fact]
    public void SHOW_001_a_drop_moves_the_dragged_slide_to_the_gap_in_one_undo_step() => Run(vm =>
    {
        var ids = Ids(vm);

        vm.DropSlide(from: 0, gap: 3); // between slides 3 and 4
        Assert.Equal([ids[1], ids[2], ids[0], ids[3]], Ids(vm));
        Assert.Equal(2, vm.SlideIndex);
        vm.Undo();
        Assert.Equal(ids, Ids(vm));

        vm.DropSlide(from: 3, gap: 0); // above the first
        Assert.Equal([ids[3], ids[0], ids[1], ids[2]], Ids(vm));
        vm.Undo();

        vm.DropSlide(from: 1, gap: 4); // after the last
        Assert.Equal([ids[0], ids[2], ids[3], ids[1]], Ids(vm));
        vm.Undo();

        vm.DropSlide(from: 1, gap: 1); // where it is
        vm.DropSlide(from: 1, gap: 2);
        Assert.Equal(ids, Ids(vm));
        Assert.False(vm.CanUndo);
    });

    [Fact]
    public void SHOW_001_deleting_every_slide_leaves_the_no_slides_canvas_and_add_slide_works_from_there() => Run(vm =>
    {
        while (vm.HasSlides) vm.DeleteSlide();

        Assert.Empty(vm.Show.Slides);
        Assert.Empty(vm.Slides);
        Assert.Empty(vm.Boxes);
        Assert.Null(vm.SelectedTextBox);
        Assert.False(vm.CanInsertTimer);
        vm.AddTextBox(); // box commands do nothing
        vm.DeleteSlide();
        vm.DuplicateSlide();
        vm.MoveSlideDown();
        Assert.Empty(vm.Show.Slides);
        Assert.Empty(vm.CanvasModel.TextBoxes.Where(b => !b.IsCopyright));

        vm.AddSlide();
        Assert.True(vm.HasSlides);
        Assert.Single(vm.Show.Slides);
        Assert.Equal(0, vm.SlideIndex);
        Assert.NotNull(vm.SelectedBox);

        vm.Undo();
        Assert.False(vm.HasSlides);
    });

    [Fact]
    public void SHOW_001_an_empty_show_saves_and_reopens() => Sta.Run(() =>
    {
        var vm = Open();
        while (vm.HasSlides) vm.DeleteSlide();
        Assert.True(vm.Save());
        Assert.Empty(OnDisk().Slides);

        var reopened = Open();
        Assert.False(reopened.HasSlides);
        Assert.Empty(reopened.Slides);
        Assert.Null(reopened.SelectedBox);
    });

    [Fact]
    public void SHOW_002_label_edits_show_in_the_list_and_are_never_in_the_render_model() => Run(vm =>
    {
        vm.SlideIndex = 1;
        vm.SlideLabel = "Chorus Zebra";

        Assert.Equal("Chorus Zebra", vm.CurrentSlide.Label);
        Assert.Equal("Chorus Zebra", vm.Slides[1].Label);
        vm.SelectBox(null); // the canvas then shows all text
        Assert.DoesNotContain(RenderedText(vm.CanvasModel), t => t.Contains("Zebra", StringComparison.Ordinal));

        vm.Undo();
        Assert.Equal("Verse 2", vm.SlideLabel);
    });

    // ---- Skipped marks (SHOW-008, SVC-025) ----

    [Fact]
    public void SHOW_008_a_catalog_editor_shows_Skipped_marks_and_can_set_them_as_one_undo_step() => Run(vm =>
    {
        Assert.True(vm.ShowsSkipMarks);
        Assert.True(vm.CanSkip);
        Assert.True(vm.Slides[2].IsSkipped); // Verse 3 in the sample

        vm.SetSkipped(0, true);
        Assert.True(vm.Show.Slides[0].SkippedByDefault);
        Assert.True(vm.Slides[0].IsSkipped);
        vm.SetSkipped(2, false);
        Assert.False(vm.Slides[2].IsSkipped);

        vm.Undo();
        Assert.True(vm.Slides[2].IsSkipped);
        vm.Undo();
        Assert.False(vm.Slides[0].IsSkipped);
    });

    [Fact]
    public void SVC_025_skip_is_disabled_with_the_reason_on_a_show_with_audio_cues() => Sta.Run(() =>
    {
        var song = OnDisk();
        var cued = song with
        {
            Audio = new AudioTrack
            {
                MediaPath = LibraryRelativePath.Create("media/audio/amazing-grace.mp3"),
                Cues = [new Cue(song.Slides[0].Id, TimeSpan.Zero)],
            },
        };
        Assert.True(library.Shows.Save(cued, library.Shows.Load(SongId)!.Stamp).Succeeded);
        var vm = Open();

        Assert.False(vm.CanSkip);
        Assert.Equal(ShowEditorViewModel.SkipReason, vm.SkipToolTip);
        vm.SetSkipped(0, true);
        Assert.False(vm.Show.Slides[0].SkippedByDefault);
        Assert.False(vm.IsDirty);
    });

    // ---- Details (decision 14) ----

    [Fact]
    public void SHOW_003_details_fields_commit_into_the_draft_each_as_one_undo_step() => Run(vm =>
    {
        vm.ShowTitle = "Amazing Grace (My Chains)";
        vm.Authors = "John Newton, Chris Tomlin";
        vm.Copyright = "2006 worshiptogether.com";
        vm.CcliNumber = "4768151";
        vm.IsPublicDomain = false;
        vm.Kind = ShowKind.Presentation;

        Assert.Equal("Amazing Grace (My Chains)", vm.Show.Title);
        Assert.Equal("Show Editor: Amazing Grace (My Chains) ●", vm.Title); // C5.2f: the screen name, then what is open
        Assert.Equal("John Newton, Chris Tomlin", vm.Show.Metadata!.Authors);
        Assert.Equal("2006 worshiptogether.com", vm.Show.Metadata.Copyright);
        Assert.Equal("4768151", vm.Show.Metadata.CcliSongNumber);
        Assert.False(vm.Show.Metadata.IsPublicDomain);
        Assert.Equal(ShowKind.Presentation, vm.Show.Kind);
        Assert.Equal(CopyrightPlacement.FirstSlide, vm.Show.CopyrightPlacement); // changing Kind changes nothing else

        vm.Undo();
        Assert.Equal(ShowKind.Song, vm.Kind);
        vm.Undo();
        Assert.True(vm.IsPublicDomain);
        vm.Undo();
        vm.Undo();
        vm.Undo();
        Assert.Equal("John Newton", vm.Authors);
        vm.Undo();
        Assert.Equal("Amazing Grace", vm.ShowTitle);
        Assert.False(vm.CanUndo);

        vm.Authors = "  "; // blank is stored as none
        Assert.Null(vm.Show.Metadata!.Authors);
    });

    [Fact]
    public void SHOW_003_an_empty_title_is_refused_on_save_with_the_reason() => Run(vm =>
    {
        vm.ShowTitle = "   ";
        Assert.False(vm.Save());
        Assert.Contains(ShowEditorViewModel.EmptyTitleReason, prompts.Errors);
        Assert.Equal("Amazing Grace", OnDisk().Title);
        Assert.True(vm.IsDirty);
    });

    [Fact]
    public void SHOW_004_copyright_placement_moves_the_copyright_box_on_the_canvas() => Run(vm =>
    {
        vm.IsPublicDomain = false;
        vm.Copyright = "1779 John Newton";
        Assert.Contains(vm.CanvasModel.TextBoxes, b => b.IsCopyright);

        vm.CopyrightPlacement = CopyrightPlacement.LastSlide;
        Assert.DoesNotContain(vm.CanvasModel.TextBoxes, b => b.IsCopyright);
        vm.SlideIndex = 3;
        Assert.Contains(vm.CanvasModel.TextBoxes, b => b.IsCopyright);

        vm.CopyrightPlacement = CopyrightPlacement.None;
        Assert.DoesNotContain(vm.CanvasModel.TextBoxes, b => b.IsCopyright);
    });

    [Fact]
    public void SHOW_005_TPL_010_slide_template_over_show_default_over_category_default() => Run(vm =>
    {
        Assert.Equal(TemplateNamed("Hymns"), vm.CanvasModel.TemplateId); // the Category's
        Assert.Equal("Category's default (Hymns)", vm.DefaultTemplateChoices[0].Name);
        Assert.Null(vm.SelectedDefaultTemplate.Value);
        Assert.Equal("Show default (Hymns)", vm.SlideTemplateChoices[0].Name);

        vm.SelectedDefaultTemplate = vm.DefaultTemplateChoices.Single(c => c.Name == "Worship");
        Assert.Equal(TemplateNamed("Worship"), vm.Show.DefaultTemplateId);
        Assert.Equal(TemplateNamed("Worship"), vm.CanvasModel.TemplateId);
        Assert.Equal("Show default (Worship)", vm.SlideTemplateChoices[0].Name);

        vm.SelectedSlideTemplate = vm.SlideTemplateChoices.Single(c => c.Name == "Plain");
        Assert.Equal(TemplateNamed("Plain"), vm.CurrentSlide.TemplateOverrideId);
        Assert.Equal(TemplateNamed("Plain"), vm.CanvasModel.TemplateId);
        vm.SlideIndex = 1;
        Assert.Equal(TemplateNamed("Worship"), vm.CanvasModel.TemplateId);
        Assert.Null(vm.SelectedSlideTemplate.Value);

        vm.SlideIndex = 0;
        vm.SelectedSlideTemplate = vm.SlideTemplateChoices[0];
        Assert.Null(vm.CurrentSlide.TemplateOverrideId);
        Assert.Equal(TemplateNamed("Worship"), vm.CanvasModel.TemplateId);

        vm.Undo();
        Assert.Equal(TemplateNamed("Plain"), vm.CanvasModel.TemplateId);
    });

    [Fact]
    public void TPL_014_a_deleted_Template_shows_as_missing_in_both_lists_until_the_default_is_chosen() => Sta.Run(() =>
    {
        Id<Template> showGone = Id<Template>.New(), slideGone = Id<Template>.New();
        var song = OnDisk();
        Assert.True(library.Shows.Save(song with
        {
            DefaultTemplateId = showGone,
            Slides = song.Slides.SetItem(0, song.Slides[0] with { TemplateOverrideId = slideGone }),
        }, library.Shows.Load(SongId)!.Stamp).Succeeded);
        var vm = Open();
        static bool IsMissing(EditorChoice<Id<Template>?> c) => c.Name.StartsWith("Missing Template", StringComparison.Ordinal);
        bool Warns() => ServiceCheck.Run(CheckInput.For(new Service
        {
            Id = Id<Service>.New(),
            Name = "Sunday",
            Date = new(2026, 12, 6),
            Items = [new ShowCopyItem { Id = Id<ServiceItem>.New(), LocalShow = vm.Show }],
        }, LoadedLibrary.Load(library))).Any(w => w.Rule == CheckRules.Template);

        Assert.Equal((showGone, "Missing Template (Hymns is used)"), (vm.SelectedDefaultTemplate.Value, vm.SelectedDefaultTemplate.Name));
        Assert.Equal((slideGone, "Missing Template (Hymns is used)"), (vm.SelectedSlideTemplate.Value, vm.SelectedSlideTemplate.Name));
        Assert.Equal(vm.SelectedSlideTemplate, vm.SlideTemplateChoices[^1]);
        Assert.True(Warns());

        vm.SlideIndex = 1; // a slide without its own Template has nothing missing
        Assert.DoesNotContain(vm.SlideTemplateChoices, IsMissing);
        Assert.Null(vm.SelectedSlideTemplate.Value);

        vm.SlideIndex = 0;
        vm.SelectedSlideTemplate = vm.SlideTemplateChoices[0];
        Assert.Null(vm.CurrentSlide.TemplateOverrideId);
        Assert.DoesNotContain(vm.SlideTemplateChoices, IsMissing);

        vm.SelectedDefaultTemplate = vm.DefaultTemplateChoices[0];
        Assert.Null(vm.Show.DefaultTemplateId);
        Assert.DoesNotContain(vm.DefaultTemplateChoices, IsMissing);
        Assert.False(Warns());
    });

    [Fact]
    public void Decision_10_a_show_whose_category_is_missing_has_no_category_chosen_until_one_is_picked() => Sta.Run(() =>
    {
        Assert.True(library.Shows.Save(OnDisk() with { CategoryId = Id<Category>.New() }, library.Shows.Load(SongId)!.Stamp).Succeeded);
        var vm = Open();

        Assert.Null(vm.SelectedCategory);
        Assert.True(vm.CategoryMissing);
        Assert.True(vm.Save()); // allowed

        vm.SelectedCategory = vm.CategoryChoices.Single(c => c.Name == "Worship");
        Assert.False(vm.CategoryMissing);
        Assert.Equal(TemplateNamed("Worship"), vm.CanvasModel.TemplateId);
    });
}
