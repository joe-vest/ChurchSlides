using System.Diagnostics;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Ccli;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.App.Catalog;

/// <summary>
/// The Catalog window (C2.4 decisions 2-7; CAT-007): the search and the buttons, each through
/// <see cref="CatalogOperations"/>. A Show open in an editor is changed there, not here (decision 6). The list follows
/// every Library change, ours included (decision 16), through <see cref="OnLibraryChanged"/>. The usage figures (CAT-009)
/// are read by <see cref="LoadUsageAsync"/> when the window opens and follow this computer's Live logs through
/// <see cref="OnUsageLogSaved"/> (C10.4 decision 6). Use on the UI thread.
/// </summary>
public sealed class CatalogViewModel : ObservableObject
{
    private readonly LoadedLibrary loaded;
    private readonly CatalogOperations operations;
    private readonly ICatalogPrompts prompts;
    private readonly Func<Id<Show>, bool> isOpenInEditor;
    private readonly Action<Id<Show>> openEditor;
    private readonly IRelayCommand[] needSelection;
    private readonly IUsageLogRepository usageLogs;
    private readonly IClock clock;
    private readonly Action<string> log;
    private readonly Dictionary<Id<Service>, ServiceUsageLog> logsByService = [];
    private readonly Dictionary<Id<Service>, ServiceUsageLog> savedHere = []; // since the window opened, newer than any file read
    private bool usageRead;

    /// <param name="openEditor">Opens the Show in its editor, or brings that editor forward.</param>
    /// <param name="log">Writes a line to app.log.</param>
    public CatalogViewModel(
        LoadedLibrary loaded,
        ICatalogSearch search,
        CatalogOperations operations,
        ICatalogPrompts prompts,
        Func<Id<Show>, bool> isOpenInEditor,
        Action<Id<Show>> openEditor,
        IUsageLogRepository usageLogs,
        IClock clock,
        Action<string> log)
    {
        this.usageLogs = usageLogs;
        this.clock = clock;
        this.log = log;
        this.loaded = loaded;
        this.operations = operations;
        this.prompts = prompts;
        this.isOpenInEditor = isOpenInEditor;
        this.openEditor = openEditor;
        Search = new ShowSearchViewModel(search, () => loaded.Categories, loaded.FindShow, usageColumns: true);

        NewSongCommand = new RelayCommand(() => New(ShowKind.Song, "New Song"));
        NewPresentationCommand = new RelayCommand(() => New(ShowKind.Presentation, "New Presentation"));
        NewFromTextCommand = new RelayCommand(NewFromText);
        ImportFreeShowCommand = new RelayCommand(ImportFreeShow);
        EditCommand = new RelayCommand(() => WithSelected(openEditor), HasSelection);
        DuplicateCommand = new RelayCommand(() => WithSelected(Duplicate), HasSelection);
        RenameCommand = new RelayCommand(() => WithClosed(Rename), HasSelection);
        ChangeCategoryCommand = new RelayCommand(() => WithClosed(ChangeCategory), HasSelection);
        DeleteCommand = new RelayCommand(() => WithClosed(Delete), HasSelection);
        CategoriesCommand = new RelayCommand(() => CategoriesRequested?.Invoke());
        needSelection = [EditCommand, DuplicateCommand, RenameCommand, ChangeCategoryCommand, DeleteCommand];

        Search.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ShowSearchViewModel.Selected))
                foreach (var command in needSelection) command.NotifyCanExecuteChanged();
        };
    }

    public ShowSearchViewModel Search { get; }

    public IRelayCommand NewSongCommand { get; }
    public IRelayCommand NewPresentationCommand { get; }

    /// <summary>New Show from text… (IMP-003): raises <see cref="NewFromTextRequested"/>, then opens the Show it made.</summary>
    public IRelayCommand NewFromTextCommand { get; }

    /// <summary>Import from FreeShow… (IMP-001): raises <see cref="ImportFreeShowRequested"/>.</summary>
    public IRelayCommand ImportFreeShowCommand { get; }

    /// <summary>Also double-click and Enter (decision 2).</summary>
    public IRelayCommand EditCommand { get; }
    public IRelayCommand DuplicateCommand { get; }
    public IRelayCommand RenameCommand { get; }
    public IRelayCommand ChangeCategoryCommand { get; }
    public IRelayCommand DeleteCommand { get; }
    public IRelayCommand CategoriesCommand { get; }

    /// <summary>The window shows the dialog modally and returns when it has closed.</summary>
    public event Action<NewShowFromTextViewModel>? NewFromTextRequested;

    /// <summary>The window shows the Import from FreeShow window modally.</summary>
    public event Action<FreeShowImportViewModel>? ImportFreeShowRequested;

    /// <summary>Categories…: the window opens the dialog over a <see cref="NewCategories"/>.</summary>
    public event Action? CategoriesRequested;

    /// <summary>Raised after each Library change, once the list is refreshed (an open Categories dialog follows it).</summary>
    public event Action? Refreshed;

    public CategoriesViewModel NewCategories() => new(loaded, operations, prompts);

    /// <summary>
    /// C10.7 decisions 9-10: the dialog's Category is preset as New Song's; its Create saves the Show and reveals it (a
    /// failure is reported and the dialog stays open). The Show Editor opens once the dialog has closed, so it ends on top.
    /// </summary>
    private void NewFromText()
    {
        Id<Show>? created = null;
        var dialog = new NewShowFromTextViewModel(loaded.Categories, NewPreset(), d =>
        {
            var result = operations.CreateFromText(d.Title, d.Kind, d.Category!.Id, d.Parsed);
            if (Report(result, d.Title.Trim()) is not { ShowId: { } id }) return false;
            Search.Reveal(id);
            created = id;
            return true;
        });
        NewFromTextRequested?.Invoke(dialog);
        if (created is { } show) openEditor(show);
    }

    /// <summary>C10.8 decision 11: Category preset as New Song's; the imported Shows reach the list as our own change.</summary>
    private void ImportFreeShow() => ImportFreeShowRequested?.Invoke(new FreeShowImportViewModel(
        loaded.Categories,
        NewPreset(),
        () => prompts.ChooseFolder("Choose FreeShow's data folder"),
        FreeShowFolder.Read,
        operations.TitleInCatalog,
        (shows, kind, category, progress) => operations.Import(shows, kind, category, progress),
        log));

    public void OnLibraryChanged()
    {
        Search.Refresh();
        Refreshed?.Invoke();
    }

    /// <summary>
    /// Reads every usage log on a background task (C10.4 decision 6); the columns stay blank until then. A log this
    /// computer saved meanwhile wins over the file read.
    /// </summary>
    public async Task LoadUsageAsync()
    {
        UsageLogLoad read;
        TimeSpan elapsed;
        try
        {
            (read, elapsed) = await Task.Run(() =>
            {
                var watch = Stopwatch.StartNew();
                return (usageLogs.LoadAll(), watch.Elapsed);
            });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log($"Usage figures: not read ({e.Message})."); // the columns stay blank
            return;
        }
        log(string.Create(CultureInfo.InvariantCulture, $"Usage figures: {read.Logs.Count} logs in {elapsed.TotalMilliseconds:F0} ms"));

        logsByService.Clear();
        foreach (var file in read.Logs) logsByService[file.ServiceId] = file;
        foreach (var (id, saved) in savedHere) logsByService[id] = saved;
        usageRead = true;
        Recount();
    }

    /// <summary>This computer wrote a Service's log while Live: it replaces that Service's log in the figures.</summary>
    public void OnUsageLogSaved(ServiceUsageLog saved)
    {
        savedHere[saved.ServiceId] = saved;
        logsByService[saved.ServiceId] = saved;
        if (usageRead) Recount();
    }

    private void Recount() =>
        Search.SetUsage(UsageStatistics.Figures(logsByService.Values, DateOnly.FromDateTime(clock.Now.DateTime)));

    private bool HasSelection() => Search.Selected is not null;

    private void WithSelected(Action<Id<Show>> action)
    {
        if (Search.Selected is { } row) action(row.ShowId);
    }

    /// <summary>Decision 6: a Show open in an editor is changed there, so its editor comes forward instead.</summary>
    private void WithClosed(Action<ShowSearchRow> action)
    {
        if (Search.Selected is not { } row) return;
        if (isOpenInEditor(row.ShowId))
        {
            prompts.ShowError(CatalogOperations.OpenInEditorReason);
            openEditor(row.ShowId);
            return;
        }
        action(row);
    }

    /// <summary>Decision 4: preset to the Category filter, else the first Category by name; saved at once, then opened.</summary>
    private void New(ShowKind kind, string heading)
    {
        if (prompts.AskNewShow(heading, loaded.Categories, NewPreset()) is not { } answer) return;
        if (Report(operations.Create(answer.Title, kind, answer.CategoryId), answer.Title) is { ShowId: { } id })
        {
            Search.Reveal(id);
            openEditor(id);
        }
    }

    private Id<Category> NewPreset() => Search.Category.Id ?? loaded.Categories[0].Id;

    private void Duplicate(Id<Show> id)
    {
        var title = loaded.FindShow(id)?.Title ?? "";
        if (Report(operations.Duplicate(id), title) is { ShowId: { } copy }) Search.Reveal(copy);
    }

    private void Rename(ShowSearchRow row)
    {
        if (prompts.AskText("New title:", row.Title) is { } title)
            Report(operations.Rename(row.ShowId, title), row.Title);
    }

    private void ChangeCategory(ShowSearchRow row)
    {
        var current = loaded.FindShow(row.ShowId)?.CategoryId;
        if (prompts.AskCategory($"Category for \"{row.Title}\":", loaded.Categories, current) is { } category)
            Report(operations.Recategorize(row.ShowId, category), row.Title);
    }

    /// <summary>Decision 7: the question lists every Service and Service Template that refers to the Show.</summary>
    private void Delete(ShowSearchRow row)
    {
        if (prompts.Confirm(DeleteQuestion(row.Title, operations.UsageOf(row.ShowId)), "Delete"))
            Report(operations.Delete(row.ShowId), row.Title);
    }

    private static string DeleteQuestion(string title, ShowUsage usage)
    {
        var text = new StringBuilder($"Delete \"{title}\"?");
        if (!usage.IsEmpty)
        {
            text.Append("\n\nThese refer to it and will show it as missing:");
            foreach (var service in usage.Services)
                text.Append(CultureInfo.CurrentCulture, $"\n• {service.Name} ({service.Date:d MMM yyyy})");
            foreach (var template in usage.ServiceTemplates)
                text.Append(CultureInfo.CurrentCulture, $"\n• Service Template: {template.Name}");
        }
        return text.Append("\n\nThis can't be undone in ChurchSlides.").ToString();
    }

    private CatalogResult.Done? Report(CatalogResult result, string title) => Report(prompts, result, $"\"{title}\"");

    /// <summary>Tells the operator what went wrong. The Done result when it worked.</summary>
    /// <param name="what">What may have changed elsewhere, as the start of a sentence.</param>
    internal static CatalogResult.Done? Report(ICatalogPrompts prompts, CatalogResult result, string what)
    {
        switch (result)
        {
            case CatalogResult.Done done:
                return done;
            case CatalogResult.ChangedElsewhere:
                prompts.ShowError($"{what} was changed or deleted elsewhere. The list shows the latest; try again.");
                break;
            case CatalogResult.Refused refused:
                prompts.ShowError(refused.Reason);
                break;
            case CatalogResult.Failed failed:
                prompts.ShowError(failed.Message);
                break;
        }
        return null;
    }
}
