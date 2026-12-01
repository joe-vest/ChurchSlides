using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Settings;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Catalog;

/// <summary>
/// The Categories dialog (C2.4 decision 8; CAT-002, CAT-010): Add, Rename and Delete through
/// <see cref="CatalogOperations"/>. Deleting a Category with Shows asks where they move. C3.1c adds the selected
/// Category's default Template (TPL-012), saved at once. Use on the UI thread.
/// </summary>
public sealed class CategoriesViewModel : ObservableObject
{
    private const string What = "A Show or the Category list";

    private readonly LoadedLibrary loaded;
    private readonly CatalogOperations operations;
    private readonly ICatalogPrompts prompts;
    private IReadOnlyList<Category> items = [];
    private Category? selected;
    private IReadOnlyList<EditorChoice<Id<Template>?>> templateChoices = [];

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
            RefreshTemplateChoices();
        }
    }

    /// <summary>
    /// "None (the Library default: …)", then every Template by name. A default whose Template was deleted is kept as
    /// its own "Missing Template" entry (TPL-014).
    /// </summary>
    public IReadOnlyList<EditorChoice<Id<Template>?>> TemplateChoices
    {
        get => templateChoices;
        private set => SetProperty(ref templateChoices, value);
    }

    public bool CanChooseTemplate => Selected is not null;

    /// <summary>The selected Category's default Template; setting it saves the Category list (TPL-012, TPL-013).</summary>
    public EditorChoice<Id<Template>?>? SelectedTemplate
    {
        get => Selected is { } c ? TemplateChoices.FirstOrDefault(t => t.Value == c.DefaultTemplateId) : null;
        set
        {
            if (value is null || Selected is not { } category || value.Value == category.DefaultTemplateId) return;
            if (CatalogViewModel.Report(prompts, operations.SetCategoryTemplate(category.Id, value.Value), What) is null)
                OnPropertyChanged(); // the drop-down goes back to the saved value
            SelectAfterRefresh(category.Id);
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
        RefreshTemplateChoices();
    }

    private void RefreshTemplateChoices()
    {
        var set = loaded.TemplateSet;
        var libraryDefault = set.LibraryDefault is { } id && set.Templates.TryGetValue(id, out var t) ? t.Name : SettingsViewModel.BuiltInName;
        var choices = new List<EditorChoice<Id<Template>?>> { new(null, $"None (the Library default: {libraryDefault})") };
        choices.AddRange(loaded.Templates.Select(template => new EditorChoice<Id<Template>?>(template.Id, template.Name)));
        if (Selected?.DefaultTemplateId is { } missing && choices.All(c => c.Value != missing))
            choices.Add(new(missing, $"Missing Template ({libraryDefault} is used)"));
        if (!choices.SequenceEqual(TemplateChoices)) TemplateChoices = choices;
        OnPropertyChanged(nameof(SelectedTemplate));
        OnPropertyChanged(nameof(CanChooseTemplate));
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
