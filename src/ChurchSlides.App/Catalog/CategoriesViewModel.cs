using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Catalog;

/// <summary>
/// The Categories dialog (C2.4 decision 8; CAT-002, CAT-010): Add, Rename and Delete through
/// <see cref="CatalogOperations"/>. Deleting a Category with Shows asks where they move. Use on the UI thread.
/// </summary>
public sealed class CategoriesViewModel : ObservableObject
{
    private const string What = "A Show or the Category list";

    private readonly LoadedLibrary loaded;
    private readonly CatalogOperations operations;
    private readonly ICatalogPrompts prompts;
    private IReadOnlyList<Category> items = [];
    private Category? selected;

    public CategoriesViewModel(LoadedLibrary loaded, CatalogOperations operations, ICatalogPrompts prompts)
    {
        this.loaded = loaded;
        this.operations = operations;
        this.prompts = prompts;
        AddCommand = new RelayCommand(Add);
        RenameCommand = new RelayCommand(Rename, () => Selected is not null);
        DeleteCommand = new RelayCommand(Delete, () => Selected is { } c && CategoryEditing.CanRemove(c.Id));
        Refresh();
    }

    /// <summary>By name.</summary>
    public IReadOnlyList<Category> Items
    {
        get => items;
        private set => SetProperty(ref items, value);
    }

    public Category? Selected
    {
        get => selected;
        set
        {
            if (!SetProperty(ref selected, value)) return;
            RenameCommand.NotifyCanExecuteChanged();
            DeleteCommand.NotifyCanExecuteChanged();
            OnPropertyChanged(nameof(DeleteDisabledReason));
        }
    }

    public IRelayCommand AddCommand { get; }
    public IRelayCommand RenameCommand { get; }
    public IRelayCommand DeleteCommand { get; }

    /// <summary>Why Delete is off for the selection: the Scripture Category is built in (CAT-010).</summary>
    public string? DeleteDisabledReason => Selected is { } c && !CategoryEditing.CanRemove(c.Id) ? CategoryEditing.ScriptureReason : null;

    /// <summary>The list again from the loaded Library, keeping the selection when it is still there.</summary>
    public void Refresh()
    {
        Items = loaded.Categories;
        Selected = Selected is { } s ? Items.FirstOrDefault(c => c.Id == s.Id) : null;
    }

    private void Add()
    {
        if (prompts.AskText("Name of the new Category:", "") is not { } name) return;
        if (CatalogViewModel.Report(prompts, operations.AddCategory(name), What) is { CategoryId: { } id })
            SelectAfterRefresh(id);
    }

    private void Rename()
    {
        if (Selected is not { } category || prompts.AskText("New name:", category.Name) is not { } name) return;
        if (CatalogViewModel.Report(prompts, operations.RenameCategory(category.Id, name), What) is not null)
            SelectAfterRefresh(category.Id);
    }

    /// <summary>CAT-002: the Shows in it move to the Category chosen; an unused Category only asks to confirm.</summary>
    private void Delete()
    {
        if (Selected is not { } category) return;
        var others = Items.Where(c => c.Id != category.Id).ToList();
        var count = loaded.Shows.Count(s => s.CategoryId == category.Id);
        Id<Category>? moveTo = count == 0
            ? prompts.Confirm($"Delete the Category \"{category.Name}\"?", "Delete") ? others[0].Id : null
            : prompts.AskCategory(
                $"\"{category.Name}\" has {count} {(count == 1 ? "Show" : "Shows")}. Move them to:", others, others[0].Id);
        if (moveTo is not { } target) return;
        if (CatalogViewModel.Report(prompts, operations.DeleteCategory(category.Id, target), What) is not null)
            Refresh();
    }

    private void SelectAfterRefresh(Id<Category> id)
    {
        Refresh();
        Selected = Items.FirstOrDefault(c => c.Id == id);
    }
}
