using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.App.Tests.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Services;

/// <summary>
/// Editing slides from a Service (C2.5c decisions 10-14): copy editors on the Service draft, the Song prompt, Revert.
/// Sample Service items: 0 Welcome (Presentation), 1 Amazing Grace (Song, Verse 3 skipped), 6 a Welcome copy.
/// </summary>
public sealed class ServiceSlideEditingTests : IDisposable
{
    private const int Welcome = 1;
    private const int AmazingGrace = 2;
    private const int MorningLight = 3;
    private const int WelcomeCopy = 7;

    private readonly ServicesHarness h = new();

    public void Dispose() => h.Dispose();

    private static RichText Text(string text) => new() { Paragraphs = [new Paragraph { Inlines = [new TextRun { Text = text }] }] };

    private static string FirstText(Show show) =>
        string.Concat(show.Slides[0].TextBoxes[0].Content.Paragraphs[0].Inlines.OfType<TextRun>().Select(r => r.Text));

    private static ServiceShowCopyTarget Target(ShowEditorViewModel copy) => (ServiceShowCopyTarget)copy.Target;

    private string CatalogFile(string title) => VersionedFile.Serialize(h.Library.Shows.Load(h.ShowTitled(title).Id)!.Result.Value!);

    [Fact]
    public void AS_06_SVC_022_SVC_023_editing_a_presentation_slide_forks_it_for_this_service_only()
    {
        var catalogBefore = CatalogFile("Welcome");
        var next = Assert.IsType<ServiceResult.Done>(h.Operations.Duplicate(SampleLibrary.ServiceId, "Sunday Service", new DateOnly(2026, 12, 13))).ServiceId!.Value;
        var vm = h.Edit();
        var itemId = vm.Service.Items[Welcome].Id;

        var copy = h.EditCopy(vm, Welcome);
        Assert.Empty(h.Prompts.Asked); // a Presentation forks without asking
        copy.SetText(Text("Welcome, friends"), 16, 16);

        var forked = Assert.IsType<ShowCopyItem>(vm.Service.Items[Welcome]);
        Assert.Equal(itemId, forked.Id);
        Assert.Equal(h.ShowTitled("Welcome").Id, forked.OriginShowId);
        Assert.Equal("Welcome, friends", FirstText(forked.LocalShow));
        Assert.Equal(ServiceItemRow.ModifiedNote, vm.Items[Welcome].CopyNote);
        Assert.True(vm.IsDirty);
        Assert.True(vm.Save());

        Assert.IsType<ShowCopyItem>(h.OnDisk(SampleLibrary.ServiceId).Items[Welcome]);
        Assert.Equal(catalogBefore, CatalogFile("Welcome"));
        Assert.IsType<ShowReferenceItem>(h.OnDisk(next).Items[Welcome]);
    }

    [Fact]
    public void SVC_022_the_copy_editors_title_names_the_screen_the_show_and_the_service()
    {
        var vm = h.Edit();
        var copy = h.EditCopy(vm, Welcome);
        Assert.Equal("Show Editor: Welcome (Sunday Service, 6 Dec)", copy.Title);

        copy.SetText(Text("Welcome, friends"), 16, 16);

        Assert.Equal("Show Editor: Welcome (Sunday Service, 6 Dec) ●", copy.Title);
    }

    [Fact]
    public void SVC_022_opening_a_presentation_copy_editor_and_closing_it_without_a_change_leaves_the_reference()
    {
        var vm = h.Edit();
        var copy = h.EditCopy(vm, Welcome);
        Assert.Equal(h.ShowTitled("Welcome").Id, copy.ShowId);

        Target(copy).Close();

        Assert.IsType<ShowReferenceItem>(vm.Service.Items[Welcome]);
        Assert.False(vm.IsDirty);
        Assert.False(vm.CanUndo);
    }

    [Fact]
    public void SVC_022_Q_002_a_song_asks_and_catalog_opens_the_catalog_song_with_the_service_unchanged()
    {
        var vm = h.Edit();
        vm.ItemIndex = AmazingGrace;
        h.Prompts.SongEdits.Enqueue(SongEditChoice.Catalog);

        var opening = Assert.IsType<SlideEditOpening.CatalogShow>(vm.EditSlides(2));

        Assert.Equal(["song"], h.Prompts.Asked);
        Assert.Equal(SampleLibrary.AmazingGraceId, opening.ShowId);
        Assert.Equal(2, opening.SlideIndex);
        Assert.IsType<ShowReferenceItem>(vm.Service.Items[AmazingGrace]);
        Assert.False(vm.IsDirty);
        Assert.Equal("Ctrl+Z", vm.UndoToolTip); // no copy editor open
    }

    [Fact]
    public void SVC_022_Q_002_a_song_cancelled_opens_nothing()
    {
        var vm = h.Edit();
        vm.ItemIndex = AmazingGrace;
        h.Prompts.SongEdits.Enqueue(SongEditChoice.Cancel);

        Assert.Null(vm.EditSlides());
        Assert.True(vm.CanRemove);
        Assert.False(vm.IsDirty);
    }

    [Fact]
    public void SVC_022_LIVE_040_a_song_copied_forks_keeping_the_item_id_skips_and_slide_ids()
    {
        var vm = h.Edit();
        var reference = Assert.IsType<ShowReferenceItem>(vm.Service.Items[AmazingGrace]);
        var catalog = h.ShowTitled("Amazing Grace");
        var catalogBefore = CatalogFile("Amazing Grace");
        h.Prompts.SongEdits.Enqueue(SongEditChoice.Copy);

        var copy = h.EditCopy(vm, AmazingGrace, slideIndex: 1);
        Assert.Equal(1, copy.SlideIndex); // opened at the slide double-clicked
        Assert.IsType<ShowReferenceItem>(vm.Service.Items[AmazingGrace]); // not forked until a change
        copy.SetText(Text("Changed for this Service"), 3, 3);

        var forked = Assert.IsType<ShowCopyItem>(vm.Service.Items[AmazingGrace]);
        Assert.Equal(reference.Id, forked.Id);
        Assert.Equal(reference.SkippedSlideIds.ToArray(), forked.SkippedSlideIds.ToArray());
        Assert.Equal(catalog.Slides.Select(s => s.Id), forked.LocalShow.Slides.Select(s => s.Id));
        Assert.NotEqual(catalog.Id, forked.LocalShow.Id);
        Assert.Equal(forked.LocalShow.Id, copy.ShowId);
        Assert.Equal(catalogBefore, CatalogFile("Amazing Grace")); // the catalog is untouched
    }

    [Fact]
    public void SVC_024_revert_restores_the_reference_and_drops_skips_of_slides_not_in_the_catalog()
    {
        var vm = h.Edit();
        var copy = h.EditCopy(vm, WelcomeCopy);
        copy.AddSlide();
        Target(copy).Close();
        vm.SetSkipped(0, true);
        vm.SetSkipped(1, true);
        var copyItem = Assert.IsType<ShowCopyItem>(vm.Service.Items[WelcomeCopy]);
        Assert.Equal(2, copyItem.SkippedSlideIds.Length);
        Assert.True(vm.IsCopy);
        Assert.True(vm.CanRevert);

        h.Prompts.Confirms.Enqueue(false);
        vm.RevertToCatalog();
        Assert.IsType<ShowCopyItem>(vm.Service.Items[WelcomeCopy]);

        h.Prompts.Confirms.Enqueue(true);
        vm.RevertToCatalog();
        var reverted = Assert.IsType<ShowReferenceItem>(vm.Service.Items[WelcomeCopy]);
        Assert.Equal(copyItem.Id, reverted.Id);
        Assert.Equal(h.ShowTitled("Welcome").Id, reverted.ShowId);
        Assert.Equal(new[] { copyItem.LocalShow.Slides[0].Id }, reverted.SkippedSlideIds.ToArray());
        Assert.Null(vm.Items[WelcomeCopy].CopyNote);
        Assert.False(vm.IsCopy);
    }

    [Fact]
    public void SVC_024_revert_is_disabled_when_the_catalog_show_was_deleted()
    {
        var service = h.OnDisk(SampleLibrary.ServiceId);
        var copyItem = (ShowCopyItem)service.Items[WelcomeCopy];
        var orphaned = service with { Items = service.Items.SetItem(WelcomeCopy, copyItem with { OriginShowId = Id<Show>.New() }) };
        var vm = h.Edit();
        h.ChangedElsewhere(orphaned); // a clean editor reloads

        vm.ItemIndex = WelcomeCopy;

        Assert.True(vm.IsCopy);
        Assert.False(vm.CanRevert);
        Assert.Equal(ServiceEditorViewModel.OriginDeletedReason, vm.RevertToolTip);
        vm.RevertToCatalog();
        Assert.IsType<ShowCopyItem>(vm.Service.Items[WelcomeCopy]);
    }

    [Fact]
    public void SVC_024_revert_says_a_show_made_for_this_service_has_no_catalog_version()
    {
        var vm = h.Edit();
        vm.ItemIndex = Welcome;
        vm.NewShowForService();

        Assert.True(vm.IsCopy);
        Assert.False(vm.CanRevert);
        Assert.Equal(ServiceEditorViewModel.NoOriginReason, vm.RevertToolTip);
    }

    [Fact]
    public void SVC_022_SAFE_003_while_a_copy_editor_is_open_undo_is_off_and_its_item_cannot_be_removed()
    {
        var vm = h.Edit();
        vm.ItemIndex = MorningLight;
        vm.MoveItemDown(); // something to undo
        vm.ItemIndex = Welcome;
        var copy = h.EditCopy(vm, Welcome);
        copy.SetText(Text("Hello"), 5, 5);

        Assert.False(vm.CanUndo);
        Assert.Equal(ServiceEditorViewModel.CopyOpenReason, vm.UndoToolTip);
        vm.Undo();
        Assert.IsType<ShowCopyItem>(vm.Service.Items[Welcome]);
        Assert.False(vm.CanRemove);
        vm.RemoveItem();
        Assert.Equal(12, vm.Service.Items.Length);
        Assert.False(vm.CanRevert);
        Assert.Equal(ServiceEditorViewModel.CopyOpenReason, vm.RevertToolTip);

        vm.ItemIndex = AmazingGrace;
        Assert.True(vm.CanRemove); // other items still can
        Assert.True(vm.CanReset);

        Target(copy).Close();
        Assert.True(vm.CanUndo);
        vm.ItemIndex = Welcome;
        vm.Undo(); // the copy editor's changes are one step
        Assert.IsType<ShowReferenceItem>(vm.Service.Items[Welcome]);
    }

    [Fact]
    public void SVC_022_a_copy_editors_save_saves_the_whole_service_and_closing_it_never_prompts()
    {
        var vm = h.Edit();
        vm.Name = "Renamed Service";
        var copy = h.EditCopy(vm, Welcome);
        Assert.Equal("Show Editor: Welcome (Renamed Service, 6 Dec) ●", copy.Title);
        Assert.Contains("whole Service", copy.SaveToolTip);

        copy.SetText(Text("Hi"), 2, 2);
        Assert.True(copy.Save());

        var saved = h.OnDisk(SampleLibrary.ServiceId);
        Assert.Equal("Renamed Service", saved.Name);
        Assert.Equal("Hi", FirstText(Assert.IsType<ShowCopyItem>(saved.Items[Welcome]).LocalShow));
        Assert.False(vm.IsDirty);
        Assert.Equal("Show Editor: Welcome (Renamed Service, 6 Dec)", copy.Title);

        copy.SetText(Text("Hi again"), 8, 8);
        Assert.True(copy.ConfirmClose());
        Assert.Empty(h.Prompts.Asked);
    }

    [Fact]
    public void SVC_027_a_copy_editor_shows_no_Skipped_marks()
    {
        Assert.Contains(h.ShowTitled("Amazing Grace").Slides, s => s.SkippedByDefault); // Verse 3 in the catalog
        var vm = h.Edit();
        h.Prompts.SongEdits.Enqueue(SongEditChoice.Copy);

        var copy = h.EditCopy(vm, AmazingGrace);

        Assert.False(copy.ShowsSkipMarks);
        Assert.All(copy.Slides, row => Assert.False(row.IsSkipped));
    }

    [Fact]
    public void SVC_027_SetSkipped_in_a_copy_editor_changes_nothing()
    {
        var vm = h.Edit();
        var copy = h.EditCopy(vm, WelcomeCopy);
        var before = vm.Service;

        copy.SetSkipped(0, true);

        Assert.Same(before, vm.Service);
        Assert.False(vm.IsDirty);
        Assert.False(copy.CanUndo);
        Assert.False(copy.Show.Slides[0].SkippedByDefault);
    }

    [Fact]
    public void SAFE_001_a_copy_editor_Save_asks_over_the_copy_editor()
    {
        var vm = h.Edit();
        var copyPrompts = new FakePrompts();
        var copy = h.EditCopy(vm, Welcome, prompts: copyPrompts);
        copy.SetText(Text("Mine"), 4, 4);
        h.ChangedElsewhere(h.OnDisk(SampleLibrary.ServiceId) with { Name = "Theirs" });

        copyPrompts.Conflicts.Enqueue(ConflictChoice.Cancel);
        Assert.False(copy.Save());
        Assert.Equal(["conflict"], copyPrompts.Asked);
        Assert.Empty(h.Prompts.Asked);

        vm.Name = " ";
        Assert.False(copy.Save());
        Assert.Equal([ServiceEditorViewModel.EmptyNameReason], copyPrompts.Errors);
        Assert.Empty(h.Prompts.Errors);
    }

    [Fact]
    public void SAFE_001_closing_the_service_editor_closes_its_copy_editors_first_keeping_their_last_typing()
    {
        var vm = h.Edit();
        var copy = h.EditCopy(vm, Welcome);
        var target = Target(copy);
        target.Ended += () => copy.SetText(Text("Typed just before closing"), 25, 25); // the window flushes its typing pause

        h.Prompts.Close.Enqueue(CloseChoice.Save);
        Assert.True(vm.ConfirmClose());

        var saved = Assert.IsType<ShowCopyItem>(h.OnDisk(SampleLibrary.ServiceId).Items[Welcome]);
        Assert.Equal("Typed just before closing", FirstText(saved.LocalShow));
        Assert.Equal("Ctrl+Z", vm.UndoToolTip);
    }

    [Fact]
    public void LIB_007_a_reload_from_elsewhere_closes_the_copy_editors_and_drops_their_typing()
    {
        var vm = h.Edit();
        var copy = h.EditCopy(vm, Welcome);
        var ended = 0;
        Target(copy).Ended += () =>
        {
            ended++;
            copy.SetText(Text("Too late"), 8, 8);
        };

        h.ChangedElsewhere(h.OnDisk(SampleLibrary.ServiceId) with { Name = "From elsewhere" });

        Assert.Equal(1, ended);
        Assert.Equal("From elsewhere", vm.Name);
        Assert.IsType<ShowReferenceItem>(vm.Service.Items[Welcome]);
        Assert.False(vm.IsDirty);
        Assert.Equal("Ctrl+Z", vm.UndoToolTip);
    }
}
