using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Import;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Storage;

namespace ChurchSlides.App.Catalog;

/// <summary>One show in the list (C10.8 decision 11): ticked to import, unless its note says why it can't be.</summary>
public sealed class FreeShowImportRow : ObservableObject
{
    public const string AlreadyInCatalog = "Already in the Catalog";
    public const string NoSlides = "No slides";

    private readonly string? problem;
    private string? note;
    private bool isTicked;

    public FreeShowImportRow(FreeShowFile file, bool inCatalog)
    {
        FileName = file.FileName;
        Show = file.Show;
        problem = file.Problem ?? (file.Show is { Slides.IsEmpty: true } ? NoSlides : null);
        note = problem ?? (inCatalog ? AlreadyInCatalog : null);
    }

    public string FileName { get; }

    /// <summary>Null when the file can't be read.</summary>
    public FreeShowShow? Show { get; }

    public string Title => Show?.Title.Trim() ?? FileName;

    public int Slides => Show?.Slides.Length ?? 0;

    public string CategoryName => Show?.CategoryName ?? "";

    /// <summary>Already in the Catalog, No slides or Can't be read; null for a show that can be ticked.</summary>
    public string? Note
    {
        get => note;
        private set
        {
            if (!SetProperty(ref note, value)) return;
            OnPropertyChanged(nameof(CanTick));
            if (value is not null) IsTicked = false;
        }
    }

    public bool CanTick => Note is null;

    public bool IsTicked
    {
        get => isTicked;
        set => SetProperty(ref isTicked, value && CanTick);
    }

    internal void Recheck(bool inCatalog) => Note = problem ?? (inCatalog ? AlreadyInCatalog : null);
}

/// <summary>
/// Import from FreeShow (IMP-001, IMP-002; C10.8 decisions 1, 9-12): choose FreeShow's data folder, tick shows (the
/// FreeShow category filter and Tick all / Untick all act on the visible rows), choose Kind, Category and Keep bold and
/// italic, and Import. The folder is read and the Shows saved off the UI thread; the window stays open for the next
/// batch, the flags refreshed. Use on the UI thread.
/// </summary>
public sealed class FreeShowImportViewModel : ObservableObject
{
    public const string AllCategories = "All";
    public const string NothingTickedReason = "Select the shows to import.";

    private readonly Func<string?> chooseFolder;
    private readonly Func<string, bool, FreeShowFolderContents> read;
    private readonly Func<string, bool> titleInCatalog;
    private readonly Func<IReadOnlyList<FreeShowShow>, ShowKind, Id<Category>, IProgress<int>, Task<ImportResult>> import;
    private readonly Action<string> log;

    private string? folder;
    private string categoryFilter = AllCategories;
    private bool isSong = true;
    private Category? category;
    private bool keepEmphasis;
    private bool isBusy;
    private string status = "";

    /// <param name="chooseFolder">Asks for FreeShow's data folder; null when cancelled.</param>
    /// <param name="read">Reads a folder (<see cref="FreeShowFolder.Read"/>); called off the UI thread.</param>
    /// <param name="import">Saves the shows (<see cref="CatalogOperations.Import"/>).</param>
    /// <param name="log">Writes a line to app.log.</param>
    public FreeShowImportViewModel(
        IReadOnlyList<Category> categories,
        Id<Category> preset,
        Func<string?> chooseFolder,
        Func<string, bool, FreeShowFolderContents> read,
        Func<string, bool> titleInCatalog,
        Func<IReadOnlyList<FreeShowShow>, ShowKind, Id<Category>, IProgress<int>, Task<ImportResult>> import,
        Action<string> log)
    {
        this.chooseFolder = chooseFolder;
        this.read = read;
        this.titleInCatalog = titleInCatalog;
        this.import = import;
        this.log = log;
        Categories = categories;
        category = categories.FirstOrDefault(c => c.Id == preset) ?? categories.FirstOrDefault();
        ChooseFolderCommand = new AsyncRelayCommand(ChooseFolderAsync, () => !IsBusy);
        TickAllCommand = new RelayCommand(() => TickVisible(true));
        UntickAllCommand = new RelayCommand(() => TickVisible(false));
        ImportCommand = new AsyncRelayCommand(ImportAsync, () => CanImport);
    }

    public IReadOnlyList<Category> Categories { get; }

    public string? Folder
    {
        get => folder;
        private set => SetProperty(ref folder, value);
    }

    public ObservableCollection<FreeShowImportRow> Rows { get; } = [];

    /// <summary>The rows the FreeShow category filter shows.</summary>
    public ObservableCollection<FreeShowImportRow> VisibleRows { get; } = [];

    /// <summary>All, then the FreeShow categories the shows use.</summary>
    public ObservableCollection<string> CategoryFilters { get; } = [AllCategories];

    public string CategoryFilter
    {
        get => categoryFilter;
        set
        {
            if (SetProperty(ref categoryFilter, value ?? AllCategories)) Filter();
        }
    }

    public bool IsSong
    {
        get => isSong;
        set
        {
            if (!SetProperty(ref isSong, value)) return;
            OnPropertyChanged(nameof(IsPresentation));
            OnPropertyChanged(nameof(Kind));
        }
    }

    public bool IsPresentation
    {
        get => !isSong;
        set => IsSong = !value;
    }

    public ShowKind Kind => IsSong ? ShowKind.Song : ShowKind.Presentation;

    public Category? Category
    {
        get => category;
        set
        {
            if (SetProperty(ref category, value)) Changed();
        }
    }

    /// <summary>IMP-002: off, the imported text is plain; on, bold and italic are kept.</summary>
    public bool KeepEmphasis
    {
        get => keepEmphasis;
        set => SetProperty(ref keepEmphasis, value);
    }

    /// <summary>Reading or importing: the buttons are greyed and the window can't close.</summary>
    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            if (!SetProperty(ref isBusy, value)) return;
            ChooseFolderCommand.NotifyCanExecuteChanged();
            Changed();
        }
    }

    /// <summary>How many shows were read, the import's progress, or what the last import did.</summary>
    public string Status
    {
        get => status;
        private set => SetProperty(ref status, value);
    }

    public int TickedCount => Rows.Count(r => r.IsTicked);

    public string TickedText => $"{TickedCount} selected";

    /// <summary>Why Import is greyed (its tooltip), or null.</summary>
    public string? ImportReason => TickedCount == 0 ? NothingTickedReason : null;

    public bool CanImport => ImportReason is null && Category is not null && !IsBusy;

    public IAsyncRelayCommand ChooseFolderCommand { get; }
    public IRelayCommand TickAllCommand { get; }
    public IRelayCommand UntickAllCommand { get; }
    public IAsyncRelayCommand ImportCommand { get; }

    /// <summary>Decision 1: asks for the folder and lists its shows, read off the UI thread.</summary>
    public async Task ChooseFolderAsync()
    {
        if (IsBusy || chooseFolder() is not { } chosen) return;
        Folder = chosen;
        IsBusy = true;
        Status = "Reading…";
        try
        {
            var watch = Stopwatch.StartNew();
            var contents = await Task.Run(() => read(chosen, false));
            log(string.Create(CultureInfo.InvariantCulture, $"FreeShow read: {contents.Shows.Length} shows in {watch.ElapsedMilliseconds} ms"));
            List(contents);
            Status = contents.Shows.Length == 1 ? "1 show" : $"{contents.Shows.Length} shows";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            List(new FreeShowFolderContents([], []));
            Status = $"Can't read that folder: {e.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Decisions 9-12: imports every ticked show (hidden by the filter or not) with the batch's Kind and Category, then
    /// reports once and refreshes the flags. With Keep bold and italic the folder is read again keeping them, since the
    /// list was read plain.
    /// </summary>
    public async Task ImportAsync()
    {
        if (!CanImport || Folder is not { } path) return;
        var ticked = Rows.Where(r => r.IsTicked).ToList();
        IsBusy = true;
        Status = $"Importing 0 of {ticked.Count}…";
        try
        {
            var shows = ticked.Select(r => r.Show!).ToList();
            if (KeepEmphasis)
            {
                var emphasized = await Task.Run(() => read(path, true));
                var byFile = emphasized.Shows.Where(f => f.Show is not null).ToDictionary(f => f.FileName, f => f.Show!, StringComparer.OrdinalIgnoreCase);
                shows = [.. ticked.Select(r => byFile.GetValueOrDefault(r.FileName) ?? r.Show!)];
            }

            var gate = new object();
            var open = true; // a report arriving after the import ended is dropped
            var progress = new Reporter(done =>
            {
                lock (gate)
                    if (open) Status = $"Importing {done} of {ticked.Count}…";
            }, SynchronizationContext.Current);
            var result = await import(shows, Kind, Category!.Id, progress);
            lock (gate) open = false;
            Report(result);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Status = $"Can't read that folder: {e.Message}";
        }
        finally
        {
            IsBusy = false;
            foreach (var row in Rows) row.Recheck(row.Show is { } show && titleInCatalog(show.Title));
        }
    }

    private void Report(ImportResult result)
    {
        log(string.Create(CultureInfo.InvariantCulture,
            $"FreeShow import: {result.Imported.Count} imported, {result.Skipped.Count} skipped, {result.Failed.Count} failed"));
        foreach (var failure in result.Failed) log($"FreeShow import: \"{failure.Title}\" not saved ({failure.Message})");

        var parts = new List<string> { $"{result.Imported.Count} imported" };
        if (result.Skipped.Count > 0) parts.Add($"{result.Skipped.Count} skipped: already in the Catalog");
        if (result.Failed.Count > 0) parts.Add($"{result.Failed.Count} couldn't be saved: {string.Join(", ", result.Failed.Select(f => f.Title))}");
        Status = string.Join(", ", parts);
    }

    private void List(FreeShowFolderContents contents)
    {
        foreach (var row in Rows) row.PropertyChanged -= RowChanged;
        Rows.Clear();
        foreach (var file in contents.Shows)
        {
            var row = new FreeShowImportRow(file, file.Show is { } show && titleInCatalog(show.Title));
            row.PropertyChanged += RowChanged;
            Rows.Add(row);
        }

        CategoryFilters.Clear();
        CategoryFilters.Add(AllCategories);
        foreach (var name in contents.CategoryNames) CategoryFilters.Add(name);
        categoryFilter = AllCategories;
        OnPropertyChanged(nameof(CategoryFilter));
        Filter();
        Changed();
    }

    private void Filter()
    {
        VisibleRows.Clear();
        foreach (var row in Rows)
            if (CategoryFilter == AllCategories || string.Equals(row.CategoryName, CategoryFilter, StringComparison.OrdinalIgnoreCase))
                VisibleRows.Add(row);
    }

    private void TickVisible(bool ticked)
    {
        foreach (var row in VisibleRows) row.IsTicked = ticked;
    }

    private void RowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FreeShowImportRow.IsTicked)) Changed();
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(TickedCount));
        OnPropertyChanged(nameof(TickedText));
        OnPropertyChanged(nameof(ImportReason));
        OnPropertyChanged(nameof(CanImport));
        ImportCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Progress that reaches the UI thread in order (straight through when there is no context, as in tests).</summary>
    private sealed class Reporter(Action<int> report, SynchronizationContext? context) : IProgress<int>
    {
        public void Report(int value)
        {
            if (context is null) report(value);
            else context.Post(_ => report(value), null);
        }
    }
}
