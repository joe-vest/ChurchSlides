using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.App.Catalog;

/// <summary>
/// The Catalog window (C2.4 decisions 2-7; CAT-007): the search and the buttons, each through
/// <see cref="CatalogOperations"/>. A Show open in an editor is changed there, not here (decision 6). The list follows
/// every Library change, ours included (decision 16), through <see cref="OnLibraryChanged"/>. Use on the UI thread.
/// </summary>
public sealed class CatalogViewModel : ObservableObject
{
    private readonly LoadedLibrary loaded;
    private readonly CatalogOperations operations;
    private readonly ICatalogPrompts prompts;
    private readonly Func<Id<Show>, bool> isOpenInEditor;
    private readonly Action<Id<Show>> openEditor;
    private readonly IRelayCommand[] needSelection;

    /// <param name="openEditor">Opens the Show in its editor, or brings that editor forward.</param>
    public CatalogViewModel(
        LoadedLibrary loaded,
        ICatalogSearch search,
        CatalogOperations operations,
        ICatalogPrompts prompts,
        Func<Id<Show>, bool> isOpenInEditor,
        Action<Id<Show>> openEditor)
    {
        this.loaded = loaded;
        this.operations = operations;
        this.prompts = prompts;
        this.isOpenInEditor = isOpenInEditor;
        this.openEditor = openEditor;
        Search = new ShowSearchViewModel(search, () => loaded.Categories, loaded.FindShow);

        NewSongCommand = new RelayCommand(() => New(ShowKind.Song, "New Song"));
        NewPresentationCommand = new RelayCommand(() => New(ShowKind.Presentation, "New Presentation"));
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

    /// <summary>Also double-click and Enter (decision 2).</summary>
    public IRelayCommand EditCommand { get; }
    public IRelayCommand DuplicateCommand { get; }
    public IRelayCommand RenameCommand { get; }
    public IRelayCommand ChangeCategoryCommand { get; }
    public IRelayCommand DeleteCommand { get; }
    public IRelayCommand CategoriesCommand { get; }

    /// <summary>Categories…: the window opens the dialog over a <see cref="NewCategories"/>.</summary>
    public event Action? CategoriesRequested;

    /// <summary>Raised after each Library change, once the list is refreshed (an open Categories dialog follows it).</summary>
    public event Action? Refreshed;

    public CategoriesViewModel NewCategories() => new(loaded, operations, prompts);

    public void OnLibraryChanged()
    {
        Search.Refresh();
        Refreshed?.Invoke();
    }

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
        var preset = Search.Category.Id ?? loaded.Categories[0].Id;
        if (prompts.AskNewShow(heading, loaded.Categories, preset) is not { } answer) return;
        if (Report(operations.Create(answer.Title, kind, answer.CategoryId), answer.Title) is { ShowId: { } id })
        {
            Search.Reveal(id);
            openEditor(id);
        }
    }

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
