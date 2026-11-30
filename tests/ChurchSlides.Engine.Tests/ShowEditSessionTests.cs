using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Drafts, autosave and Save for the Show editor (C2.3c; SAFE-001, SAFE-002, LIB-006, ARCH 8.1).</summary>
public sealed class ShowEditSessionTests : IDisposable
{
    private readonly TestLibrary lib = new TestLibrary().With(Template(), Show(1, 1, 2));
    private readonly FakeClock clock = new();
    private readonly List<Show> saved = [];
    private readonly FileDraftStore drafts;
    private readonly string localRoot = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", "local-" + Guid.NewGuid().ToString("N"));

    public ShowEditSessionTests() => drafts = new FileDraftStore(new LocalDataPaths(localRoot));

    public void Dispose()
    {
        lib.Dispose();
        try { Directory.Delete(localRoot, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    private ShowEditSession Open(int show = 1) =>
        ShowEditSession.Open(lib.Library, drafts, I<Show>(show), clock, saved.Add, out var problem) ?? throw new InvalidOperationException(problem);

    private static Show Retitled(Show show, string title) => show with { Title = title };

    private Show OnDisk(int show = 1) => lib.Library.Shows.Load(I<Show>(show))!.Result.Value!;

    private Draft? DraftOf(int show = 1) => drafts.Load(DraftKind.Show, I<Show>(show).Value);

    [Fact]
    public void Opening_gives_the_show_clean_with_no_draft()
    {
        var session = Open();

        Assert.Equal("Show 1", session.Draft.Title);
        Assert.False(session.IsDirty);
        Assert.Null(session.FoundDraft);
    }

    [Fact]
    public void Opening_a_missing_show_gives_a_problem()
    {
        var session = ShowEditSession.Open(lib.Library, drafts, I<Show>(9), clock, null, out var problem);

        Assert.Null(session);
        Assert.NotNull(problem);
    }

    [Fact]
    public void SAFE_002_no_autosave_before_30_seconds_or_when_clean_then_one_at_30_seconds()
    {
        var session = Open();
        clock.Now += TimeSpan.FromSeconds(40);
        session.AutosaveIfDue();
        Assert.Null(DraftOf()); // clean: nothing to save

        session.Change(Retitled(session.Draft, "Edited"));
        clock.Now += TimeSpan.FromSeconds(29);
        session.AutosaveIfDue();
        Assert.Null(DraftOf());

        clock.Now += TimeSpan.FromSeconds(1);
        session.AutosaveIfDue();
        Assert.Contains("Edited", DraftOf()!.Text);
    }

    [Fact]
    public void SAFE_002_an_autosave_waits_for_the_next_change()
    {
        var session = Open();
        session.Change(Retitled(session.Draft, "Edited"));
        session.AutosaveNow();
        var first = DraftOf()!.SavedUtc;
        drafts.Discard(DraftKind.Show, I<Show>(1).Value);

        clock.Now += TimeSpan.FromSeconds(60);
        session.AutosaveIfDue();
        Assert.Null(DraftOf()); // nothing changed since the last autosave
        Assert.NotEqual(default, first);
    }

    [Fact]
    public void SAFE_001_autosave_writes_the_draft_and_never_touches_the_library_file()
    {
        var before = File.ReadAllBytes(PathOf(1));
        var session = Open();

        session.Change(Retitled(session.Draft, "Edited"));
        session.AutosaveNow();

        Assert.Equal(before, File.ReadAllBytes(PathOf(1)));
        var draft = DraftOf()!;
        Assert.Equal("Edited", VersionedFile.Deserialize<Show>(draft.Text).Value!.Title);
        Assert.Equal(lib.Library.Shows.Load(I<Show>(1))!.Stamp, draft.BaseStamp);
        Assert.Empty(saved);
    }

    [Fact]
    public void SAFE_001_undoing_back_to_the_saved_show_removes_the_draft()
    {
        var session = Open();
        var original = session.Draft;
        session.Change(Retitled(original, "Edited"));
        session.AutosaveNow();

        session.Change(original);
        Assert.False(session.IsDirty);
        session.AutosaveNow();

        Assert.Null(DraftOf());
    }

    [Fact]
    public void LIB_006_save_writes_the_file_discards_the_draft_and_calls_back_once()
    {
        var session = Open();
        session.Change(Retitled(session.Draft, "Edited"));
        session.AutosaveNow();

        Assert.IsType<EditSaveResult.Saved>(session.Save());

        Assert.Equal("Edited", OnDisk().Title);
        Assert.Null(DraftOf());
        Assert.False(session.IsDirty);
        Assert.Equal("Edited", Assert.Single(saved).Title);

        session.Change(Retitled(session.Draft, "Again"));
        Assert.IsType<EditSaveResult.Saved>(session.Save()); // the new stamp was kept, so no false conflict
        Assert.Equal(2, saved.Count);
    }

    [Fact]
    public void LIB_006_a_file_changed_elsewhere_gives_changed_elsewhere_and_leaves_both_files()
    {
        var session = Open();
        session.Change(Retitled(session.Draft, "Mine"));
        session.AutosaveNow();
        lib.Elsewhere(Retitled(Show(1, 1, 2), "Theirs"));

        Assert.IsType<EditSaveResult.ChangedElsewhere>(session.Save());

        Assert.Equal("Theirs", OnDisk().Title);
        Assert.Contains("Mine", DraftOf()!.Text);
        Assert.True(session.IsDirty);
        Assert.Empty(saved);
    }

    [Fact]
    public void LIB_006_reload_takes_the_disk_version_and_drops_the_draft()
    {
        var session = Open();
        session.Change(Retitled(session.Draft, "Mine"));
        session.AutosaveNow();
        lib.Elsewhere(Retitled(Show(1, 1, 2), "Theirs"));

        Assert.Null(session.Reload());

        Assert.Equal("Theirs", session.Draft.Title);
        Assert.False(session.IsDirty);
        Assert.Null(DraftOf());
        session.Change(Retitled(session.Draft, "After reload"));
        Assert.IsType<EditSaveResult.Saved>(session.Save());
    }

    [Fact]
    public void LIB_006_save_as_copy_writes_a_new_show_with_new_ids_and_carries_on_with_it()
    {
        var session = Open();
        session.Change(Retitled(session.Draft, "Mine"));
        session.AutosaveNow();
        lib.Elsewhere(Retitled(Show(1, 1, 2), "Theirs"));

        Assert.IsType<EditSaveResult.Saved>(session.SaveAsCopy());

        var copy = session.Draft;
        Assert.NotEqual(I<Show>(1), copy.Id);
        Assert.Equal("Mine (copy)", copy.Title);
        Assert.DoesNotContain(copy.Slides, s => s.Id == I<Slide>(1) || s.Id == I<Slide>(2));
        Assert.Equal(VersionedFile.Serialize(copy), VersionedFile.Serialize(lib.Library.Shows.Load(copy.Id)!.Result.Value!));
        Assert.Equal("Theirs", OnDisk().Title); // the other edit is kept
        Assert.Null(DraftOf()); // the original's draft is gone
        Assert.Equal(copy.Id, Assert.Single(saved).Id);
        Assert.False(session.IsDirty);
    }

    [Fact]
    public void SAFE_001_opening_with_a_draft_reports_it_and_restore_takes_it()
    {
        var first = Open();
        first.Change(Retitled(first.Draft, "Unsaved"));
        first.AutosaveNow(); // then the app is killed

        var session = Open();
        Assert.Equal("Unsaved", session.FoundDraft!.Title);
        Assert.Equal("Show 1", session.Draft.Title);

        session.RestoreDraft();
        Assert.Equal("Unsaved", session.Draft.Title);
        Assert.True(session.IsDirty);
        Assert.Null(session.FoundDraft);
        Assert.IsType<EditSaveResult.Saved>(session.Save());
    }

    [Fact]
    public void SAFE_001_discard_removes_the_draft()
    {
        var first = Open();
        first.Change(Retitled(first.Draft, "Unsaved"));
        first.AutosaveNow();

        var session = Open();
        Assert.NotNull(session.FoundDraft);
        session.Discard();

        Assert.Null(session.FoundDraft);
        Assert.Null(DraftOf());
        Assert.Equal("Show 1", session.Draft.Title);
    }

    [Fact]
    public void LIB_006_a_restored_draft_from_before_a_change_elsewhere_saves_as_a_conflict()
    {
        var first = Open();
        first.Change(Retitled(first.Draft, "Unsaved"));
        first.AutosaveNow();
        lib.Elsewhere(Retitled(Show(1, 1, 2), "Theirs"));

        var session = Open();
        Assert.True(session.DraftIsStale);
        session.RestoreDraft();

        Assert.IsType<EditSaveResult.ChangedElsewhere>(session.Save());
        Assert.Equal("Theirs", OnDisk().Title);
    }

    [Fact]
    public void Save_failures_give_a_message()
    {
        var session = Open();
        session.Change(session.Draft with { Title = "" }); // fails validation

        var failed = Assert.IsType<EditSaveResult.Failed>(session.Save());

        Assert.False(string.IsNullOrWhiteSpace(failed.Message));
        Assert.Empty(saved);
    }

    private string PathOf(int show) => Path.Combine(lib.Library.Layout.ShowsFolder, I<Show>(show) + ".json");
}
