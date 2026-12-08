using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Services;

/// <summary>
/// The Service editor (C2.5b decisions 6-9, 15) on the sample Service: 1 Welcome, 2 Amazing Grace (Verse 3 skipped),
/// 3 Morning Light (Tag skipped), 4 a Placeholder, 5 a missing Show, 6 River of Grace (cued), 7 a Welcome copy,
/// 8 the Scripture reading, 9 the Catechism, 10 Doxology, 11 Benediction (0 is the countdown).
/// </summary>
public sealed class ServiceEditorViewModelTests : IDisposable
{
    private const int AmazingGrace = 2;
    private const int Placeholder = 4;
    private const int Missing = 5;
    private const int RiverOfGrace = 6;
    private const int WelcomeCopy = 7;

    private readonly ServicesHarness h = new();

    public void Dispose() => h.Dispose();

    private static List<Id<ServiceItem>> Ids(ServiceEditorViewModel vm) => [.. vm.Service.Items.Select(i => i.Id)];

    private static ShowItem Item(ServiceEditorViewModel vm, int index) => (ShowItem)vm.Service.Items[index];

    // ---- Items (decision 7) ----

    [Fact]
    public void SVC_020_SVC_027_add_inserts_a_reference_after_the_selection_with_the_catalog_skipped_marks()
    {
        var vm = h.Edit();
        vm.ItemIndex = 1; // Welcome
        vm.Search.Text = "amazing";

        vm.AddSelectedShow();

        var song = h.ShowTitled("Amazing Grace");
        var added = Assert.IsType<ShowReferenceItem>(vm.Service.Items[2]);
        Assert.Equal(song.Id, added.ShowId);
        Assert.Equal(SkipRules.DefaultsFor(song).ToArray(), added.SkippedSlideIds.ToArray());
        Assert.Equal(13, vm.Items.Count);
        Assert.Equal(2, vm.ItemIndex);
        Assert.Equal("Amazing Grace", vm.Items[2].Title);
        Assert.Equal("1 skipped", vm.Items[2].SkippedNote);
        Assert.NotEqual(vm.Service.Items[3].Id, added.Id); // the same Show may be added twice
        Assert.True(vm.IsDirty);
    }

    [Fact]
    public void CAT_006_the_search_rows_carry_the_slide_count_and_marks()
    {
        var vm = h.Edit();

        var river = vm.Search.Results.Single(r => r.Title == "River of Grace");
        Assert.Equal("3 slides", river.SlidesText);
        Assert.Equal("♪", river.Marks);
        var countdown = vm.Search.Results.Single(r => r.Title == "Service countdown");
        Assert.Equal("3 slides", countdown.SlidesText);
        Assert.Equal("⚡", countdown.Marks);
    }

    [Fact]
    public void SVC_002_add_to_an_empty_service_puts_it_first_and_selects_it()
    {
        h.Operations.Create("Evening", new DateOnly(2026, 12, 6));
        var vm = h.Edit(h.Loaded.Services.Single(s => s.Name == "Evening").Id);
        Assert.Equal(-1, vm.ItemIndex);
        Assert.False(vm.HasSelection);
        Assert.Empty(vm.Slides);

        vm.AddShow(h.ShowTitled("Doxology").Id);
        vm.AddShow(h.ShowTitled("Benediction").Id);

        Assert.Equal(["Doxology", "Benediction"], vm.Items.Select(i => i.Title));
        Assert.Equal(1, vm.ItemIndex);
    }

    [Fact]
    public void SVC_002_SAFE_003_remove_move_and_drop_are_one_undo_step_each()
    {
        var vm = h.Edit();
        var start = Ids(vm);

        vm.ItemIndex = 0;
        vm.MoveItemDown();
        Assert.Equal([start[1], start[0], .. start[2..]], Ids(vm));
        Assert.Equal(1, vm.ItemIndex);

        vm.DropItem(from: 1, gap: 12); // to the end
        Assert.Equal(start[0], Ids(vm)[^1]);
        Assert.Equal(11, vm.ItemIndex);

        vm.RemoveItem();
        Assert.Equal(11, vm.Service.Items.Length);
        Assert.Equal(10, vm.ItemIndex); // the new last
        Assert.DoesNotContain(start[0], Ids(vm));

        vm.Undo();
        Assert.Equal(start[0], Ids(vm)[^1]);
        vm.Undo();
        Assert.Equal([start[1], start[0], .. start[2..]], Ids(vm));
        vm.Undo();
        Assert.Equal(start, Ids(vm));
        Assert.Equal(0, vm.ItemIndex);
        Assert.False(vm.CanUndo);
        Assert.False(vm.IsDirty);

        vm.Redo();
        Assert.Equal([start[1], start[0], .. start[2..]], Ids(vm));
    }

    [Fact]
    public void SVC_002_moving_past_either_end_changes_nothing()
    {
        var vm = h.Edit();
        vm.ItemIndex = 0;
        vm.MoveItemUp();
        vm.ItemIndex = 11;
        vm.MoveItemDown();
        vm.DropItem(from: 11, gap: 12);

        Assert.False(vm.CanUndo);
        Assert.False(vm.IsDirty);
    }

    [Fact]
    public void SVC_002_placeholders_and_missing_shows_move_and_remove_but_have_no_slides()
    {
        var vm = h.Edit();
        vm.ItemIndex = Placeholder;
        Assert.Empty(vm.Slides);
        Assert.False(vm.CanSkip);
        Assert.False(vm.CanReset);

        vm.MoveItemDown();
        Assert.IsType<PlaceholderItem>(vm.Service.Items[Missing]);
        vm.RemoveItem();
        Assert.Equal(11, vm.Service.Items.Length);
    }

    // ---- Missing show (decision 9) ----

    [Fact]
    public void SVC_026_a_missing_show_reads_missing_show_and_can_be_removed_and_saved()
    {
        var vm = h.Edit();
        var row = vm.Items[Missing];
        Assert.Equal(SampleLibrary.MissingShowTitle, row.Title);
        Assert.Equal("Missing show", row.Status);

        vm.ItemIndex = Missing;
        Assert.Empty(vm.Slides);
        Assert.False(vm.CanReset);
        vm.RemoveItem();
        Assert.True(vm.Save());

        Assert.Equal(11, h.OnDisk(SampleLibrary.ServiceId).Items.Length);
    }

    [Fact]
    public void SVC_026_a_missing_Show_row_shows_its_kept_title()
    {
        var vm = h.Edit();

        Assert.Equal((SampleLibrary.MissingShowTitle, "", "Missing show"), (vm.Items[Missing].Title, vm.Items[Missing].Kind, vm.Items[Missing].Status));
        Assert.True(vm.Save());
        Assert.Equal(SampleLibrary.MissingShowTitle, ((ShowReferenceItem)h.OnDisk(SampleLibrary.ServiceId).Items[Missing]).ShowTitle);
    }

    [Fact]
    public void SVC_026_an_old_entry_with_no_title_says_Unknown_Show()
    {
        var vm = h.Edit();
        var untitled = (ShowReferenceItem)vm.Service.Items[Missing] with { ShowTitle = null };
        h.ChangedElsewhere(h.OnDisk(SampleLibrary.ServiceId) with { Items = h.OnDisk(SampleLibrary.ServiceId).Items.SetItem(Missing, untitled) });

        Assert.Equal((ServiceItemRow.UnknownShow, "Missing show"), (vm.Items[Missing].Title, vm.Items[Missing].Status));
    }

    [Fact]
    public void SVC_026_the_entry_becomes_the_Show_when_its_file_arrives()
    {
        var vm = h.Edit();
        var missingId = ((ShowReferenceItem)vm.Service.Items[Missing]).ShowId;
        var arrived = h.ShowTitled("Amazing Grace") with { Id = missingId, Title = "How Great Thou Art" };

        Assert.True(h.Library.Shows.Save(arrived, null).Succeeded);
        h.Loaded.Put(arrived);
        vm.OnLibraryChanged(new LibraryChanges(new HashSet<Id<Service>>(), new HashSet<Id<Show>> { missingId }, false, false, false));

        Assert.Equal(("How Great Thou Art", "Song", null), (vm.Items[Missing].Title, vm.Items[Missing].Kind, vm.Items[Missing].Status));
        vm.ItemIndex = Missing;
        Assert.NotEmpty(vm.Slides);
    }

    // ---- Slide title colors (C10.2 decision 6, SHOW-009) ----

    [Fact]
    public void SHOW_009_Service_Editor_rows_show_the_title_color()
    {
        var vm = h.Edit();
        vm.ItemIndex = AmazingGrace + 1; // Morning Light: Verse 1, Chorus (chosen pink), Verse 2, Tag

        Assert.Equal(["Verse 1", "Chorus", "Verse 2", "Tag"], vm.Slides.Select(s => s.Label));
        Assert.Equal(
            [SlideTitleColors.Blue.Hex, SlideTitleColors.Pink.Hex, SlideTitleColors.Blue.Hex, SlideTitleColors.Green.Hex],
            vm.Slides.Select(s => s.TitleColor));
    }

    // ---- Skipping (decision 8) ----

    [Fact]
    public void SVC_021_skip_and_include_any_slide_leave_the_catalog_show_untouched()
    {
        var vm = h.Edit();
        var song = h.ShowTitled("Amazing Grace");
        vm.ItemIndex = AmazingGrace;
        Assert.Equal(["Verse 1", "Verse 2", "Verse 3", "Verse 4"], vm.Slides.Select(s => s.Label));
        Assert.True(vm.Slides[2].IsSkipped); // the catalog marks Verse 3 Skipped

        vm.SetSkipped(2, false); // Include a catalog-Skipped slide
        vm.SetSkipped(0, true);

        Assert.Equal([song.Slides[0].Id], Item(vm, AmazingGrace).SkippedSlideIds.ToArray());
        Assert.True(vm.Slides[0].IsSkipped);
        Assert.False(vm.Slides[2].IsSkipped);
        Assert.True(vm.Save());
        Assert.Equal([song.Slides[0].Id], ((ShowItem)h.OnDisk(SampleLibrary.ServiceId).Items[AmazingGrace]).SkippedSlideIds.ToArray());
        Assert.True(h.Library.Shows.Load(song.Id)!.Result.Value!.Slides[2].SkippedByDefault);

        vm.Undo();
        vm.Undo();
        Assert.Equal([song.Slides[2].Id], Item(vm, AmazingGrace).SkippedSlideIds.ToArray());
    }

    [Fact]
    public void SVC_025_skip_and_include_are_disabled_with_the_reason_for_a_song_with_audio_cues()
    {
        var vm = h.Edit();
        vm.ItemIndex = RiverOfGrace;

        Assert.False(vm.CanSkip);
        Assert.Equal(SkipRules.CuedAudioReason, vm.SkipToolTip);
        vm.SetSkipped(0, true);

        Assert.Equal([SkipRules.CuedAudioReason], h.Prompts.Errors);
        Assert.False(vm.IsDirty);

        vm.ItemIndex = AmazingGrace;
        Assert.True(vm.CanSkip);
        Assert.Null(vm.SkipToolTip);
    }

    [Fact]
    public void SVC_028_reset_to_catalog_defaults_takes_the_current_catalog_marks_for_references_only()
    {
        var vm = h.Edit();
        var song = h.ShowTitled("Amazing Grace");
        vm.ItemIndex = AmazingGrace;
        vm.SetSkipped(2, false);
        vm.SetSkipped(3, true);
        Assert.True(vm.CanReset);

        vm.ResetToCatalog();

        Assert.Equal(SkipRules.DefaultsFor(song).ToArray(), Item(vm, AmazingGrace).SkippedSlideIds.ToArray());
        vm.ItemIndex = WelcomeCopy;
        Assert.False(vm.CanReset);
        Assert.Equal(ServiceItemRow.ModifiedNote, vm.Items[WelcomeCopy].CopyNote);
    }

    // ---- Name, date, Save and close (decisions 6, 15) ----

    [Fact]
    public void SVC_003_name_and_date_changes_are_undo_steps_and_save()
    {
        var vm = h.Edit();

        vm.Name = "Carol Service";
        vm.PickerDate = new DateTime(2026, 12, 20);

        Assert.Equal("Service Editor: Carol Service, 20 Dec 2026 ●", vm.Title); // C5.2f
        Assert.True(vm.Save());
        var saved = h.OnDisk(SampleLibrary.ServiceId);
        Assert.Equal(("Carol Service", new DateOnly(2026, 12, 20)), (saved.Name, saved.Date));
        Assert.Equal("Carol Service", h.Loaded.FindService(SampleLibrary.ServiceId)!.Name);
        Assert.Equal("Service Editor: Carol Service, 20 Dec 2026", vm.Title);

        vm.Undo();
        Assert.Equal(new DateOnly(2026, 12, 6), vm.Date);
        vm.Undo();
        Assert.Equal("Sunday Service", vm.Name);
    }

    [Fact]
    public void SVC_003_an_empty_name_stops_save_with_the_reason()
    {
        var vm = h.Edit();
        vm.Name = " ";

        Assert.False(vm.Save());

        Assert.Equal([ServiceEditorViewModel.EmptyNameReason], h.Prompts.Errors);
        Assert.Equal("Sunday Service", h.OnDisk(SampleLibrary.ServiceId).Name);
    }

    [Fact]
    public void SAFE_001_closing_with_changes_asks_save_discard_or_cancel()
    {
        var vm = h.Edit();
        Assert.True(vm.ConfirmClose()); // no changes: no question
        Assert.Empty(h.Prompts.Asked);

        vm.ItemIndex = 0;
        vm.RemoveItem();
        vm.Deactivated(); // autosaves the draft
        Assert.NotNull(h.Drafts.Load(DraftKind.Service, SampleLibrary.ServiceId.Value));

        h.Prompts.Close.Enqueue(CloseChoice.Cancel);
        Assert.False(vm.ConfirmClose());

        h.Prompts.Close.Enqueue(CloseChoice.Discard);
        Assert.True(vm.ConfirmClose());
        Assert.Null(h.Drafts.Load(DraftKind.Service, SampleLibrary.ServiceId.Value));
        Assert.Equal(12, h.OnDisk(SampleLibrary.ServiceId).Items.Length);

        h.Prompts.Close.Enqueue(CloseChoice.Save);
        Assert.True(vm.ConfirmClose());
        Assert.Equal(11, h.OnDisk(SampleLibrary.ServiceId).Items.Length);
    }

    [Fact]
    public void SAFE_001_a_draft_found_on_opening_is_offered_and_restored()
    {
        var first = h.Edit();
        first.Name = "Draft name";
        first.Deactivated();

        h.Prompts.Drafts.Enqueue(true);
        var vm = h.Edit();

        Assert.Equal("Draft name", vm.Name);
        Assert.True(vm.IsDirty);
        Assert.Equal(["Unsaved changes were restored from a draft."], vm.Notices);
    }

    [Fact]
    public void LIB_007_a_change_from_elsewhere_reloads_a_clean_editor_and_is_noted_in_a_dirty_one()
    {
        var clean = h.Edit();
        var dirty = h.Edit();
        dirty.Name = "Mine";

        h.ChangedElsewhere(h.OnDisk(SampleLibrary.ServiceId) with { Name = "Theirs" });

        Assert.Equal("Theirs", clean.Name);
        Assert.False(clean.IsDirty);
        Assert.Empty(clean.Notices);
        Assert.Equal("Mine", dirty.Name);
        Assert.Contains(dirty.Notices, n => n.Contains("changed elsewhere", StringComparison.Ordinal));

        h.Prompts.Conflicts.Enqueue(ConflictChoice.Reload);
        Assert.False(dirty.Save());
        Assert.Equal("Theirs", dirty.Name);
        Assert.Empty(dirty.Notices);
    }

    [Fact]
    public void SAFE_001_the_Service_editor_Save_still_uses_its_own_prompts()
    {
        var vm = h.Edit();
        vm.Name = "Mine";
        h.ChangedElsewhere(h.OnDisk(SampleLibrary.ServiceId) with { Name = "Theirs" });

        h.Prompts.Conflicts.Enqueue(ConflictChoice.Cancel);
        Assert.False(vm.Save());

        Assert.Equal(["conflict"], h.Prompts.Asked);
        Assert.Equal("Mine", vm.Name);
    }

    [Fact]
    public void LIB_006_our_own_save_does_not_reload_another_editor_or_note_a_change()
    {
        var vm = h.Edit();
        vm.ItemIndex = 0;
        vm.RemoveItem();
        Assert.True(vm.Save());

        Assert.Empty(vm.Notices);
        Assert.Equal(11, vm.Items.Count);
        Assert.False(vm.IsDirty);
    }
}
