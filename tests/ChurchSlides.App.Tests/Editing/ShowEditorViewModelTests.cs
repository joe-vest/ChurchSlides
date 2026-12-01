using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The Show editor's view-model against the sample Library in a temp folder (C2.3c).</summary>
public sealed class ShowEditorViewModelTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-editor-" + Guid.NewGuid().ToString("N"));
    private readonly FakeClock clock = new();
    private readonly FakePrompts prompts = new();
    private readonly FolderLibrary library;
    private readonly FileDraftStore drafts;

    public ShowEditorViewModelTests()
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

    private void Run(Action<ShowEditorViewModel> test) => Sta.Run(() =>
    {
        var loaded = LoadedLibrary.Load(library);
        var session = ShowEditSession.Open(library, drafts, SongId, clock, null, out var problem) ?? throw new InvalidOperationException(problem);
        test(new ShowEditorViewModel(session, loaded, prompts, importImage: ImportImage));
    });

    private MediaImport ImportImage(string file) => MediaFiles.Import(library.Layout, file, MediaFileKind.Image);

    private string ImageOutsideTheLibrary(string name)
    {
        var folder = Path.Combine(root, "Pictures");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        File.WriteAllBytes(path, Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
        return path;
    }

    private static RichText Text(params string[] lines) =>
        new() { Paragraphs = [.. lines.Select(l => new Paragraph { Inlines = TokenMarkup.Parse(l) })] };

    private static string Plain(ShowEditorViewModel vm) => vm.CurrentSlide.TextBoxes.Single(b => b.Id == vm.SelectedBox!.Id).Content.ToPlainText();

    private void SaveToLibrary(Show show) => Assert.True(library.Shows.Save(show, library.Shows.Load(show.Id)!.Stamp).Succeeded);

    [Fact]
    public void Opens_on_the_first_slide_with_its_first_box_selected_and_rows_for_every_slide() => Run(vm =>
    {
        Assert.Equal(4, vm.Slides.Count);
        Assert.Equal("Verse 1", vm.Slides[0].Label);
        Assert.Equal(0, vm.SlideIndex);
        Assert.Equal(vm.CurrentSlide.TextBoxes[0].Id, vm.SelectedBox!.Id);
        Assert.False(vm.IsDirty);
        Assert.Equal(0.065, vm.SelectedDefaults.FontSizeRelative);
    });

    [Fact]
    public void SLD_026_the_canvas_picture_hides_the_text_of_the_box_being_edited_only() => Run(vm =>
    {
        var edited = vm.CanvasModel.TextBoxes.Single(b => b.SourceId == vm.SelectedBox!.Id);
        Assert.Empty(edited.Paragraphs);

        vm.SelectBox(null);
        Assert.NotEmpty(vm.CanvasModel.TextBoxes.Single(b => b.SourceId == vm.CurrentSlide.TextBoxes[0].Id).Paragraphs);
    });

    [Fact]
    public void SLD_021_selecting_a_box_by_its_outline_selects_all_its_text() => Run(vm =>
    {
        var reloads = new List<EditorCaret>();
        vm.EditorReload += reloads.Add;
        var box = vm.CurrentSlide.TextBoxes[0];
        var length = RichTextEdit.Length(box.Content);

        vm.SelectBox(box.Id, allText: true); // already the selected box: the caret becomes the whole text
        Assert.Equal(new EditorCaret(0, box.Id, 0, length), reloads[^1]);

        vm.AddTextBox();
        vm.SelectBox(box.Id, allText: true); // another box
        Assert.Equal(box.Id, vm.SelectedBox!.Id);
        Assert.Equal(new EditorCaret(0, box.Id, 0, length), reloads[^1]);

        vm.SelectBox(vm.CurrentSlide.TextBoxes[1].Id);
        Assert.Equal(0, reloads[^1].End); // clicking inside a box: caret at the start
    });

    [Fact]
    public void SLD_020_a_new_text_box_is_detached_centered_at_60_by_20_percent_and_named_after_the_first_content_box() => Run(vm =>
    {
        vm.AddTextBox();

        var box = vm.CurrentSlide.TextBoxes[^1];
        Assert.Equal(box.Id, vm.SelectedBox!.Id);
        Assert.Equal(new RectRelative(0.2, 0.4, 0.6, 0.2), box.Geometry);
        Assert.Equal("Body", box.TemplateBoxName);
        Assert.True(vm.SelectedBox.IsDetached);
        Assert.True(vm.IsDirty);
    });

    [Fact]
    public void SLD_020_delete_removes_the_selected_box() => Run(vm =>
    {
        vm.AddTextBox();
        vm.DeleteTextBox();

        Assert.Single(vm.CurrentSlide.TextBoxes);
        Assert.Equal(vm.CurrentSlide.TextBoxes[0].Id, vm.SelectedBox!.Id);
    });

    [Fact]
    public void TPL_023_detach_keeps_the_rendered_position_and_reattach_drops_the_geometry() => Run(vm =>
    {
        var before = vm.SelectedBox!.Geometry;

        vm.Detach();
        Assert.True(vm.SelectedBox!.IsDetached);
        Assert.Equal(before, vm.SelectedBox.Geometry);
        Assert.Equal(before, vm.CurrentSlide.TextBoxes[0].Geometry);

        Assert.True(vm.MoveBox(new RectRelative(0.1, 0.1, 0.5, 0.5)));
        vm.Reattach();
        Assert.False(vm.SelectedBox!.IsDetached);
        Assert.Null(vm.CurrentSlide.TextBoxes[0].Geometry);
        Assert.Equal(before, vm.SelectedBox.Geometry);
    });

    [Fact]
    public void TPL_021_a_bound_box_refuses_moves() => Run(vm =>
    {
        Assert.False(vm.MoveBox(new RectRelative(0.1, 0.1, 0.5, 0.5)));

        Assert.Null(vm.CurrentSlide.TextBoxes[0].Geometry);
        Assert.False(vm.IsDirty);
    });

    [Fact]
    public void SLD_023_alignment_and_line_spacing_set_the_box_overrides_and_template_default_clears_them() => Run(vm =>
    {
        vm.SetHAlign(HorizontalAlign.Left);
        vm.SetVAlign(VerticalAlign.Bottom);
        vm.SetLineSpacing(1.5);
        var box = vm.CurrentSlide.TextBoxes[0];
        Assert.Equal((HorizontalAlign.Left, VerticalAlign.Bottom, 1.5), (box.HAlign!.Value, box.VAlign!.Value, box.LineSpacing!.Value));
        var model = vm.CanvasModel.TextBoxes.Single(b => b.SourceId == box.Id);
        Assert.Equal((HorizontalAlign.Left, VerticalAlign.Bottom, 1.5), (model.HAlign, model.VAlign, model.LineSpacing));

        vm.SetHAlign(null);
        vm.SetVAlign(null);
        vm.SetLineSpacing(null);
        box = vm.CurrentSlide.TextBoxes[0];
        Assert.Equal((null, null, null), (box.HAlign, box.VAlign, box.LineSpacing));
        Assert.False(vm.IsDirty);
    });

    [Fact]
    public void SLD_023_line_spacing_is_kept_between_0_8_and_2() => Run(vm =>
    {
        vm.SetLineSpacing(5);
        Assert.Equal(2.0, vm.CurrentSlide.TextBoxes[0].LineSpacing);
        vm.SetLineSpacing(0.1);
        Assert.Equal(0.8, vm.CurrentSlide.TextBoxes[0].LineSpacing);
    });

    [Fact]
    public void TPL_027_a_box_whose_name_the_template_lacks_is_flagged() => Sta.Run(() =>
    {
        var show = OnDisk();
        var slide = show.Slides[1];
        SaveToLibrary(show with { Slides = show.Slides.SetItem(1, slide with { TextBoxes = [slide.TextBoxes[0] with { TemplateBoxName = "Chorus" }] }) });
        var session = ShowEditSession.Open(library, drafts, SongId, clock, null, out _)!;
        var vm = new ShowEditorViewModel(session, LoadedLibrary.Load(library), prompts);

        Assert.True(vm.Slides[1].HasFlag);
        Assert.False(vm.Slides[0].HasFlag);
        vm.SlideIndex = 1;
        Assert.True(vm.SelectedBox!.NotInTemplate);
        Assert.Contains("Chorus", vm.SelectedBox.Flags);
    });

    [Fact]
    public void SLD_028_overflowing_text_is_flagged_on_the_box_and_the_slide_row() => Run(vm =>
    {
        Assert.False(vm.SelectedBox!.Overflows);

        vm.SetText(Text([.. Enumerable.Repeat("A line that keeps the box full of words", 20)]), 0, 0);

        Assert.True(vm.SelectedBox!.Overflows);
        Assert.True(vm.Slides[0].HasFlag);
        Assert.Contains("overflows", vm.SelectedBox.Flags);
        Assert.False(vm.Slides[1].HasFlag);
    });

    [Fact]
    public void TMR_009_timer_insert_only_in_an_empty_box_and_a_mixed_box_is_flagged() => Run(vm =>
    {
        Assert.False(vm.CanInsertTimer);
        Assert.Null(vm.MakeToken(TokenChoice.Timer));
        Assert.Empty(prompts.Asked);

        vm.SetText(RichText.Empty, 0, 0);
        Assert.True(vm.CanInsertTimer);
        prompts.Names.Enqueue("countdown");
        Assert.Equal(new TimerToken { Name = "countdown" }, vm.MakeToken(TokenChoice.Timer));

        vm.SetText(Text("Starts in {{timer:countdown}}"), 0, 0);
        Assert.False(vm.CanInsertTimer);
        Assert.True(vm.SelectedBox!.TimerNotAlone);
        Assert.True(vm.Slides[0].HasFlag);
    });

    [Fact]
    public void SLD_027_variable_names_follow_the_variable_rule() => Run(vm =>
    {
        prompts.Names.Enqueue("not valid");
        Assert.Null(vm.MakeToken(TokenChoice.Variable));
        Assert.Single(prompts.Errors);

        prompts.Names.Enqueue("preacher");
        Assert.Equal(new VariableToken { Name = "preacher" }, vm.MakeToken(TokenChoice.Variable));
        Assert.Equal(new ShowMetadataToken { Field = ShowMetadataField.Ccli }, vm.MakeToken(TokenChoice.CcliNumber));
        Assert.Equal(new ChurchLicenseToken(), vm.MakeToken(TokenChoice.ChurchLicense));
    });

    [Fact]
    public void SAFE_003_undo_of_a_move_a_formatting_change_and_a_typing_pause_each_go_back_one_step_and_redo_forward() => Run(vm =>
    {
        var reloads = new List<EditorCaret>();
        vm.EditorReload += reloads.Add;
        var original = vm.CurrentSlide.TextBoxes[0].Content;

        vm.SetText(Text("Typed"), 5, 5); // a typing pause
        var bold = new RichText { Paragraphs = [new Paragraph { Inlines = [new TextRun { Text = "Typed", Format = new RunFormat { Bold = true } }] }] };
        vm.SetText(bold, 0, 5); // a formatting command
        Assert.Empty(reloads); // the editor's own changes don't reload it
        vm.Detach();
        vm.MoveBox(new RectRelative(0.1, 0.1, 0.5, 0.5));
        reloads.Clear();

        vm.Undo();
        Assert.Equal(vm.CurrentSlide.TextBoxes[0].Geometry, vm.SelectedBox!.Geometry);
        Assert.NotEqual(new RectRelative(0.1, 0.1, 0.5, 0.5), vm.CurrentSlide.TextBoxes[0].Geometry);
        vm.Undo(); // the detach
        Assert.False(vm.SelectedBox!.IsDetached);
        vm.Undo(); // the bold
        Assert.Null(vm.CurrentSlide.TextBoxes[0].Content.Paragraphs[0].Inlines[0].Format);
        Assert.Equal(new EditorCaret(0, vm.SelectedBox!.Id, 5, 5), reloads[^1]);
        vm.Undo(); // the typing
        Assert.Equal(original.ToPlainText(), Plain(vm));
        Assert.False(vm.CanUndo);
        Assert.False(vm.IsDirty);

        vm.Redo();
        Assert.Equal("Typed", Plain(vm));
        vm.Redo();
        vm.Redo();
        vm.Redo();
        Assert.Equal(new RectRelative(0.1, 0.1, 0.5, 0.5), vm.CurrentSlide.TextBoxes[0].Geometry);
        Assert.False(vm.CanRedo);
        Assert.Equal(8, reloads.Count); // each undo and redo reloads the editor
    });

    [Fact]
    public void SAFE_003_undo_goes_back_to_the_slide_and_box_that_changed() => Run(vm =>
    {
        vm.SetText(Text("Changed"), 7, 7);
        vm.SlideIndex = 2;

        vm.Undo();

        Assert.Equal(0, vm.SlideIndex);
        Assert.NotEqual("Changed", Plain(vm));
    });

    [Fact]
    public void SAFE_001_closing_with_changes_asks_save_discard_or_cancel() => Run(vm =>
    {
        Assert.True(vm.ConfirmClose()); // clean: no question
        Assert.Empty(prompts.Asked);

        vm.SetText(Text("Changed"), 0, 0);
        prompts.Close.Enqueue(CloseChoice.Cancel);
        Assert.False(vm.ConfirmClose());
        Assert.True(vm.IsDirty);

        prompts.Close.Enqueue(CloseChoice.Save);
        Assert.True(vm.ConfirmClose());
        Assert.Equal("Changed", OnDisk().Slides[0].TextBoxes[0].Content.ToPlainText());
    });

    [Fact]
    public void SAFE_001_discarding_on_close_removes_the_draft_and_leaves_the_file() => Run(vm =>
    {
        vm.SetText(Text("Changed"), 0, 0);
        vm.Deactivated(); // autosave on losing focus
        Assert.NotNull(drafts.Load(DraftKind.Show, SongId.Value));

        prompts.Close.Enqueue(CloseChoice.Discard);
        Assert.True(vm.ConfirmClose());

        Assert.Null(drafts.Load(DraftKind.Show, SongId.Value));
        Assert.NotEqual("Changed", OnDisk().Slides[0].TextBoxes[0].Content.ToPlainText());
    });

    [Fact]
    public void SAFE_002_the_tick_autosaves_after_30_seconds() => Run(vm =>
    {
        vm.SetText(Text("Changed"), 0, 0);
        vm.Tick();
        Assert.Null(drafts.Load(DraftKind.Show, SongId.Value));

        clock.Now += TimeSpan.FromSeconds(30);
        vm.Tick();
        Assert.NotNull(drafts.Load(DraftKind.Show, SongId.Value));
    });

    [Fact]
    public void SAFE_001_opening_a_show_with_a_draft_offers_to_restore_it() => Sta.Run(() =>
    {
        var first = ShowEditSession.Open(library, drafts, SongId, clock, null, out _)!;
        first.Change(first.Draft with { Title = "Unsaved title" });
        first.AutosaveNow();

        prompts.Drafts.Enqueue(true);
        var vm = new ShowEditorViewModel(ShowEditSession.Open(library, drafts, SongId, clock, null, out _)!, LoadedLibrary.Load(library), prompts);

        Assert.Equal("Unsaved title", vm.Show.Title);
        Assert.True(vm.IsDirty);
        Assert.Contains(vm.Notices, n => n.Contains("draft", StringComparison.OrdinalIgnoreCase));
        vm.Undo();
        Assert.Equal("Unsaved title", vm.Show.Title); // restoring isn't an undo step
    });

    [Fact]
    public void SAFE_001_declining_the_draft_discards_it() => Sta.Run(() =>
    {
        var first = ShowEditSession.Open(library, drafts, SongId, clock, null, out _)!;
        first.Change(first.Draft with { Title = "Unsaved title" });
        first.AutosaveNow();

        prompts.Drafts.Enqueue(false);
        var vm = new ShowEditorViewModel(ShowEditSession.Open(library, drafts, SongId, clock, null, out _)!, LoadedLibrary.Load(library), prompts);

        Assert.Equal("Amazing Grace", vm.Show.Title);
        Assert.Null(drafts.Load(DraftKind.Show, SongId.Value));
    });

    [Fact]
    public void LIB_007_a_library_change_to_the_open_show_shows_a_notice_and_leaves_the_draft_alone() => Run(vm =>
    {
        vm.SetText(Text("Mine"), 0, 0);
        var other = OnDisk();
        SaveToLibrary(other with { Title = "Changed elsewhere" });

        vm.OnLibraryChanged(new LibraryChanges(new HashSet<Id<Service>>(), new HashSet<Id<Show>> { SongId }, false, false, false));

        Assert.Contains(vm.Notices, n => n.Contains("changed elsewhere", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Mine", Plain(vm));
        Assert.Equal("Amazing Grace", vm.Show.Title);
    });

    [Fact]
    public void Decision_16_our_own_save_of_the_open_show_is_not_reported_as_changed_elsewhere() => Run(vm =>
    {
        vm.SetText(Text("Mine"), 0, 0);

        vm.OnLibraryChanged(LibraryChanges.Own([SongId]));

        Assert.DoesNotContain(vm.Notices, n => n.Contains("changed elsewhere", StringComparison.OrdinalIgnoreCase));
    });

    [Fact]
    public void LIB_006_save_after_a_change_elsewhere_offers_reload_or_save_as_copy() => Run(vm =>
    {
        vm.SetText(Text("Mine"), 0, 0);
        SaveToLibrary(OnDisk() with { Title = "Theirs" });

        prompts.Conflicts.Enqueue(ConflictChoice.Cancel);
        Assert.False(vm.Save());
        Assert.True(vm.IsDirty);

        prompts.Conflicts.Enqueue(ConflictChoice.SaveAsCopy);
        Assert.True(vm.Save());
        Assert.Equal("Amazing Grace (copy)", vm.Show.Title);
        Assert.NotEqual(SongId, vm.Show.Id);
        Assert.False(vm.CanUndo);
        Assert.Equal("Theirs", OnDisk().Title);
    });

    [Fact]
    public void LIB_006_reload_after_a_change_elsewhere_takes_the_disk_version() => Run(vm =>
    {
        vm.SetText(Text("Mine"), 0, 0);
        SaveToLibrary(OnDisk() with { Title = "Theirs" });

        prompts.Conflicts.Enqueue(ConflictChoice.Reload);
        Assert.False(vm.Save());

        Assert.Equal("Theirs", vm.Show.Title);
        Assert.False(vm.IsDirty);
        Assert.False(vm.CanUndo);
    });

    // ---- Slide background (C3.1 decision 13, SLD-006) ----

    [Fact]
    public void SLD_006_a_slide_starts_on_its_template_background() => Run(vm =>
    {
        Assert.False(vm.HasSlideBackground);
        Assert.Equal("Template (Hymns)", vm.SlideBackgroundDescription);
        Assert.False(vm.ClearSlideBackgroundCommand.CanExecute(null));
    });

    [Fact]
    public void SLD_006_a_color_override_changes_the_slide_and_the_canvas_in_one_undo_step() => Run(vm =>
    {
        vm.SlideIndex = 1;

        vm.SetSlideBackgroundColor("#c5221f");

        var expected = new Background { Kind = MediaKind.SolidColor, ColorHex = "#C5221F" };
        Assert.Equal(expected, vm.CurrentSlide.BackgroundOverride);
        Assert.Equal(expected, vm.CanvasModel.Background);
        Assert.Null(vm.Show.Slides[0].BackgroundOverride);
        Assert.Equal("Color #C5221F", vm.SlideBackgroundDescription);
        Assert.Equal("#C5221F", vm.SlideBackgroundColor);
        Assert.True(vm.ClearSlideBackgroundCommand.CanExecute(null));

        vm.Undo();
        Assert.Null(vm.CurrentSlide.BackgroundOverride);
        vm.Redo();
        Assert.Equal(expected, vm.CurrentSlide.BackgroundOverride);
    });

    [Fact]
    public void SLD_006_template_clears_the_override() => Run(vm =>
    {
        vm.SetSlideBackgroundColor("#C5221F");

        vm.ClearSlideBackgroundCommand.Execute(null);

        Assert.Null(vm.CurrentSlide.BackgroundOverride);
        Assert.Equal(vm.CanvasModel.Background, LoadedLibrary.Load(library).Templates.Single(t => t.Name == "Hymns").Background);
    });

    [Fact]
    public void SLD_006_LIB_003_an_image_override_is_copied_into_the_library_when_chosen() => Run(vm =>
    {
        prompts.Images.Enqueue(ImageOutsideTheLibrary("rays.png"));

        vm.ChooseSlideBackgroundImage();

        var background = vm.CurrentSlide.BackgroundOverride!;
        Assert.Equal(MediaKind.Image, background.Kind);
        Assert.Equal("media/images/rays.png", background.MediaPath?.Value);
        Assert.True(File.Exists(background.MediaPath!.Value.ResolveUnder(library.Layout.Root)));
        Assert.True(vm.SlideBackgroundIsImage);
        Assert.Equal("Image rays.png", vm.SlideBackgroundDescription);

        vm.SlideBackgroundFit = BackgroundFit.Stretch;
        Assert.Equal(BackgroundFit.Stretch, vm.CurrentSlide.BackgroundOverride!.Fit);
        Assert.True(vm.Save());
        Assert.Equal(vm.CurrentSlide.BackgroundOverride, OnDisk().Slides[0].BackgroundOverride);
    });

    [Fact]
    public void SLD_006_cancelling_the_image_choice_changes_nothing() => Run(vm =>
    {
        prompts.Images.Enqueue(null);

        vm.ChooseSlideBackgroundImage();

        Assert.Null(vm.CurrentSlide.BackgroundOverride);
        Assert.False(vm.IsDirty);
    });

    [Fact]
    public void SLD_006_an_image_that_cant_be_copied_shows_the_reason() => Run(vm =>
    {
        prompts.Images.Enqueue(Path.Combine(root, "missing.png"));

        vm.ChooseSlideBackgroundImage();

        Assert.Single(prompts.Errors);
        Assert.Null(vm.CurrentSlide.BackgroundOverride);
    });
}
