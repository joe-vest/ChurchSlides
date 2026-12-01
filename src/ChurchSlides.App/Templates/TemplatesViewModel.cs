using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.App.Catalog;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Templates;

/// <summary>A Template in the Templates window, with where it is the default ("Default for: Library, Hymns").</summary>
public sealed record TemplateRow(Id<Template> Id, string Name, string DefaultFor);

/// <summary>
/// The Templates window (C3.1 decisions 2, 9 and 10; TPL-001, TPL-002): New, Duplicate, Rename, Delete and Edit through
/// <see cref="TemplateOperations"/>. A Template open in an editor can't be renamed or deleted here. The list follows
/// every Library change through <see cref="OnLibraryChanged"/>. Use on the UI thread.
/// </summary>
public sealed class TemplatesViewModel : ObservableObject
{
    public const string OpenInEditorReason = "Open in the Template editor: close it to rename or delete the Template.";

    private readonly LoadedLibrary loaded;
    private readonly TemplateOperations operations;
    private readonly ICatalogPrompts prompts;
    private readonly Func<Id<Template>, bool> isOpenInEditor;
    private readonly Action<Id<Template>> openEditor;
    private IReadOnlyList<TemplateRow> items = [];
    private TemplateRow? selected;

    /// <param name="openEditor">Opens the Template in its editor, or brings that editor forward.</param>
    public TemplatesViewModel(
        LoadedLibrary loaded,
        TemplateOperations operations,
        ICatalogPrompts prompts,
        Func<Id<Template>, bool> isOpenInEditor,
        Action<Id<Template>> openEditor)
    {
        this.loaded = loaded;
        this.operations = operations;
        this.prompts = prompts;
        this.isOpenInEditor = isOpenInEditor;
        this.openEditor = openEditor;
        NewCommand = new RelayCommand(New);
        EditCommand = new RelayCommand(() => openEditor(Selected!.Id), () => Selected is not null);
        DuplicateCommand = new RelayCommand(Duplicate, () => Selected is not null);
        RenameCommand = new RelayCommand(Rename, IsClosedSelection);
        DeleteCommand = new RelayCommand(Delete, IsClosedSelection);
        OnLibraryChanged();
    }

    /// <summary>By name.</summary>
    public IReadOnlyList<TemplateRow> Items
    {
        get => items;
        private set => SetProperty(ref items, value);
    }

    public TemplateRow? Selected
    {
        get => selected;
        set
        {
            if (!SetProperty(ref selected, value)) return;
            foreach (var command in new[] { EditCommand, DuplicateCommand, RenameCommand, DeleteCommand })
                command.NotifyCanExecuteChanged();
            OnPropertyChanged(nameof(DisabledReason));
        }
    }

    public IRelayCommand NewCommand { get; }

    /// <summary>Also double-click and Enter.</summary>
    public IRelayCommand EditCommand { get; }
    public IRelayCommand DuplicateCommand { get; }
    public IRelayCommand RenameCommand { get; }
    public IRelayCommand DeleteCommand { get; }

    /// <summary>Why Rename and Delete are off for the selection, or null.</summary>
    public string? DisabledReason => Selected is { } row && isOpenInEditor(row.Id) ? OpenInEditorReason : null;

    /// <summary>The list again from the loaded Library, keeping the selection when it is still there.</summary>
    public void OnLibraryChanged()
    {
        var settings = loaded.Settings;
        string DefaultFor(Template t)
        {
            var places = loaded.Categories.Where(c => c.DefaultTemplateId == t.Id).Select(c => c.Name).ToList();
            if (settings.DefaultTemplateId == t.Id) places.Insert(0, "Library");
            return places.Count == 0 ? "" : "Default for: " + string.Join(", ", places);
        }

        var keep = Selected?.Id;
        Items = [.. loaded.Templates.Select(t => new TemplateRow(t.Id, t.Name, DefaultFor(t)))];
        Selected = Items.FirstOrDefault(r => r.Id == keep);
    }

    /// <summary>An editor opened or closed: Rename and Delete follow it.</summary>
    public void OnEditorsChanged()
    {
        RenameCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(DisabledReason));
    }

    private bool IsClosedSelection() => Selected is { } row && !isOpenInEditor(row.Id);

    /// <summary>Decision 9: saved at once, then opened.</summary>
    private void New()
    {
        if (Report(operations.Create(), "The Template list") is { TemplateId: { } id })
        {
            Select(id);
            openEditor(id);
        }
    }

    private void Duplicate()
    {
        if (Selected is { } row && Report(operations.Duplicate(row.Id), $"\"{row.Name}\"") is { TemplateId: { } copy })
            Select(copy);
    }

    private void Rename()
    {
        if (Selected is not { } row || prompts.AskText("New name:", row.Name) is not { } name) return;
        Report(operations.Rename(row.Id, name), $"\"{row.Name}\"");
    }

    /// <summary>Decision 10: the question lists what uses the Template; all of it is left as it is.</summary>
    private void Delete()
    {
        if (Selected is not { } row || !prompts.Confirm(DeleteQuestion(row.Name, operations.UsageOf(row.Id)), "Delete")) return;
        Report(operations.Delete(row.Id), $"\"{row.Name}\"");
    }

    private static string DeleteQuestion(string name, TemplateUsage usage)
    {
        var text = new StringBuilder($"Delete the Template \"{name}\"?");
        if (!usage.IsEmpty)
        {
            text.Append("\n\nThese use it and will use the next Template in line (Show, Category, Library default) until you choose another:");
            if (usage.LibraryDefault) text.Append("\n• Library default");
            foreach (var category in usage.Categories)
                text.Append(CultureInfo.CurrentCulture, $"\n• Category default: {category.Name}");
            foreach (var show in usage.Shows)
                text.Append(CultureInfo.CurrentCulture, $"\n• Show: {show.Title}");
            foreach (var service in usage.Services)
                text.Append(CultureInfo.CurrentCulture, $"\n• Service: {service.Name} ({service.Date:d MMM yyyy})");
            foreach (var template in usage.ServiceTemplates)
                text.Append(CultureInfo.CurrentCulture, $"\n• Service Template: {template.Name}");
        }
        return text.Append("\n\nThis can't be undone in ChurchSlides.").ToString();
    }

    private void Select(Id<Template> id) => Selected = Items.FirstOrDefault(r => r.Id == id);

    private CatalogResult.Done? Report(CatalogResult result, string what) => CatalogViewModel.Report(prompts, result, what);
}
