using System.Windows.Threading;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Engine;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Services;

/// <summary>
/// What the operator window's right-click menu asks of the Service editor and of a Service no editor has open
/// (C3.4b: LIVE-042, LIVE-043). Sample Service items: 0 Welcome (Presentation), 1 Amazing Grace (Verse 3 skipped).
/// </summary>
public sealed class ServiceOperatorEditingTests : IDisposable
{
    private const int Welcome = 1;
    private const int AmazingGrace = 2;
    private const int RiverOfGrace = 6;

    private readonly ServicesHarness h = new();

    public void Dispose() => h.Dispose();

    private static Id<ServiceItem> ItemId(ServiceEditorViewModel vm, int index) => vm.Service.Items[index].Id;

    private ServiceSkipping Skipping(Action<ServiceEditSession>? afterOpen = null) => new(
        id =>
        {
            var session = ServiceEditSession.Open(h.Library, h.Drafts, id, h.Clock, h.Loaded.Put, h.Loaded.FindShow, out var problem);
            if (session is not null) afterOpen?.Invoke(session);
            return (session, problem);
        },
        h.Loaded,
        h.Drafts);

    private ShowItem OnDiskItem(int index) => (ShowItem)h.OnDisk(SampleLibrary.ServiceId).Items[index];

    // ---- Edit… (LIVE-042) ----

    [Fact]
    public void LIVE_042_select_item_then_edit_slides_opens_a_copy_editor_at_the_slide()
    {
        var vm = h.Edit();

        Assert.True(vm.SelectItem(ItemId(vm, Welcome)));
        var opening = Assert.IsType<SlideEditOpening.ServiceCopy>(vm.EditSlides(1));

        Assert.Equal(1, opening.SlideIndex);
        Assert.Equal(Welcome, vm.ItemIndex);
        Assert.False(vm.SelectItem(Id<ServiceItem>.New()));
    }

    [Fact]
    public void LIVE_042_SVC_022_a_song_asks_after_select_item_and_cancel_opens_nothing()
    {
        var vm = h.Edit();
        h.Prompts.SongEdits.Enqueue(SongEditChoice.Catalog);
        h.Prompts.SongEdits.Enqueue(SongEditChoice.Cancel);

        vm.SelectItem(ItemId(vm, AmazingGrace));
        var catalog = Assert.IsType<SlideEditOpening.CatalogShow>(vm.EditSlides(2));
        var cancelled = vm.EditSlides(2);

        Assert.Equal((h.ShowTitled("Amazing Grace").Id, 2), (catalog.ShowId, catalog.SlideIndex));
        Assert.Null(cancelled);
        Assert.Equal(["song", "song"], h.Prompts.Asked);
    }

    // ---- Skip and Include (LIVE-043) ----

    [Fact]
    public void LIVE_043_skip_and_save_with_no_other_changes_is_one_undo_step_and_saved()
    {
        var vm = h.Edit();
        var song = h.ShowTitled("Amazing Grace");

        Assert.True(vm.SkipAndSave(ItemId(vm, AmazingGrace), song.Slides[0].Id, skipped: true));

        Assert.Empty(h.Prompts.Asked);
        Assert.False(vm.IsDirty);
        Assert.Equal(AmazingGrace, vm.ItemIndex);
        Assert.Contains(song.Slides[0].Id, OnDiskItem(AmazingGrace).SkippedSlideIds);
        vm.Undo();
        Assert.DoesNotContain(song.Slides[0].Id, ((ShowItem)vm.Service.Items[AmazingGrace]).SkippedSlideIds);
        Assert.True(vm.IsDirty); // one step back from the saved state
    }

    [Fact]
    public void LIVE_043_skip_and_save_with_unsaved_changes_asks_and_cancel_changes_nothing()
    {
        var vm = h.Edit();
        var song = h.ShowTitled("Amazing Grace");
        var before = h.OnDisk(SampleLibrary.ServiceId);
        vm.Name = "Renamed";
        h.Prompts.Confirms.Enqueue(false);
        h.Prompts.Confirms.Enqueue(true);

        Assert.False(vm.SkipAndSave(ItemId(vm, AmazingGrace), song.Slides[0].Id, skipped: true));

        Assert.Contains("unsaved changes", Assert.Single(h.Prompts.Asked));
        Assert.True(vm.IsDirty);
        Assert.DoesNotContain(song.Slides[0].Id, ((ShowItem)vm.Service.Items[AmazingGrace]).SkippedSlideIds);
        Assert.Equal(before.Name, h.OnDisk(SampleLibrary.ServiceId).Name);

        Assert.True(vm.SkipAndSave(ItemId(vm, AmazingGrace), song.Slides[0].Id, skipped: true)); // Save all
        Assert.Equal("Renamed", h.OnDisk(SampleLibrary.ServiceId).Name);
        Assert.Contains(song.Slides[0].Id, OnDiskItem(AmazingGrace).SkippedSlideIds);
    }

    [Fact]
    public void SVC_025_skip_and_save_is_refused_on_a_cued_show()
    {
        var vm = h.Edit();
        var cued = h.ShowTitled("River of Grace");

        Assert.False(vm.SkipAndSave(ItemId(vm, RiverOfGrace), cued.Slides[0].Id, skipped: true));

        Assert.Equal([SkipRules.CuedAudioReason], h.Prompts.Errors);
        Assert.False(vm.IsDirty);
    }

    // ---- A Service no editor has open ----

    [Fact]
    public void LIVE_043_skip_saves_the_service_at_once_and_leaves_no_draft()
    {
        var song = h.ShowTitled("Amazing Grace");
        var id = h.OnDisk(SampleLibrary.ServiceId).Items[AmazingGrace].Id;

        Assert.True(Skipping().SetSkipped(SampleLibrary.ServiceId, id, song.Slides[0].Id, true, h.Prompts));

        Assert.Contains(song.Slides[0].Id, OnDiskItem(AmazingGrace).SkippedSlideIds);
        Assert.Contains(song.Slides[2].Id, OnDiskItem(AmazingGrace).SkippedSlideIds); // the other skip is kept
        Assert.Null(h.Drafts.Load(DraftKind.Service, SampleLibrary.ServiceId.Value));
        Assert.Empty(h.Prompts.Asked);
        Assert.True(h.Library.Shows.Load(song.Id)!.Result.Value!.Slides[2].SkippedByDefault); // the catalog is untouched
    }

    [Fact]
    public void LIVE_043_include_a_catalog_skipped_slide()
    {
        var song = h.ShowTitled("Amazing Grace");
        var id = h.OnDisk(SampleLibrary.ServiceId).Items[AmazingGrace].Id;

        Assert.True(Skipping().SetSkipped(SampleLibrary.ServiceId, id, song.Slides[2].Id, false, h.Prompts));

        Assert.DoesNotContain(song.Slides[2].Id, OnDiskItem(AmazingGrace).SkippedSlideIds);
    }

    [Fact]
    public void SVC_025_a_cued_show_is_refused_with_the_reason_and_nothing_is_written()
    {
        var cued = h.ShowTitled("River of Grace");
        var id = h.OnDisk(SampleLibrary.ServiceId).Items[RiverOfGrace].Id;
        var before = VersionedFile.Serialize(h.OnDisk(SampleLibrary.ServiceId));

        Assert.False(Skipping().SetSkipped(SampleLibrary.ServiceId, id, cued.Slides[0].Id, true, h.Prompts));

        Assert.Equal([SkipRules.CuedAudioReason], h.Prompts.Errors);
        Assert.Equal(before, VersionedFile.Serialize(h.OnDisk(SampleLibrary.ServiceId)));
    }

    [Fact]
    public void LIVE_043_changed_elsewhere_goes_through_the_save_prompts()
    {
        var song = h.ShowTitled("Amazing Grace");
        var id = h.OnDisk(SampleLibrary.ServiceId).Items[AmazingGrace].Id;
        h.Prompts.Conflicts.Enqueue(ConflictChoice.Cancel);
        var skipping = Skipping(_ =>
        {
            var current = h.Library.Services.Load(SampleLibrary.ServiceId)!;
            Assert.True(h.Library.Services.Save(current.Result.Value! with { Name = "Edited elsewhere" }, current.Stamp).Succeeded);
        });

        Assert.False(skipping.SetSkipped(SampleLibrary.ServiceId, id, song.Slides[0].Id, true, h.Prompts));

        Assert.Equal(["conflict"], h.Prompts.Asked);
        Assert.Equal("Edited elsewhere", h.OnDisk(SampleLibrary.ServiceId).Name);
        Assert.DoesNotContain(song.Slides[0].Id, OnDiskItem(AmazingGrace).SkippedSlideIds);
    }

    [Fact]
    public void LIVE_043_a_crash_draft_is_left_alone_by_a_skip()
    {
        var song = h.ShowTitled("Amazing Grace");
        var loaded = h.Library.Services.Load(SampleLibrary.ServiceId)!;
        var id = loaded.Result.Value!.Items[AmazingGrace].Id;
        var text = VersionedFile.Serialize(loaded.Result.Value with { Name = "Unsaved crash edit" });
        h.Drafts.Save(DraftKind.Service, SampleLibrary.ServiceId.Value, text, loaded.Stamp);

        Assert.True(Skipping().SetSkipped(SampleLibrary.ServiceId, id, song.Slides[0].Id, true, h.Prompts));

        Assert.Equal(text, h.Drafts.Load(DraftKind.Service, SampleLibrary.ServiceId.Value)!.Text);
        Assert.Equal(loaded.Result.Value.Name, h.OnDisk(SampleLibrary.ServiceId).Name);
        Assert.Empty(h.Prompts.Asked);
    }

    // ---- Window ----

    [Fact]
    public void LIVE_042_the_service_editor_window_edits_slides_at_a_slide_for_the_operator_window() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var vm = h.Edit();
        var window = new ServiceEditorWindow(vm) { Left = -20000, Top = -20000, ShowActivated = false };
        var openings = new List<SlideEditOpening>();
        window.SlideEditRequested += openings.Add;
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        vm.SelectItem(ItemId(vm, Welcome));
        window.EditSlidesAt(1);

        var opening = Assert.IsType<SlideEditOpening.ServiceCopy>(Assert.Single(openings));
        Assert.Equal(1, opening.SlideIndex);
        Assert.True(window.Edits(SampleLibrary.ServiceId));

        h.Prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });
}
