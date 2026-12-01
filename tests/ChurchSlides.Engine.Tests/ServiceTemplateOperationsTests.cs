using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Storage.Local;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Save as Service Template, rename, delete and New from a Service Template (C3.3a; SVC-003, SVC-005, SVC-035).</summary>
public sealed class ServiceTemplateOperationsTests : IDisposable
{
    private static readonly DateOnly Sunday = new(2026, 12, 6);

    private readonly TestLibrary lib;
    private readonly string localRoot = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", "local-" + Guid.NewGuid().ToString("N"));
    private readonly FileDraftStore drafts;
    private readonly List<LibraryChanges> changes = [];
    private readonly LoadedLibrary loaded;
    private readonly ServiceTemplateOperations templates;
    private readonly ServiceOperations services;
    private readonly Service source;

    public ServiceTemplateOperationsTests()
    {
        source = Service(1, Sunday, Ref(1, 1, 2), new PlaceholderItem { Id = I<ServiceItem>(2), Placeholder = new PlaceholderSpec { Label = "Hymn", CategoryFilter = CategoryId } }) with
        {
            Variables = [new Variable { Name = "preacher", Value = "Pastor Ana" }],
        };
        lib = new TestLibrary().With(Template(), Show(1, 1, 2), source);
        drafts = new FileDraftStore(new LocalDataPaths(localRoot));
        loaded = LoadedLibrary.Load(lib.Library);
        templates = new(lib.Library, loaded, changes.Add);
        services = new(lib.Library, loaded, drafts, _ => false, _ => false, changes.Add);
    }

    public void Dispose()
    {
        lib.Dispose();
        try { Directory.Delete(localRoot, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private ServiceTemplate? OnDisk(Id<ServiceTemplate> id) => lib.Library.ServiceTemplates.Load(id)?.Result.Value;

    private static Id<ServiceTemplate> NewId(ServiceTemplateResult result) => Assert.IsType<ServiceTemplateResult.Done>(result).TemplateId!.Value;

    [Fact]
    public void SVC_005_save_as_writes_a_new_template()
    {
        var id = NewId(templates.SaveFromService(source, "  Sunday Morning ", replace: false));

        var template = OnDisk(id)!;
        Assert.Equal("Sunday Morning", template.Name);
        Assert.Equal(2, template.Items.Length);
        Assert.Equal("", Assert.Single(template.Variables).Value);
        Assert.Equal("preacher", template.Variables[0].Name);
        Assert.Same(loaded.FindServiceTemplate(id), loaded.ServiceTemplates.Single());
        var change = Assert.Single(changes);
        Assert.True(change.IsOwn && change.ServiceTemplates);
    }

    [Fact]
    public void SVC_005_save_as_reports_what_it_left_out()
    {
        var gone = new ShowCopyItem { Id = I<ServiceItem>(3), LocalShow = Show(9, 9) with { Title = "Announcements" }, OriginShowId = I<Show>(99) };
        var service = source with { Items = source.Items.Add(gone) };

        var done = Assert.IsType<ServiceTemplateResult.Done>(templates.SaveFromService(service, "x", replace: false));

        Assert.Equal("Announcements (its catalog Show was deleted)", Assert.Single(done.LeftOut!).ToString());
    }

    [Fact]
    public void SVC_005_a_name_in_use_is_refused_without_replace_ignoring_case()
    {
        var id = NewId(templates.SaveFromService(source, "Sunday Morning", replace: false));

        var result = templates.SaveFromService(source, "SUNDAY morning", replace: false);

        Assert.Equal(id, Assert.IsType<ServiceTemplateResult.NameInUse>(result).ExistingId);
        Assert.Single(lib.Library.ServiceTemplates.LoadAll());
    }

    [Fact]
    public void SVC_005_replace_keeps_the_id()
    {
        var id = NewId(templates.SaveFromService(source, "Sunday Morning", replace: false));
        var smaller = source with { Items = [source.Items[0]] };

        var again = NewId(templates.SaveFromService(smaller, "sunday morning", replace: true));

        Assert.Equal(id, again);
        Assert.Single(lib.Library.ServiceTemplates.LoadAll());
        Assert.Single(OnDisk(id)!.Items);
        Assert.Equal("sunday morning", loaded.FindServiceTemplate(id)!.Name);
    }

    [Fact]
    public void SVC_005_a_template_changed_elsewhere_is_reported_on_replace_and_rename()
    {
        var id = NewId(templates.SaveFromService(source, "Sunday Morning", replace: false));
        File.Delete(Path.Combine(lib.Root, "service-templates", id + ".json"));

        Assert.IsType<ServiceTemplateResult.ChangedElsewhere>(templates.SaveFromService(source, "Sunday Morning", replace: true));
        Assert.IsType<ServiceTemplateResult.ChangedElsewhere>(templates.Rename(id, "Other"));
    }

    [Fact]
    public void SVC_003_rename_and_delete()
    {
        var id = NewId(templates.SaveFromService(source, "Sunday Morning", replace: false));
        var other = NewId(templates.SaveFromService(source, "Carols", replace: false));

        Assert.IsType<ServiceTemplateResult.NameInUse>(templates.Rename(other, "sunday MORNING"));
        Assert.IsType<ServiceTemplateResult.Refused>(templates.Rename(other, " "));
        Assert.IsType<ServiceTemplateResult.Done>(templates.Rename(id, "Sunday Morning")); // its own name: fine
        Assert.IsType<ServiceTemplateResult.Done>(templates.Rename(other, "Christmas"));
        Assert.Equal("Christmas", OnDisk(other)!.Name);
        Assert.Equal(["Christmas", "Sunday Morning"], loaded.ServiceTemplates.Select(t => t.Name));

        Assert.IsType<ServiceTemplateResult.Done>(templates.Delete(other));
        Assert.Null(OnDisk(other));
        Assert.Null(loaded.FindServiceTemplate(other));
        Assert.Equal([id], loaded.ServiceTemplates.Select(t => t.Id));
    }

    [Fact]
    public void SVC_003_create_from_template_saves_and_returns_the_service()
    {
        var templateId = NewId(templates.SaveFromService(source, "Sunday Morning", replace: false));
        changes.Clear();

        var newId = Assert.IsType<ServiceResult.Done>(services.CreateFromTemplate(templateId, "Sunday 13 Dec", Sunday.AddDays(7))).ServiceId!.Value;

        var service = lib.Library.Services.Load(newId)!.Result.Value!;
        Assert.Equal("Sunday 13 Dec", service.Name);
        Assert.Equal(templateId, service.CreatedFromServiceTemplateId);
        Assert.Equal(2, service.Items.Length);
        Assert.Empty(service.Items.Select(i => i.Id).Intersect(source.Items.Select(i => i.Id)));
        Assert.Equal("", Assert.Single(service.Variables).Value);
        Assert.Same(loaded.FindService(newId), loaded.Services.Single(s => s.Id == newId));
        Assert.Contains(newId, Assert.Single(changes).Services);
    }

    [Fact]
    public void SVC_003_create_from_a_missing_template_or_without_a_name_does_nothing()
    {
        Assert.IsType<ServiceResult.ChangedElsewhere>(services.CreateFromTemplate(I<ServiceTemplate>(9), "x", Sunday));
        Assert.IsType<ServiceResult.Refused>(services.CreateFromTemplate(I<ServiceTemplate>(9), " ", Sunday));
        Assert.Single(loaded.Services);
    }

    [Fact]
    public void SVC_035_changing_the_template_leaves_services_made_from_it_alone()
    {
        var templateId = NewId(templates.SaveFromService(source, "Sunday Morning", replace: false));
        var newId = Assert.IsType<ServiceResult.Done>(services.CreateFromTemplate(templateId, "A", Sunday)).ServiceId!.Value;

        templates.SaveFromService(source with { Items = [] }, "Sunday Morning", replace: true);
        templates.Delete(templateId);

        Assert.Equal(2, lib.Library.Services.Load(newId)!.Result.Value!.Items.Length);
    }

    [Fact]
    public void LIB_007_the_loaded_library_follows_service_template_files_added_changed_and_deleted_elsewhere()
    {
        var template = new ServiceTemplate { Id = I<ServiceTemplate>(5), Name = "Carols" };
        lib.Library.Monitor.Scan();

        lib.Elsewhere(template);
        var added = loaded.Apply(lib.Library.Monitor.Rescan(), lib.Library);
        Assert.True(added.ServiceTemplates);
        Assert.Equal("Carols", loaded.FindServiceTemplate(template.Id)!.Name);

        lib.Elsewhere(template with { Name = "Christmas" });
        loaded.Apply(lib.Library.Monitor.Rescan(), lib.Library);
        Assert.Equal("Christmas", loaded.FindServiceTemplate(template.Id)!.Name);

        File.Delete(Path.Combine(lib.Root, "service-templates", template.Id + ".json"));
        var removed = loaded.Apply(lib.Library.Monitor.Rescan(), lib.Library);
        Assert.True(removed.ServiceTemplates && !removed.IsEmpty);
        Assert.Null(loaded.FindServiceTemplate(template.Id));
    }
}
