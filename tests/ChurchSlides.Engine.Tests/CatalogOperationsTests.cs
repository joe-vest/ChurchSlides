using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Import;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Text;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Catalog operations against a temp Library (C2.4a; CAT-002, CAT-007, CAT-010, LIB-006, DEC-005).</summary>
public sealed class CatalogOperationsTests : IDisposable
{
    private static readonly Id<Category> Worship = I<Category>(3);

    private readonly TestLibrary lib = new TestLibrary().With(
        Template(),
        new CategoryList { Categories = [new Category { Id = CategoryId, Name = "Hymns" }, new Category { Id = Worship, Name = "Worship", DefaultTemplateId = TemplateId }, BuiltInCategories.Scripture] },
        Show(1, 1, 2),
        Show(2, 3),
        Service(1, new DateOnly(2026, 12, 6), Ref(1, 1)));

    private readonly string localRoot = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", "local-" + Guid.NewGuid().ToString("N"));
    private readonly FileDraftStore drafts;
    private readonly List<LibraryChanges> changes = [];
    private readonly HashSet<Id<Show>> openInEditor = [];
    private readonly LoadedLibrary loaded;
    private readonly CatalogOperations catalog;

    public CatalogOperationsTests()
    {
        drafts = new FileDraftStore(new LocalDataPaths(localRoot));
        loaded = LoadedLibrary.Load(lib.Library);
        catalog = New(lib.Library);
    }

    public void Dispose()
    {
        lib.Dispose();
        try { Directory.Delete(localRoot, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private CatalogOperations New(ILibrary library) => new(library, loaded, drafts, openInEditor.Contains, changes.Add);

    private Show? OnDisk(Id<Show> id) => lib.Library.Shows.Load(id)?.Result.Value;

    private Dictionary<string, DateTime> Files() =>
        Directory.GetFiles(lib.Root, "*", SearchOption.AllDirectories).ToDictionary(f => f, File.GetLastWriteTimeUtc);

    private List<string> WrittenSince(Dictionary<string, DateTime> before)
    {
        var after = Files();
        return [.. after.Where(f => !before.TryGetValue(f.Key, out var t) || t != f.Value).Select(f => f.Key)
            .Concat(before.Keys.Where(k => !after.ContainsKey(k)))
            .Select(f => Path.GetFileName(f))];
    }

    // ---- Shows ----------------------------------------------------------------------------

    [Fact]
    public void CAT_007_create_saves_a_new_show_with_one_blank_slide_and_reports_it_as_our_own()
    {
        var before = Files();

        var result = Assert.IsType<CatalogResult.Done>(catalog.Create(" Grace Alone ", ShowKind.Song, Worship));

        var id = result.ShowId!.Value;
        var show = OnDisk(id)!;
        Assert.Equal("Grace Alone", show.Title);
        Assert.Equal(Worship, show.CategoryId);
        Assert.Equal(["Body"], Assert.Single(show.Slides).TextBoxes.Select(b => b.TemplateBoxName)); // Worship's default Template (TPL-026)
        Assert.Equal(CopyrightPlacement.FirstSlide, show.CopyrightPlacement); // SHOW-004
        Assert.Equal([id + ".json"], WrittenSince(before));
        Assert.Equal("Grace Alone", loaded.FindShow(id)!.Title);
        var change = Assert.Single(changes);
        Assert.True(change.IsOwn);
        Assert.Equal([id], change.Shows);
    }

    [Fact]
    public void IMP_003_create_from_text_saves_the_show()
    {
        var before = Files();
        var text = ShowText.Parse("[Verse 1]\nfirst line\n\nChorus\nsing\n\nCCLI Song # 99\nAnn Example");

        var result = Assert.IsType<CatalogResult.Done>(catalog.CreateFromText(" Pasted ", ShowKind.Song, Worship, text));

        var id = result.ShowId!.Value;
        var show = OnDisk(id)!;
        Assert.Equal("Pasted", show.Title);
        Assert.Equal(["Verse 1", "Chorus"], show.Slides.Select(s => s.Label));
        Assert.Equal("first line", show.Slides[0].TextBoxes.Single(b => b.TemplateBoxName == "Body").Content.ToPlainText());
        Assert.Equal("99", show.Metadata!.CcliSongNumber);
        Assert.Equal([id + ".json"], WrittenSince(before));
        Assert.NotNull(loaded.FindShow(id));
        Assert.Equal([id], Assert.Single(changes).Shows);
    }

    [Theory]
    [InlineData("  ", "words", CatalogOperations.EmptyTitleReason)]
    [InlineData("Title", " \n ", CatalogOperations.NoSlidesReason)]
    public void IMP_003_an_empty_title_or_no_slides_is_refused(string title, string text, string reason)
    {
        var before = Files();

        var result = Assert.IsType<CatalogResult.Refused>(catalog.CreateFromText(title, ShowKind.Song, Worship, ShowText.Parse(text)));

        Assert.Equal(reason, result.Reason);
        Assert.Empty(WrittenSince(before));
        Assert.Empty(changes);
    }

    [Fact]
    public void Create_with_an_empty_title_is_refused_and_writes_nothing()
    {
        var before = Files();

        Assert.IsType<CatalogResult.Refused>(catalog.Create("  ", ShowKind.Song, Worship));

        Assert.Empty(WrittenSince(before));
        Assert.Empty(changes);
    }

    [Fact]
    public void DEC_005_CAT_007_duplicate_saves_an_independent_copy_with_new_ids()
    {
        var before = Files();

        var done = Assert.IsType<CatalogResult.Done>(catalog.Duplicate(I<Show>(1)));

        var copy = OnDisk(done.ShowId!.Value)!;
        Assert.Equal("Show 1 (copy)", copy.Title);
        Assert.NotEqual(I<Show>(1), copy.Id);
        Assert.DoesNotContain(copy.Slides, s => s.Id == I<Slide>(1) || s.Id == I<Slide>(2));
        Assert.Equal([copy.Id + ".json"], WrittenSince(before));
        Assert.NotNull(loaded.FindShow(copy.Id));
    }

    [Fact]
    public void CAT_007_rename_and_recategorize_write_only_that_show()
    {
        var before = Files();

        Assert.IsType<CatalogResult.Done>(catalog.Rename(I<Show>(1), "Amazing Grace"));
        Assert.IsType<CatalogResult.Done>(catalog.Recategorize(I<Show>(1), Worship));

        var show = OnDisk(I<Show>(1))!;
        Assert.Equal("Amazing Grace", show.Title);
        Assert.Equal(Worship, show.CategoryId);
        Assert.Equal([I<Show>(1) + ".json"], WrittenSince(before));
        Assert.Equal("Amazing Grace", loaded.FindShow(I<Show>(1))!.Title);
        Assert.All(changes, c => Assert.True(c.IsOwn));
        Assert.Equal(2, changes.Count);
    }

    [Fact]
    public void Rename_applies_to_what_is_on_disk_now()
    {
        lib.Elsewhere(Show(1, 1, 2) with { Metadata = new SongMetadata { Authors = "Newton" } });

        Assert.IsType<CatalogResult.Done>(catalog.Rename(I<Show>(1), "Amazing Grace"));

        Assert.Equal("Newton", OnDisk(I<Show>(1))!.Metadata!.Authors);
    }

    [Fact]
    public void LIB_006_a_file_changed_between_loading_and_saving_gives_changed_elsewhere()
    {
        var racing = new WrappedLibrary(lib.Library, shows => new RacingShows(shows, () => lib.Elsewhere(Show(1, 1) with { Title = "Theirs" })));

        Assert.IsType<CatalogResult.ChangedElsewhere>(New(racing).Rename(I<Show>(1), "Mine"));

        Assert.Equal("Theirs", OnDisk(I<Show>(1))!.Title);
        Assert.Empty(changes);
    }

    [Fact]
    public void LIB_006_a_show_deleted_elsewhere_gives_changed_elsewhere()
    {
        File.Delete(Path.Combine(lib.Library.Layout.ShowsFolder, I<Show>(2) + ".json"));

        Assert.IsType<CatalogResult.ChangedElsewhere>(catalog.Rename(I<Show>(2), "X"));
        Assert.IsType<CatalogResult.ChangedElsewhere>(catalog.Duplicate(I<Show>(2)));
    }

    [Fact]
    public void Decision_6_a_show_open_in_an_editor_cannot_be_renamed_recategorized_or_deleted()
    {
        openInEditor.Add(I<Show>(1));
        var before = Files();

        Assert.Equal(CatalogOperations.OpenInEditorReason, Assert.IsType<CatalogResult.Refused>(catalog.Rename(I<Show>(1), "X")).Reason);
        Assert.IsType<CatalogResult.Refused>(catalog.Recategorize(I<Show>(1), Worship));
        Assert.IsType<CatalogResult.Refused>(catalog.Delete(I<Show>(1)));
        Assert.IsType<CatalogResult.Done>(catalog.Duplicate(I<Show>(1))); // a copy doesn't touch the open Show

        Assert.Equal("Show 1", OnDisk(I<Show>(1))!.Title);
        Assert.Single(WrittenSince(before));
    }

    [Fact]
    public void CAT_007_delete_removes_the_file_and_its_draft_and_drops_it_from_the_loaded_library()
    {
        drafts.Save(DraftKind.Show, I<Show>(2).Value, "{}", null);
        var before = Files();

        Assert.IsType<CatalogResult.Done>(catalog.Delete(I<Show>(2)));

        Assert.Null(OnDisk(I<Show>(2)));
        Assert.Null(drafts.Load(DraftKind.Show, I<Show>(2).Value));
        Assert.Null(loaded.FindShow(I<Show>(2)));
        Assert.Equal([I<Show>(2) + ".json"], WrittenSince(before));
        var change = Assert.Single(changes);
        Assert.True(change.IsOwn);
        Assert.Equal([I<Show>(2)], change.Shows);
    }

    [Fact]
    public void CAT_007_usage_lists_services_from_the_loaded_library_and_service_templates_from_disk()
    {
        var template = new ServiceTemplate { Id = I<ServiceTemplate>(1), Name = "Sunday", Items = [Ref(5, 1)] };
        Assert.True(lib.Library.ServiceTemplates.Save(template, null).Succeeded);

        var usage = catalog.UsageOf(I<Show>(1));

        Assert.Equal(["Service 1"], usage.Services.Select(s => s.Name));
        Assert.Equal(["Sunday"], usage.ServiceTemplates.Select(t => t.Name));
        Assert.True(catalog.UsageOf(I<Show>(2)).IsEmpty);
    }

    // ---- Categories -----------------------------------------------------------------------

    [Fact]
    public void CAT_002_add_and_rename_category_save_the_list_and_update_the_loaded_library()
    {
        var added = Assert.IsType<CatalogResult.Done>(catalog.AddCategory("Christmas"));
        Assert.IsType<CatalogResult.Done>(catalog.RenameCategory(added.CategoryId!.Value, "Advent"));

        var onDisk = lib.Library.Categories.Load().Result.Value!;
        Assert.Contains(onDisk.Categories, c => c.Id == added.CategoryId && c.Name == "Advent");
        Assert.Equal(["Advent", "Hymns", "Scripture", "Worship"], loaded.Categories.Select(c => c.Name));
        Assert.All(changes, c => Assert.True(c.Categories && c.IsOwn));
    }

    [Fact]
    public void CAT_002_a_duplicate_category_name_is_refused()
    {
        Assert.IsType<CatalogResult.Refused>(catalog.AddCategory("hymns"));
        Assert.Empty(changes);
    }

    [Fact]
    public void CAT_010_the_scripture_category_cannot_be_deleted()
    {
        var refused = Assert.IsType<CatalogResult.Refused>(catalog.DeleteCategory(BuiltInCategories.ScriptureId, CategoryId));
        Assert.Equal(CategoryEditing.ScriptureReason, refused.Reason);
    }

    [Fact]
    public void CAT_002_deleting_a_category_moves_its_shows_then_saves_the_list()
    {
        var before = Files();

        Assert.IsType<CatalogResult.Done>(catalog.DeleteCategory(CategoryId, Worship));

        Assert.Equal(Worship, OnDisk(I<Show>(1))!.CategoryId);
        Assert.Equal(Worship, OnDisk(I<Show>(2))!.CategoryId);
        Assert.DoesNotContain(lib.Library.Categories.Load().Result.Value!.Categories, c => c.Id == CategoryId);
        Assert.Equivalent(new[] { I<Show>(1) + ".json", I<Show>(2) + ".json", "categories.json" }, WrittenSince(before));
        Assert.DoesNotContain(loaded.Categories, c => c.Id == CategoryId);
        Assert.Equal(Worship, loaded.FindShow(I<Show>(1))!.CategoryId);
        var change = Assert.Single(changes);
        Assert.True(change.IsOwn && change.Categories);
        Assert.Equivalent(new[] { I<Show>(1), I<Show>(2) }, change.Shows);
    }

    [Fact]
    public void CAT_002_a_show_open_in_an_editor_stops_a_category_delete_before_anything_is_written()
    {
        openInEditor.Add(I<Show>(2));
        var before = Files();

        var refused = Assert.IsType<CatalogResult.Refused>(catalog.DeleteCategory(CategoryId, Worship));

        Assert.Contains("Show 2", refused.Reason, StringComparison.Ordinal);
        Assert.Empty(WrittenSince(before));
        Assert.Empty(changes);
    }

    [Fact]
    public void Deleting_a_category_into_itself_or_an_unknown_one_is_refused()
    {
        Assert.IsType<CatalogResult.Refused>(catalog.DeleteCategory(CategoryId, CategoryId));
        Assert.IsType<CatalogResult.Refused>(catalog.DeleteCategory(CategoryId, I<Category>(99)));
        Assert.Empty(changes);
    }

    /// <summary>The Library with its Show repository wrapped.</summary>
    private sealed class WrappedLibrary(FolderLibrary inner, Func<IObjectRepository<Show>, IObjectRepository<Show>> wrap) : ILibrary
    {
        public LibraryLayout Layout => inner.Layout;
        public IObjectRepository<Show> Shows { get; } = wrap(inner.Shows);
        public IObjectRepository<Service> Services => inner.Services;
        public IObjectRepository<Template> Templates => inner.Templates;
        public IObjectRepository<ServiceTemplate> ServiceTemplates => inner.ServiceTemplates;
        public IObjectRepository<Bible> Bibles => inner.Bibles;
        public IServiceStateRepository ServiceStates => inner.ServiceStates;
        public ISingletonRepository<CategoryList> Categories => inner.Categories;
        public ISingletonRepository<LibrarySettings> Settings => inner.Settings;
    }

    /// <summary>Runs <c>race</c> right after the first Show load, as if another PC saved in between.</summary>
    private sealed class RacingShows(IObjectRepository<Show> inner, Action race) : IObjectRepository<Show>
    {
        private Action? pending = race;

        public LoadedFile<Show>? Load(Id<Show> id)
        {
            var file = inner.Load(id);
            var run = pending;
            pending = null;
            run?.Invoke();
            return file;
        }

        public IReadOnlyList<LoadedFile<Show>> LoadAll() => inner.LoadAll();
        public SaveResult Save(Show value, FileStamp? expected) => inner.Save(value, expected);
        public SaveResult Delete(Id<Show> id, FileStamp? expected) => inner.Delete(id, expected);
    }

    /// <summary>Refuses to save a Show with one title, as a full disk would.</summary>
    private sealed class FailingShows(IObjectRepository<Show> inner, string title) : IObjectRepository<Show>
    {
        public LoadedFile<Show>? Load(Id<Show> id) => inner.Load(id);
        public IReadOnlyList<LoadedFile<Show>> LoadAll() => inner.LoadAll();
        public SaveResult Save(Show value, FileStamp? expected) =>
            value.Title == title ? new SaveResult(SaveOutcome.IoFailed, Error: "The disk is full.") : inner.Save(value, expected);
        public SaveResult Delete(Id<Show> id, FileStamp? expected) => inner.Delete(id, expected);
    }

    // ---- FreeShow import (C10.8a; IMP-001) ------------------------------------------------------

    private static FreeShowShow Free(string title, string? category = "EasyWorship") =>
        new(title, category, [new ImportedSlide("Verse 1", null, false, RichTextEdit.FromPlainText("words")), new ImportedSlide("Chorus", null, true, RichText.Empty)], null);

    [Fact]
    public async Task IMP_001_import_saves_each_show_and_reports_once()
    {
        var before = Files();
        var progress = new List<int>();

        var result = await catalog.Import([Free("Alpha"), Free("Beta")], ShowKind.Song, Worship, new SyncProgress(progress.Add));

        Assert.Equal(2, result.Imported.Count);
        Assert.Empty(result.Skipped);
        Assert.Empty(result.Failed);
        Assert.Equal(["Alpha", "Beta"], result.Imported.Select(id => OnDisk(id)!.Title));
        Assert.Equal(result.Imported.Select(id => id + ".json").Order(), WrittenSince(before).Order());
        Assert.All(result.Imported, id => Assert.NotNull(loaded.FindShow(id)));
        var alpha = OnDisk(result.Imported[0])!;
        Assert.Equal(["Verse 1", "Chorus"], alpha.Slides.Select(s => s.Label));
        Assert.True(alpha.Slides[1].SkippedByDefault);
        Assert.Equal("words", alpha.Slides[0].TextBoxes.Single(b => b.TemplateBoxName == "Body").Content.ToPlainText());
        var change = Assert.Single(changes);
        Assert.True(change.IsOwn);
        Assert.True(change.Shows.SetEquals(result.Imported));
        Assert.Equal([1, 2], progress);
    }

    [Fact]
    public async Task IMP_001_a_title_already_in_the_catalog_is_skipped()
    {
        Assert.True(catalog.TitleInCatalog(" show 1 "));
        Assert.False(catalog.TitleInCatalog("Show 9"));

        var result = await catalog.Import([Free("SHOW 1 "), Free("New")], ShowKind.Song, Worship);

        Assert.Equal(["SHOW 1"], result.Skipped);
        Assert.Equal("New", OnDisk(Assert.Single(result.Imported))!.Title);
        Assert.Single(loaded.Shows, s => s.Title.Equals("Show 1", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task IMP_001_two_shows_with_one_title_in_a_batch_import_once()
    {
        var result = await catalog.Import([Free("Twice"), Free("twice")], ShowKind.Song, Worship);

        Assert.Single(result.Imported);
        Assert.Equal(["twice"], result.Skipped);
        Assert.True(catalog.TitleInCatalog("Twice"));
    }

    [Fact]
    public async Task IMP_001_a_show_with_no_slides_is_skipped()
    {
        var result = await catalog.Import([Free("Empty") with { Slides = [] }], ShowKind.Song, Worship);

        Assert.Empty(result.Imported);
        Assert.Equal(["Empty"], result.Skipped);
        Assert.Empty(changes);
    }

    [Fact]
    public async Task IMP_001_a_failed_save_is_reported_and_the_rest_carry_on()
    {
        var failing = New(new WrappedLibrary(lib.Library, shows => new FailingShows(shows, "Bad")));

        var result = await failing.Import([Free("Bad"), Free("Good")], ShowKind.Song, Worship);

        var failure = Assert.Single(result.Failed);
        Assert.Equal("Bad", failure.Title);
        Assert.Contains("disk is full", failure.Message, StringComparison.Ordinal);
        Assert.Equal("Good", OnDisk(Assert.Single(result.Imported))!.Title);
        Assert.False(failing.TitleInCatalog("Bad"));
        Assert.True(Assert.Single(changes).Shows.SetEquals(result.Imported));
    }

    [Theory]
    [InlineData(ShowKind.Song, CopyrightPlacement.FirstSlide)]
    [InlineData(ShowKind.Presentation, CopyrightPlacement.None)]
    public async Task IMP_001_kind_and_category_come_from_the_batch(ShowKind kind, CopyrightPlacement placement)
    {
        var result = await catalog.Import([Free("One")], kind, CategoryId);

        var show = OnDisk(Assert.Single(result.Imported))!;
        Assert.Equal(kind, show.Kind);
        Assert.Equal(CategoryId, show.CategoryId);
        Assert.Equal(placement, show.CopyrightPlacement);
        Assert.Null(show.DefaultTemplateId);
    }

    [Fact]
    public async Task IMP_001_CAT_008_imported_shows_carry_the_category_tag()
    {
        var tagged = Show(5, 1) with { Title = "Tagged", Tags = ["easyworship"] };
        lib.Elsewhere(tagged);
        loaded.Put(tagged);

        var result = await catalog.Import([Free("A"), Free("B", "Songs with Audio"), Free("C", null)], ShowKind.Song, Worship);

        Assert.Equal([["easyworship"], ["Songs with Audio"], []], result.Imported.Select(id => OnDisk(id)!.Tags.ToArray()));
    }

    [Fact]
    public async Task IMP_001_nothing_imported_reports_nothing()
    {
        var result = await catalog.Import([], ShowKind.Song, Worship);

        Assert.Empty(result.Imported);
        Assert.Empty(changes);
    }

    /// <summary>Reports at once on the calling thread (<see cref="Progress{T}"/> posts later).</summary>
    private sealed class SyncProgress(Action<int> report) : IProgress<int>
    {
        public void Report(int value) => report(value);
    }
}
