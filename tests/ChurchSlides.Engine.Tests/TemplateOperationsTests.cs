using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Storage.Local;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>The Templates window's operations and Category defaults (C3.1a; TPL-002, TPL-012, LIB-003, LIB-006).</summary>
public sealed class TemplateOperationsTests : IDisposable
{
    private static readonly Id<Template> Second = I<Template>(5);

    private readonly TestLibrary lib = new TestLibrary().With(
        Template(),
        Template() with { Id = Second, Name = "Hymns" },
        new CategoryList { Categories = [new Category { Id = CategoryId, Name = "Hymns" }, BuiltInCategories.Scripture] },
        Show(1, 1, 2),
        Service(1, new DateOnly(2026, 12, 6), Ref(1, 1)));

    private readonly string localRoot = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", "local-" + Guid.NewGuid().ToString("N"));
    private readonly FileDraftStore drafts;
    private readonly List<LibraryChanges> changes = [];
    private readonly HashSet<Id<Template>> openInEditor = [];
    private readonly LoadedLibrary loaded;
    private readonly TemplateOperations templates;

    public TemplateOperationsTests()
    {
        drafts = new FileDraftStore(new LocalDataPaths(localRoot));
        loaded = LoadedLibrary.Load(lib.Library);
        templates = new(lib.Library, loaded, drafts, openInEditor.Contains, changes.Add);
    }

    public void Dispose()
    {
        lib.Dispose();
        try { Directory.Delete(localRoot, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private Template? OnDisk(Id<Template> id) => lib.Library.Templates.Load(id)?.Result.Value;

    private static Id<Template> NewId(CatalogResult result) => Assert.IsType<CatalogResult.Done>(result).TemplateId!.Value;

    // ---- Create, Duplicate, Rename ---------------------------------------------------------

    [Fact]
    public void TPL_002_create_saves_a_new_template_puts_it_in_loaded_and_reports_it()
    {
        var id = NewId(templates.Create());

        Assert.Equal(TemplateEditing.DefaultName, OnDisk(id)!.Name);
        Assert.Contains(loaded.Templates, t => t.Id == id);
        Assert.True(loaded.TemplateSet.Templates.ContainsKey(id));
        Assert.True(Assert.Single(changes) is { IsOwn: true, Templates: true });
    }

    [Fact]
    public void TPL_002_a_second_create_gets_a_numbered_name()
    {
        templates.Create();
        var id = NewId(templates.Create());

        Assert.Equal("New Template 2", OnDisk(id)!.Name);
    }

    [Fact]
    public void TPL_002_duplicate_is_allowed_while_open_and_copies_what_is_on_disk()
    {
        openInEditor.Add(TemplateId);

        var id = NewId(templates.Duplicate(TemplateId));

        Assert.Equal("Plain (copy)", OnDisk(id)!.Name);
        Assert.Equal(OnDisk(TemplateId)!.Boxes.ToArray(), OnDisk(id)!.Boxes.ToArray());
    }

    [Fact]
    public void TPL_002_rename_saves_and_refuses_a_taken_name_or_an_open_template()
    {
        Assert.IsType<CatalogResult.Refused>(templates.Rename(TemplateId, "HYMNS"));

        Assert.IsType<CatalogResult.Done>(templates.Rename(TemplateId, " Simple "));
        Assert.Equal("Simple", OnDisk(TemplateId)!.Name);
        Assert.Equal("Simple", loaded.TemplateSet.Templates[TemplateId].Name);

        openInEditor.Add(TemplateId);
        Assert.IsType<CatalogResult.Refused>(templates.Rename(TemplateId, "Other"));
    }

    [Fact]
    public void LIB_006_rename_of_a_template_deleted_elsewhere_gives_changed_elsewhere()
    {
        File.Delete(Path.Combine(lib.Root, "templates", $"{Second}.json"));

        Assert.IsType<CatalogResult.ChangedElsewhere>(templates.Rename(Second, "Gone"));
    }

    // ---- Delete and usage ------------------------------------------------------------------

    [Fact]
    public void TPL_002_delete_removes_the_file_and_draft_and_leaves_every_reference()
    {
        drafts.Save(DraftKind.Template, TemplateId.Value, "{}", null);
        var show = lib.Library.Shows.Load(I<Show>(1))!;

        Assert.IsType<CatalogResult.Done>(templates.Delete(TemplateId));

        Assert.Null(lib.Library.Templates.Load(TemplateId));
        Assert.Null(drafts.Load(DraftKind.Template, TemplateId.Value));
        Assert.False(loaded.TemplateSet.Templates.ContainsKey(TemplateId));
        Assert.True(lib.Library.Shows.Load(I<Show>(1))!.Stamp!.SameContentAs(show.Stamp));
        Assert.Equal(TemplateId, loaded.FindShow(I<Show>(1))!.DefaultTemplateId);
        Assert.True(Assert.Single(changes) is { IsOwn: true, Templates: true });
    }

    [Fact]
    public void TPL_002_TPL_014_after_delete_a_show_using_it_resolves_to_the_next_level_and_reports_it()
    {
        lib.With(new LibrarySettings { DefaultTemplateId = Second });
        var fresh = LoadedLibrary.Load(lib.Library);
        new TemplateOperations(lib.Library, fresh, drafts, _ => false, _ => { }).Delete(TemplateId);

        var show = fresh.FindShow(I<Show>(1))!;
        var resolved = TemplateResolver.Resolve(show.Slides[0], show, fresh.TemplateSet);

        Assert.Equal(Second, resolved.Template.Id);
        Assert.Contains(new TemplateMissing(TemplateId), resolved.Problems);
    }

    [Fact]
    public void TPL_002_delete_is_refused_while_open_in_an_editor()
    {
        openInEditor.Add(TemplateId);

        Assert.IsType<CatalogResult.Refused>(templates.Delete(TemplateId));
        Assert.NotNull(lib.Library.Templates.Load(TemplateId));
        Assert.Empty(changes);
    }

    [Fact]
    public void TPL_002_usage_lists_the_shows_and_services_that_name_it()
    {
        var copy = Service(2, new DateOnly(2026, 12, 13), new ShowCopyItem { Id = I<ServiceItem>(9), LocalShow = Show(7, 1) });
        lib.With(copy);
        var fresh = LoadedLibrary.Load(lib.Library);

        var usage = new TemplateOperations(lib.Library, fresh, drafts, _ => false, _ => { }).UsageOf(TemplateId);

        Assert.Equal([I<Show>(1)], usage.Shows.Select(s => s.Id));
        Assert.Equal([copy.Id], usage.Services.Select(s => s.Id));
        Assert.True(templates.UsageOf(Second).IsEmpty);
    }

    [Fact]
    public void TPL_027_box_use_counts_the_slides_and_shows_using_a_box()
    {
        Assert.Equal(new BoxUse(2, 1), templates.BoxUse(OnDisk(TemplateId)!, "body"));
        Assert.Equal(new BoxUse(0, 0), templates.BoxUse(OnDisk(Second)!, "body"));
    }

    // ---- Background image ------------------------------------------------------------------

    [Fact]
    public void LIB_003_import_background_copies_the_image_into_media_images()
    {
        var source = Path.Combine(localRoot, "rays.jpg");
        Directory.CreateDirectory(localRoot);
        File.WriteAllBytes(source, [1, 2, 3]);

        var import = templates.ImportBackground(source);

        Assert.Equal("media/images/rays.jpg", import.Path?.Value);
        Assert.True(File.Exists(Path.Combine(lib.Root, "media", "images", "rays.jpg")));
    }

    // ---- Category default Template (TPL-012) ---------------------------------------------------

    [Fact]
    public void TPL_012_set_category_template_saves_categories_json_and_the_template_set_has_it_scripture_included()
    {
        var catalog = new CatalogOperations(lib.Library, loaded, drafts, _ => false, changes.Add);

        Assert.IsType<CatalogResult.Done>(catalog.SetCategoryTemplate(CategoryId, Second));
        Assert.IsType<CatalogResult.Done>(catalog.SetCategoryTemplate(BuiltInCategories.ScriptureId, Second));

        var onDisk = lib.Library.Categories.Load().Result.Value!.Categories;
        Assert.Equal(Second, onDisk.Single(c => c.Id == CategoryId).DefaultTemplateId);
        Assert.Equal(Second, loaded.TemplateSet.Categories[CategoryId].DefaultTemplateId);
        Assert.Equal(Second, loaded.TemplateSet.Categories[BuiltInCategories.ScriptureId].DefaultTemplateId);
        Assert.All(changes, c => Assert.True(c is { IsOwn: true, Categories: true }));

        Assert.IsType<CatalogResult.Done>(catalog.SetCategoryTemplate(CategoryId, null));
        Assert.Null(loaded.TemplateSet.Categories[CategoryId].DefaultTemplateId);
    }

    [Fact]
    public void TPL_012_set_category_template_on_an_unknown_category_is_refused()
    {
        var catalog = new CatalogOperations(lib.Library, loaded, drafts, _ => false, changes.Add);

        Assert.IsType<CatalogResult.Refused>(catalog.SetCategoryTemplate(I<Category>(77), Second));
    }
}
