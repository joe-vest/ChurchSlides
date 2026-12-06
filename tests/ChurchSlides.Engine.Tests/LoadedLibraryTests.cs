using ChurchSlides.Domain.Model;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>The in-memory Library the app presents from (C2.2a), kept current from watcher updates (LIB-007).</summary>
public class LoadedLibraryTests
{
    private static readonly DateOnly Day = new(2026, 12, 6);

    private static TestLibrary Standard() => new TestLibrary().With(
        Template(),
        Settings(TransitionKind.Cut),
        new CategoryList { Categories = [new Category { Id = CategoryId, Name = "Hymns" }, BuiltInCategories.Scripture] },
        Show(10, 1, 2),
        Show(11, 3),
        Service(1, Day, Ref(100, 10)),
        Service(2, Day.AddDays(7), Ref(100, 11)),
        Service(3, Day.AddDays(-7)));

    [Fact]
    public void LIB_007_load_reads_every_kind()
    {
        using var lib = Standard();

        var loaded = LoadedLibrary.Load(lib.Library);

        Assert.Equal("Show 10", loaded.FindShow(I<Show>(10))?.Title);
        Assert.Equal("Show 11", loaded.FindShow(I<Show>(11))?.Title);
        Assert.Equal(3, loaded.Services.Count);
        Assert.True(loaded.TemplateSet.Templates.ContainsKey(TemplateId));
        Assert.True(loaded.TemplateSet.Categories.ContainsKey(CategoryId));
        Assert.True(loaded.TemplateSet.Categories.ContainsKey(BuiltInCategories.ScriptureId));
        Assert.Equal(TransitionKind.Cut, loaded.Settings.Transition);
    }

    [Fact]
    public void LIVE_004_services_are_listed_newest_date_first()
    {
        using var lib = Standard();

        var loaded = LoadedLibrary.Load(lib.Library);

        Assert.Equal([2, 1, 3], loaded.Services.Select(s => N(s.Id)));
        Assert.Equal("Service 1", loaded.FindService(I<Service>(1))?.Name);
    }

    [Fact]
    public void LIB_007_a_changed_show_is_reloaded_and_reported()
    {
        using var lib = Standard();
        var loaded = LoadedLibrary.Load(lib.Library);
        lib.Library.Monitor.Scan();
        lib.Elsewhere(Show(10, 1, 2) with { Title = "Renamed" });
        var update = lib.Library.Monitor.Rescan();

        var changes = loaded.Apply(update, lib.Library);

        Assert.Equal("Renamed", loaded.FindShow(I<Show>(10))?.Title);
        Assert.Equal([I<Show>(10)], changes.Shows);
        Assert.Empty(changes.Services);
        Assert.False(changes.Templates || changes.Categories || changes.Settings);
    }

    [Fact]
    public void LIVE_040_put_takes_our_own_saved_show_and_shows_are_listed_by_title()
    {
        using var lib = Standard();
        var loaded = LoadedLibrary.Load(lib.Library);

        loaded.Put(Show(10, 1, 2) with { Title = "A first" });
        loaded.Put(Show(12, 4) with { Title = "B new copy" });

        Assert.Equal("A first", loaded.FindShow(I<Show>(10))?.Title);
        Assert.Equal(["A first", "B new copy", "Show 11"], loaded.Shows.Select(s => s.Title));
    }

    [Fact]
    public void SVC_026_a_removed_show_is_gone_from_find_show()
    {
        using var lib = Standard();
        var loaded = LoadedLibrary.Load(lib.Library);
        lib.Library.Monitor.Scan();
        File.Delete(Path.Combine(lib.Library.Layout.ShowsFolder, I<Show>(11) + ".json"));

        var changes = loaded.Apply(lib.Library.Monitor.Rescan(), lib.Library);

        Assert.Null(loaded.FindShow(I<Show>(11)));
        Assert.Equal([I<Show>(11)], changes.Shows);
    }

    [Fact]
    public void LIB_007_services_templates_and_settings_changes_are_reloaded_and_reported()
    {
        using var lib = Standard();
        var loaded = LoadedLibrary.Load(lib.Library);
        lib.Library.Monitor.Scan();
        lib.Elsewhere(
            Service(3, Day.AddDays(30)),
            Template() with { Name = "Changed" },
            Settings(TransitionKind.Crossfade, 500));
        File.Delete(Path.Combine(lib.Library.Layout.ServicesFolder, I<Service>(1) + ".json"));

        var changes = loaded.Apply(lib.Library.Monitor.Rescan(), lib.Library);

        Assert.Equal([3, 2], loaded.Services.Select(s => N(s.Id)));
        Assert.Null(loaded.FindService(I<Service>(1)));
        Assert.Equal("Changed", loaded.TemplateSet.Templates[TemplateId].Name);
        Assert.Equal(500, loaded.Settings.CrossfadeMilliseconds);
        Assert.Equal([1, 3], changes.Services.Select(N).Order());
        Assert.True(changes.Templates);
        Assert.True(changes.Settings);
        Assert.False(changes.IsEmpty);
    }

    [Fact]
    public void LIB_009_an_unavailable_library_keeps_everything_in_memory()
    {
        using var lib = Standard();
        var loaded = LoadedLibrary.Load(lib.Library);

        var changes = loaded.Apply(new([], [], ProblemsChanged: false, Unavailable: true), lib.Library);

        Assert.True(changes.IsEmpty);
        Assert.NotNull(loaded.FindShow(I<Show>(10)));
        Assert.Equal(3, loaded.Services.Count);
    }

    // ---- C7.1b: Bibles (LIB-007, SCR-004) ----

    private static Bible Bible(int n, string name, string abbreviation) =>
        new() { Id = I<Bible>(n), Name = name, Abbreviation = abbreviation };

    [Fact]
    public void SCR_004_load_reads_the_bibles_listed_by_name()
    {
        using var lib = Standard().With(Bible(20, "New King James Version", "NKJV"), Bible(21, "English Standard Version", "ESV"));

        var loaded = LoadedLibrary.Load(lib.Library);

        Assert.Equal(["ESV", "NKJV"], loaded.Bibles.Select(b => b.Abbreviation));
        Assert.Equal("NKJV", loaded.FindBible(I<Bible>(20))?.Abbreviation);
        Assert.Null(loaded.FindBible(I<Bible>(22)));
    }

    [Fact]
    public void LIB_007_another_machines_new_changed_and_removed_bibles_are_applied_and_reported()
    {
        using var lib = Standard().With(Bible(20, "New King James Version", "NKJV"));
        var loaded = LoadedLibrary.Load(lib.Library);
        lib.Library.Monitor.Scan();

        lib.Elsewhere(Bible(21, "English Standard Version", "ESV"), Bible(20, "NKJV", "NKJV"));
        var changes = loaded.Apply(lib.Library.Monitor.Rescan(), lib.Library);

        Assert.True(changes.Bibles);
        Assert.False(changes.IsEmpty);
        Assert.Equal(["English Standard Version", "NKJV"], loaded.Bibles.Select(b => b.Name));

        File.Delete(Path.Combine(lib.Root, "bibles", $"{I<Bible>(21)}.json"));
        changes = loaded.Apply(lib.Library.Monitor.Rescan(), lib.Library);

        Assert.True(changes.Bibles);
        Assert.Equal(["NKJV"], loaded.Bibles.Select(b => b.Name));
    }

    [Fact]
    public void SCR_004_put_takes_our_own_imported_or_saved_bible()
    {
        using var lib = Standard();
        var loaded = LoadedLibrary.Load(lib.Library);

        loaded.Put(Bible(20, "NKJV", "NKJV"));
        loaded.Put(Bible(21, "ESV", "ESV"));
        loaded.Put(Bible(20, "New King James Version", "NKJV"));

        Assert.Equal(["ESV", "New King James Version"], loaded.Bibles.Select(b => b.Name));
        Assert.True(LibraryChanges.OwnBibles().Bibles);
        Assert.True(LibraryChanges.OwnBibles().IsOwn);
    }
}
