using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage.Local;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Drafts, autosave and Save for the Service editor, through the shared <c>EditSession</c> (C2.5a; SAFE-001, SAFE-002, LIB-006).</summary>
public sealed class ServiceEditSessionTests : IDisposable
{
    private static readonly DateOnly Sunday = new(2026, 12, 6);

    private readonly TestLibrary lib = new TestLibrary().With(Template(), Show(1, 1, 2), Service(1, Sunday, Ref(1, 1)));
    private readonly FakeClock clock = new();
    private readonly List<Service> saved = [];
    private readonly Dictionary<Id<Show>, Show> catalog = new() { [I<Show>(1)] = Show(1, 1, 2) };
    private readonly FileDraftStore drafts;
    private readonly string localRoot = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", "local-" + Guid.NewGuid().ToString("N"));

    public ServiceEditSessionTests() => drafts = new FileDraftStore(new LocalDataPaths(localRoot));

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

    private ServiceEditSession Open() =>
        ServiceEditSession.Open(lib.Library, drafts, I<Service>(1), clock, saved.Add, catalog.GetValueOrDefault, out var problem) ?? throw new InvalidOperationException(problem);

    private Service OnDisk() => lib.Library.Services.Load(I<Service>(1))!.Result.Value!;

    private Draft? DraftOf() => drafts.Load(DraftKind.Service, I<Service>(1).Value);

    private string PathOf() => Path.Combine(lib.Root, "services", I<Service>(1) + ".json");

    [Fact]
    public void Opening_a_missing_service_gives_a_problem()
    {
        Assert.Null(ServiceEditSession.Open(lib.Library, drafts, I<Service>(9), clock, null, catalog.GetValueOrDefault, out var problem));
        Assert.Contains("Service", problem);
    }

    [Fact]
    public void SAFE_002_SAFE_001_a_service_draft_autosaves_after_30_seconds_and_never_into_the_library()
    {
        var before = File.ReadAllBytes(PathOf());
        var session = Open();

        session.Change(session.Draft with { Name = "Edited" });
        clock.Now += TimeSpan.FromSeconds(29);
        session.AutosaveIfDue();
        Assert.Null(DraftOf());

        clock.Now += TimeSpan.FromSeconds(1);
        session.AutosaveIfDue();

        Assert.Equal("Edited", VersionedFile.Deserialize<Service>(DraftOf()!.Text).Value!.Name);
        Assert.Equal(before, File.ReadAllBytes(PathOf()));
        Assert.Empty(saved);
    }

    [Fact]
    public void SAFE_001_opening_with_a_service_draft_reports_it()
    {
        var first = Open();
        first.Change(first.Draft with { Name = "Edited" });
        first.AutosaveNow();

        var session = Open();

        Assert.Equal("Edited", session.FoundDraft!.Name);
        session.RestoreDraft();
        Assert.True(session.IsDirty);
    }

    [Fact]
    public void LIB_006_save_writes_the_service_and_calls_back()
    {
        var session = Open();
        session.Change(session.Draft with { Name = "Edited" });
        session.AutosaveNow();

        Assert.IsType<EditSaveResult.Saved>(session.Save());

        Assert.Equal("Edited", OnDisk().Name);
        Assert.Null(DraftOf());
        Assert.Equal("Edited", Assert.Single(saved).Name);
    }

    [Fact]
    public void LIB_006_a_service_changed_on_disk_gives_changed_elsewhere_and_reload_takes_the_disk_version()
    {
        var session = Open();
        session.Change(session.Draft with { Name = "Mine" });
        lib.Elsewhere(Service(1, Sunday) with { Name = "Theirs" });

        Assert.IsType<EditSaveResult.ChangedElsewhere>(session.Save());
        Assert.Equal("Theirs", OnDisk().Name);

        Assert.Null(session.Reload());
        Assert.Equal("Theirs", session.Draft.Name);
        Assert.False(session.IsDirty);
    }

    [Fact]
    public void LIB_006_save_as_copy_writes_a_new_service_with_new_item_ids()
    {
        var session = Open();
        session.Change(session.Draft with { Name = "Mine" });
        lib.Elsewhere(Service(1, Sunday) with { Name = "Theirs" });

        Assert.IsType<EditSaveResult.Saved>(session.SaveAsCopy());

        var copy = session.Draft;
        Assert.NotEqual(I<Service>(1), copy.Id);
        Assert.Equal("Mine (copy)", copy.Name);
        Assert.NotEqual(I<ServiceItem>(1), Assert.Single(copy.Items).Id);
        Assert.Equal("Mine (copy)", lib.Library.Services.Load(copy.Id)!.Result.Value!.Name);
        Assert.Equal("Theirs", OnDisk().Name);
    }

    // ---- SVC-026: Show titles are written on save (C10.1 decision 3) ----

    private static ShowReferenceItem Reference(Service service) => (ShowReferenceItem)service.Items[0];

    [Fact]
    public void SVC_026_saving_a_Service_writes_current_titles()
    {
        var session = Open();
        catalog[I<Show>(1)] = catalog[I<Show>(1)] with { Title = "Amazing Grace" };

        session.Change(session.Draft with { Name = "Edited" });
        Assert.IsType<EditSaveResult.Saved>(session.Save());

        Assert.Equal("Amazing Grace", Reference(OnDisk()).ShowTitle);
        Assert.Equal("Amazing Grace", Reference(Assert.Single(saved)).ShowTitle);

        catalog.Remove(I<Show>(1)); // a missing Show keeps the title it had
        session.Change(session.Draft with { Name = "Edited again" });
        session.Save();
        Assert.Equal("Amazing Grace", Reference(OnDisk()).ShowTitle);
    }

    [Fact]
    public void SVC_026_refreshing_titles_does_not_make_the_editor_dirty()
    {
        var session = Open();
        Assert.Null(Reference(session.Draft).ShowTitle);

        session.Change(session.Draft with { Name = "Edited" });
        session.Save();

        Assert.Equal("Show 1", Reference(session.Draft).ShowTitle);
        Assert.False(session.IsDirty);
        session.Change(session.Draft);
        Assert.False(session.IsDirty);
    }
}
