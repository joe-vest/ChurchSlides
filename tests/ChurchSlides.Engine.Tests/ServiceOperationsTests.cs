using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Storage.Local;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>New, Duplicate and Delete in the Services window (C2.5a; SVC-003, SVC-004, LIB-013).</summary>
public sealed class ServiceOperationsTests : IDisposable
{
    private static readonly DateOnly Sunday = new(2026, 12, 6);

    private readonly TestLibrary lib = new TestLibrary().With(Template(), Show(1, 1, 2), Service(1, Sunday, Ref(1, 1, 2)));
    private readonly string localRoot = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", "local-" + Guid.NewGuid().ToString("N"));
    private readonly FileDraftStore drafts;
    private readonly List<LibraryChanges> changes = [];
    private readonly HashSet<Id<Service>> presenting = [];
    private readonly HashSet<Id<Service>> openInEditor = [];
    private readonly LoadedLibrary loaded;
    private readonly ServiceOperations services;

    public ServiceOperationsTests()
    {
        drafts = new FileDraftStore(new LocalDataPaths(localRoot));
        loaded = LoadedLibrary.Load(lib.Library);
        services = new(lib.Library, loaded, drafts, presenting.Contains, openInEditor.Contains, changes.Add);
    }

    public void Dispose()
    {
        lib.Dispose();
        try { Directory.Delete(localRoot, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private Service? OnDisk(Id<Service> id) => lib.Library.Services.Load(id)?.Result.Value;

    private static Id<Service> NewId(ServiceResult result) => Assert.IsType<ServiceResult.Done>(result).ServiceId!.Value;

    [Fact]
    public void SVC_003_create_writes_an_empty_service_with_the_name_and_date()
    {
        var id = NewId(services.Create("  Carols  ", Sunday.AddDays(14)));

        var service = OnDisk(id)!;
        Assert.Equal("Carols", service.Name);
        Assert.Equal(Sunday.AddDays(14), service.Date);
        Assert.Empty(service.Items);
        var change = Assert.Single(changes);
        Assert.True(change.IsOwn);
        Assert.Contains(id, change.Services);
    }

    [Fact]
    public void SVC_003_create_needs_a_name()
    {
        Assert.Equal(ServiceOperations.EmptyNameReason, Assert.IsType<ServiceResult.Refused>(services.Create(" ", Sunday)).Reason);
        Assert.Single(loaded.Services);
    }

    [Fact]
    public void SVC_003_duplicate_has_new_item_ids_the_same_skips_and_no_state_file()
    {
        var id = NewId(services.Duplicate(I<Service>(1), "Next week", Sunday.AddDays(7)));

        var copy = OnDisk(id)!;
        Assert.Equal("Next week", copy.Name);
        var item = Assert.IsType<ShowReferenceItem>(Assert.Single(copy.Items));
        Assert.NotEqual(I<ServiceItem>(1), item.Id);
        Assert.Equal([I<Slide>(2)], item.SkippedSlideIds.ToArray());
        Assert.Equal(ServiceMode.Rehearse, lib.Library.ServiceStates.Load(id).State.Mode);
        Assert.False(File.Exists(Path.Combine(lib.Root, "service-state", id + ".json")));
    }

    [Fact]
    public void SVC_003_duplicating_a_deleted_service_gives_changed_elsewhere()
    {
        Assert.IsType<ServiceResult.ChangedElsewhere>(services.Duplicate(I<Service>(9), "x", Sunday));
    }

    [Fact]
    public void LIB_013_delete_removes_the_file_the_draft_and_the_state_file()
    {
        var id = I<Service>(1);
        lib.Library.ServiceStates.Save(ServiceState.Defaults(id) with { Mode = ServiceMode.Live });
        drafts.Save(DraftKind.Service, id.Value, "{}", null);
        var statePath = Path.Combine(lib.Root, "service-state", id + ".json");
        Assert.True(File.Exists(statePath));

        Assert.IsType<ServiceResult.Done>(services.Delete(id));

        Assert.Null(lib.Library.Services.Load(id));
        Assert.Null(drafts.Load(DraftKind.Service, id.Value));
        Assert.False(File.Exists(statePath));
        Assert.Empty(loaded.Services);
        Assert.Contains(id, Assert.Single(changes).Services);
    }

    [Fact]
    public void SVC_003_delete_is_refused_while_presenting_or_open_in_an_editor()
    {
        var id = I<Service>(1);
        presenting.Add(id);
        Assert.Equal(ServiceOperations.PresentingReason, Assert.IsType<ServiceResult.Refused>(services.Delete(id)).Reason);

        presenting.Clear();
        openInEditor.Add(id);
        Assert.Equal(ServiceOperations.OpenInEditorReason, Assert.IsType<ServiceResult.Refused>(services.Delete(id)).Reason);

        Assert.NotNull(OnDisk(id));
        Assert.Empty(changes);
    }

    [Fact]
    public void SVC_004_the_loaded_services_stay_newest_first_after_each_change()
    {
        var later = NewId(services.Create("Later", Sunday.AddDays(7)));
        var earlier = NewId(services.Duplicate(I<Service>(1), "Earlier", Sunday.AddDays(-7)));
        Assert.Equal([later, I<Service>(1), earlier], loaded.Services.Select(s => s.Id));

        services.Delete(I<Service>(1));
        Assert.Equal([later, earlier], loaded.Services.Select(s => s.Id));
    }
}
