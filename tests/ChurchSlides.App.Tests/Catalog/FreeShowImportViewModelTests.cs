using System.Collections.Immutable;
using ChurchSlides.App.Catalog;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Import;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Text;
using ChurchSlides.Engine;
using ChurchSlides.Storage;

namespace ChurchSlides.App.Tests.Catalog;

/// <summary>The Import from FreeShow window (C10.8 decision 11; IMP-001, IMP-002) over a faked folder and import.</summary>
public sealed class FreeShowImportViewModelTests
{
    private static readonly Category Hymns = new() { Id = Id<Category>.New(), Name = "Hymns" };
    private static readonly Category Worship = new() { Id = Id<Category>.New(), Name = "Worship" };

    private readonly HashSet<string> inCatalog = new(StringComparer.OrdinalIgnoreCase) { "Old Song" };
    private readonly List<(string Folder, bool KeepEmphasis)> reads = [];
    private readonly List<(IReadOnlyList<FreeShowShow> Shows, ShowKind Kind, Id<Category> Category)> imports = [];
    private readonly List<string> log = [];
    private readonly Queue<string?> folders = new();
    private Func<IReadOnlyList<FreeShowShow>, ImportResult>? importResult;

    private static FreeShowShow Show(string title, string? category = "EasyWorship", int slides = 2) => new(
        title,
        category,
        [.. Enumerable.Range(0, slides).Select(_ => new ImportedSlide("Verse", null, false, RichText.Empty))],
        null);

    private static FreeShowFolderContents Contents(params FreeShowFile[] files) => new(
        [.. files],
        [.. files.Select(f => f.Show?.CategoryName).OfType<string>().Distinct().Order()]);

    private FreeShowFolderContents folder = Contents(
        new FreeShowFile("a.show", Show("Amazing Grace"), null),
        new FreeShowFile("b.show", Show("Old Song"), null),
        new FreeShowFile("c.show", null, FreeShowFolder.CantBeRead),
        new FreeShowFile("d.show", Show("Empty", slides: 0), null),
        new FreeShowFile("e.show", Show("Opening Slides", "CBC Liturgy", 3), null),
        new FreeShowFile("f.show", Show("Be Thou My Vision"), null));

    private FreeShowImportViewModel New() => new(
        [Hymns, Worship],
        Worship.Id,
        () => folders.Dequeue(),
        (path, keep) =>
        {
            reads.Add((path, keep));
            return folder;
        },
        inCatalog.Contains,
        (shows, kind, category, progress) =>
        {
            imports.Add((shows, kind, category));
            for (var i = 0; i < shows.Count; i++) progress.Report(i + 1);
            return Task.FromResult(importResult?.Invoke(shows) ?? new ImportResult([.. shows.Select(_ => Id<Show>.New())], [], []));
        },
        log.Add);

    private async Task<FreeShowImportViewModel> Chosen()
    {
        var vm = New();
        folders.Enqueue(@"C:\FreeShow");
        await vm.ChooseFolderAsync();
        return vm;
    }

    private static FreeShowImportRow Row(FreeShowImportViewModel vm, string title) => vm.Rows.Single(r => r.Title == title);

    [Fact]
    public async Task IMP_001_choosing_a_folder_lists_its_shows()
    {
        var vm = New();
        Assert.Empty(vm.Rows);
        folders.Enqueue(null); // cancelled
        await vm.ChooseFolderAsync();
        Assert.Empty(reads);

        folders.Enqueue(@"C:\FreeShow");
        await vm.ChooseFolderAsync();

        Assert.Equal(@"C:\FreeShow", vm.Folder);
        Assert.Equal([(@"C:\FreeShow", false)], reads);
        Assert.Equal(["Amazing Grace", "Old Song", "c.show", "Empty", "Opening Slides", "Be Thou My Vision"], vm.Rows.Select(r => r.Title));
        Assert.Equal([2, 2, 0, 0, 3, 2], vm.Rows.Select(r => r.Slides));
        Assert.Equal("EasyWorship", Row(vm, "Amazing Grace").CategoryName);
        Assert.Equal(vm.Rows, vm.VisibleRows);
        Assert.Equal("6 shows", vm.Status);
        Assert.Single(log, l => l.StartsWith("FreeShow read: 6 shows in ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task IMP_001_already_in_catalog_unreadable_and_empty_rows_cannot_be_ticked()
    {
        var vm = await Chosen();

        Assert.Equal(
            [null, FreeShowImportRow.AlreadyInCatalog, FreeShowFolder.CantBeRead, FreeShowImportRow.NoSlides, null, null],
            vm.Rows.Select(r => r.Note));
        foreach (var row in vm.Rows)
        {
            row.IsTicked = true;
            Assert.Equal(row.Note is null, row.IsTicked);
            Assert.Equal(row.Note is null, row.CanTick);
        }
        Assert.Equal("3 selected", vm.TickedText);
    }

    [Fact]
    public async Task IMP_001_the_category_filter_and_tick_all_act_on_visible_rows()
    {
        var vm = await Chosen();
        Assert.Equal([FreeShowImportViewModel.AllCategories, "CBC Liturgy", "EasyWorship"], vm.CategoryFilters);
        Assert.Equal(FreeShowImportViewModel.AllCategories, vm.CategoryFilter);
        Assert.Equal("0 selected", vm.TickedText);

        vm.CategoryFilter = "EasyWorship";
        Assert.Equal(["Amazing Grace", "Old Song", "Empty", "Be Thou My Vision"], vm.VisibleRows.Select(r => r.Title));
        vm.TickAllCommand.Execute(null);
        Assert.Equal(["Amazing Grace", "Be Thou My Vision"], vm.Rows.Where(r => r.IsTicked).Select(r => r.Title));
        Assert.Equal("2 selected", vm.TickedText);

        vm.CategoryFilter = "CBC Liturgy";
        vm.TickAllCommand.Execute(null);
        Assert.Equal("3 selected", vm.TickedText);
        vm.UntickAllCommand.Execute(null);
        Assert.Equal(["Amazing Grace", "Be Thou My Vision"], vm.Rows.Where(r => r.IsTicked).Select(r => r.Title));

        vm.CategoryFilter = FreeShowImportViewModel.AllCategories;
        Assert.Equal(6, vm.VisibleRows.Count);
        vm.UntickAllCommand.Execute(null);
        Assert.Equal("0 selected", vm.TickedText);
    }

    [Fact]
    public async Task IMP_001_import_is_greyed_with_nothing_ticked()
    {
        var vm = New();
        Assert.False(vm.ImportCommand.CanExecute(null));
        Assert.Equal(FreeShowImportViewModel.NothingTickedReason, vm.ImportReason);

        folders.Enqueue(@"C:\FreeShow");
        await vm.ChooseFolderAsync();
        Assert.False(vm.ImportCommand.CanExecute(null));

        Row(vm, "Amazing Grace").IsTicked = true;
        Assert.True(vm.ImportCommand.CanExecute(null));
        Assert.Null(vm.ImportReason);
    }

    [Fact]
    public void IMP_001_category_is_preset_like_new_song()
    {
        var vm = New();
        Assert.Equal(Worship, vm.Category);
        Assert.True(vm.IsSong);
        Assert.Equal(ShowKind.Song, vm.Kind);
        vm.IsPresentation = true;
        Assert.Equal(ShowKind.Presentation, vm.Kind);
    }

    [Fact]
    public async Task IMP_001_import_reports_and_refreshes_the_flags()
    {
        var vm = await Chosen();
        vm.TickAllCommand.Execute(null);
        vm.IsPresentation = true;
        vm.Category = Hymns;
        importResult = shows =>
        {
            foreach (var show in shows.Take(2)) inCatalog.Add(show.Title); // imported meanwhile
            return new ImportResult([Id<Show>.New()], ["Opening Slides"], [new ImportFailure("Be Thou My Vision", "Disk full")]);
        };

        await vm.ImportAsync();

        var (shows, kind, category) = Assert.Single(imports);
        Assert.Equal(["Amazing Grace", "Opening Slides", "Be Thou My Vision"], shows.Select(s => s.Title));
        Assert.Equal(ShowKind.Presentation, kind);
        Assert.Equal(Hymns.Id, category);
        Assert.Equal("1 imported, 1 skipped: already in the Catalog, 1 couldn't be saved: Be Thou My Vision", vm.Status);
        Assert.Contains("FreeShow import: 1 imported, 1 skipped, 1 failed", log);
        Assert.Contains(log, l => l.Contains("Be Thou My Vision", StringComparison.Ordinal) && l.Contains("Disk full", StringComparison.Ordinal));

        Assert.Equal(FreeShowImportRow.AlreadyInCatalog, Row(vm, "Amazing Grace").Note);
        Assert.Equal(FreeShowImportRow.AlreadyInCatalog, Row(vm, "Opening Slides").Note);
        Assert.Null(Row(vm, "Be Thou My Vision").Note);
        Assert.Equal(["Be Thou My Vision"], vm.Rows.Where(r => r.IsTicked).Select(r => r.Title));
        Assert.Equal("1 selected", vm.TickedText);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task IMP_001_import_shows_its_progress_and_is_busy_meanwhile()
    {
        var vm = await Chosen();
        Row(vm, "Amazing Grace").IsTicked = true;
        var seen = new List<(bool Busy, string Status)>();
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.Status)) seen.Add((vm.IsBusy, vm.Status));
        };

        await vm.ImportAsync();

        Assert.Contains((true, "Importing 0 of 1…"), seen);
        Assert.Equal("1 imported", vm.Status);
    }

    [Fact]
    public async Task IMP_002_keep_bold_and_italic_reaches_the_import()
    {
        var vm = await Chosen();
        Row(vm, "Opening Slides").IsTicked = true;
        var emphasized = Show("Opening Slides", "CBC Liturgy", 3);
        vm.KeepEmphasis = true;
        folder = Contents(new FreeShowFile("e.show", emphasized, null));

        await vm.ImportAsync();

        Assert.Equal((@"C:\FreeShow", true), reads[^1]);
        Assert.Same(emphasized, Assert.Single(Assert.Single(imports).Shows));
    }

    [Fact]
    public async Task IMP_001_a_folder_that_cannot_be_read_says_so()
    {
        var throwing = new FreeShowImportViewModel(
            [Hymns], Hymns.Id, () => @"C:\Locked", (_, _) => throw new UnauthorizedAccessException("Access denied."),
            inCatalog.Contains, (_, _, _, _) => throw new InvalidOperationException(), log.Add);

        await throwing.ChooseFolderAsync();

        Assert.Empty(throwing.Rows);
        Assert.Equal("Can't read that folder: Access denied.", throwing.Status);
    }
}
