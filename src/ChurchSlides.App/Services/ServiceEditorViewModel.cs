using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.App.Catalog;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Rendering;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.App.Services;

/// <summary>An item in the Service editor's list (C2.5 decision 6).</summary>
public sealed record ServiceEditorItemRow(int Number, Id<ServiceItem> ItemId, string Title, string Kind, string? Status, string? CopyNote, int SkippedCount, string? FillsNote = null)
{
    /// <summary>"2 skipped", or null when no slide is skipped.</summary>
    public string? SkippedNote => SkippedCount > 0 ? $"{SkippedCount} skipped" : null;
}

/// <summary>A slide of the selected item: its Slide title and title color, Skipped, and a thumbnail resolved against the Service.</summary>
public sealed class ServiceEditorSlideRow(int number, string label, bool isSkipped, string? titleColor = null) : ObservableObject
{
    private ImageSource? thumbnail;

    public int Number { get; } = number;
    public string Label { get; } = label;

    /// <summary>The title's color as <c>#RRGGBB</c>; null keeps the title plain (SHOW-009).</summary>
    public string? TitleColor { get; } = titleColor;

    /// <summary>Skipped in this Service (SVC-021): dimmed with "Skipped".</summary>
    public bool IsSkipped { get; } = isSkipped;

    public ImageSource? Thumbnail
    {
        get => thumbnail;
        internal set => SetProperty(ref thumbnail, value);
    }
}

/// <summary>What <see cref="ServiceEditorViewModel.EditSlides"/> asks the window layer to open (C2.5 decisions 10, 11).</summary>
public abstract record SlideEditOpening(int SlideIndex)
{
    /// <summary>The ordinary Show editor on the catalog Show (a Song, "Edit the catalog song").</summary>
    public sealed record CatalogShow(Id<Show> ShowId, int SlideIndex) : SlideEditOpening(SlideIndex);

    /// <summary>The Show editor on the item's Show inside this Service's draft; the same target when already open.</summary>
    public sealed record ServiceCopy(ServiceShowCopyTarget Target, int SlideIndex) : SlideEditOpening(SlideIndex);
}

/// <summary>
/// The Service editor (C2.5 decisions 6-15): name and date, the item list, the slides of the selected item, Add from
/// the Catalog search, remove, move and drop, Skip and Include, Reset to catalog defaults, undo and redo over
/// whole-Service snapshots (SAFE-003), and the draft, Save and close flows of every editor (SAFE-001, LIB-006). Placeholders,
/// Scripture Items and missing Shows can be moved and removed, nothing else. C2.5c adds Edit slides (SVC-022) through
/// <see cref="ServiceShowCopyTarget"/>, Revert to catalog version (SVC-024) and the copy editor rules: while one is open
/// Undo and Redo are off and its item can't be removed, reset or reverted (decision 13). C3.2b adds the Variables tab
/// (VAR-007): a row per Variable the slides use, each value change one undo step. Use on the UI thread.
/// </summary>
public sealed class ServiceEditorViewModel : ObservableObject
{
    public const int UndoSteps = 50;
    public const string EmptyNameReason = "A Service needs a name.";
    public const string CopyOpenReason = "Close the Show Editor first";
    public const string OriginDeletedReason = "The catalog Show was deleted";
    public const string NoOriginReason = "This Show was made for this Service only, so it has no catalog version";

    private readonly ServiceEditSession session;
    private readonly LoadedLibrary library;
    private readonly IServicePrompts prompts;
    private readonly Func<RenderModel, Task<ImageSource?>>? thumbnails;
    private readonly ServiceTemplateOperations? templates;
    private readonly ScriptureEditing? scripture;
    private readonly UndoHistory<Service, Id<ServiceItem>?> history = new(UndoSteps, VersionedFile.Serialize);
    private readonly List<ServiceShowCopyTarget> copies = [];
    private ServiceSequence sequence = null!;
    private IReadOnlyList<ServiceEditorItemRow> items = [];
    private IReadOnlyList<ServiceEditorSlideRow> slides = [];
    private (ServiceItem? Item, Show? Show, ImmutableArray<Variable> Variables) slidesShown;
    // One collection for the editor's life, emptied on close: WPF's binding engine keeps a closed window's collection
    // views for a while, and a row's callback reaches this view-model and its window (PLT-005, as F23 for the Cue rows).
    private readonly ObservableCollection<ServiceVariableRow> variables = [];
    private (ImmutableArray<ServiceItem> Items, ImmutableArray<Variable> Variables) variablesShown;
    private int itemIndex = -1;
    private string? draftNotice;
    private string? elsewhereNotice;
    private string? templateNotice;
    private (Id<ServiceItem> Id, PlaceholderSpec Spec)? filling;
    private IReadOnlyList<ActionOwnerRow> actionOwners = [];
    private Id<ServiceItem>? actionOwner;
    private ActionListViewModel? actions;
    private Id<ServiceItem>? actionsShown;

    public ServiceEditorViewModel(
        ServiceEditSession session,
        LoadedLibrary library,
        ICatalogSearch search,
        IServicePrompts prompts,
        Func<RenderModel, Task<ImageSource?>>? thumbnails = null,
        ServiceTemplateOperations? templates = null,
        ScriptureEditing? scripture = null)
    {
        this.templates = templates;
        this.scripture = scripture;
        Scripture = new ScripturePanelViewModel(this, library, prompts, scripture);
        this.session = session;
        this.library = library;
        this.prompts = prompts;
        this.thumbnails = thumbnails;
        Search = new ShowSearchViewModel(search, () => library.Categories, library.FindShow);
        draftNotice = EditorFlows.OfferDraft(session, prompts, session.Draft.Name, "Service");
        StartOver();
    }

    public Service Service => session.Draft;

    public Id<Service> ServiceId => session.Id;

    public bool IsDirty => session.IsDirty;

    /// <summary>"Sunday Service · 6 Dec 2026" with a dot while there are unsaved changes.</summary>
    /// <summary>The window title: the screen name, then the Service (C5.2f decision 3).</summary>
    public string Title => string.Create(CultureInfo.CurrentCulture, $"Service Editor: {Service.Name}, {Service.Date:d MMM yyyy}") + (IsDirty ? " ●" : "");

    /// <summary>Required, but an empty name only stops Save. Each committed change is one undo step.</summary>
    public string Name
    {
        get => Service.Name;
        set => Change(Service with { Name = value ?? "" });
    }

    public DateOnly Date
    {
        get => Service.Date;
        set => Change(Service with { Date = value });
    }

    /// <summary><see cref="Date"/> for the date picker.</summary>
    public DateTime? PickerDate
    {
        get => Date.ToDateTime(TimeOnly.MinValue);
        set
        {
            if (value is { } date) Date = DateOnly.FromDateTime(date);
        }
    }

    /// <summary>The Catalog search to add from (decision 6).</summary>
    public ShowSearchViewModel Search { get; }

    public IReadOnlyList<ServiceEditorItemRow> Items
    {
        get => items;
        private set => SetProperty(ref items, value);
    }

    /// <summary>The selected item, or -1 for an empty Service.</summary>
    public int ItemIndex
    {
        get => itemIndex;
        set
        {
            if (value < 0 || value >= Service.Items.Length || value == itemIndex) return; // the list passes -1 while its rows are replaced
            itemIndex = value;
            history.Record(Service, SelectedItem?.Id); // so undoing the next change comes back here
            Refresh();
        }
    }

    public ServiceItem? SelectedItem => itemIndex >= 0 && itemIndex < Service.Items.Length ? Service.Items[itemIndex] : null;

    public bool HasSelection => SelectedItem is not null;

    /// <summary>The slides of the selected item; none for a Placeholder, a missing Show or an ungenerated Scripture Item.</summary>
    public IReadOnlyList<ServiceEditorSlideRow> Slides
    {
        get => slides;
        private set => SetProperty(ref slides, value);
    }

    /// <summary>Skip and Include work on the selected item's slides; not for a Show with cued audio (SVC-025) or a Scripture reading.</summary>
    public bool CanSkip => SelectedItem is ShowItem && SelectedShow is { } show && SkipRules.CanSkip(show);

    /// <summary>The reason on the disabled Skip and Include, or null.</summary>
    public string? SkipToolTip => SelectedItem switch
    {
        ScriptureItem => SkipRules.ScriptureReason,
        ShowItem when SelectedShow is { } show && !SkipRules.CanSkip(show) => SkipRules.CuedAudioReason,
        _ => null,
    };

    /// <summary>Reset to catalog defaults: references to a Show that is in the Catalog (SVC-028).</summary>
    public bool CanReset => SelectedItem is ShowReferenceItem && SelectedShow is not null && !SelectedIsOpen;

    /// <summary>Remove: not while the item is open in a copy editor (decision 13).</summary>
    public bool CanRemove => HasSelection && !SelectedIsOpen;

    /// <summary>Edit slides: an item with a Show, in the Catalog or copied (SVC-022), or a Scripture Item's slides (SCR-011).</summary>
    public bool CanEditSlides => SelectedItem is ShowItem or ScriptureItem && SelectedShow is not null;

    /// <summary>The selected item is a Show Copy: Revert to catalog version is offered (SVC-024).</summary>
    public bool IsCopy => SelectedItem is ShowCopyItem;

    /// <summary>Revert: a Show Copy whose catalog Show still exists, not open in a copy editor.</summary>
    public bool CanRevert => IsCopy && RevertToolTip is null;

    /// <summary>Why Revert is disabled, or null.</summary>
    public string? RevertToolTip => SelectedItem switch
    {
        ShowCopyItem { OriginShowId: { } origin } when library.FindShow(origin) is not null => SelectedIsOpen ? CopyOpenReason : null,
        ShowCopyItem { OriginShowId: null } => NoOriginReason,
        ShowCopyItem => OriginDeletedReason,
        _ => null,
    };

    public bool CanUndo => history.CanUndo && copies.Count == 0;

    public bool CanRedo => history.CanRedo && copies.Count == 0;

    /// <summary>Why Undo and Redo are off while a copy editor is open (decision 13), else the keys.</summary>
    public string UndoToolTip => copies.Count > 0 ? CopyOpenReason : "Ctrl+Z";

    public string RedoToolTip => copies.Count > 0 ? CopyOpenReason : "Ctrl+Y";

    // ---- Variables (VAR-007, C3.2 decisions 4-9) ----

    /// <summary>A row per Variable the slides use, in order of first use, then the Service's unused ones.</summary>
    public IReadOnlyList<ServiceVariableRow> Variables => variables;

    /// <summary>Used Variables that are empty or undefined.</summary>
    public int UnfilledCount => variables.Count(r => r.IsNotFilled);

    /// <summary>"Variables (2 not filled)", or "Variables".</summary>
    public string VariablesHeader => UnfilledCount > 0 ? $"Variables ({UnfilledCount} not filled)" : "Variables";

    /// <summary>Where the caret goes when the tab opens (decision 9): the first not-filled row, else the first; -1 for none.</summary>
    public int FirstUnfilledIndex => variables.Count == 0 ? -1 : Math.Max(0, variables.ToList().FindIndex(r => r.IsNotFilled));

    /// <summary>
    /// A value left in its box (decision 7): one undo step. A one-line value keeps its first line only. Typing into a
    /// used but undefined row defines the Variable under the row's spelling; leaving it empty changes nothing.
    /// </summary>
    public void SetVariable(string name, string value)
    {
        value = value.ReplaceLineEndings("\n");
        var row = variables.FirstOrDefault(r => VariableNames.Comparer.Equals(r.Name, name));
        if (row is { IsLongText: false }) value = value.Split('\n')[0];
        var changed = ServiceVariables.SetValue(Service, row?.Name ?? name, value);
        if (!ReferenceEquals(changed, Service)) Change(changed);
        else row?.Update(row.Row, row.UsedIn, row.IsFirstUnused); // the box shows the stored value again
    }

    /// <summary>Remove on a row no slide uses (decision 7): one undo step.</summary>
    public void RemoveVariable(string name)
    {
        var removed = ServiceVariables.Remove(Service, name, library.FindShow);
        if (!ReferenceEquals(removed, Service)) Change(removed);
    }

    // ---- Actions (C5.2 decisions 10, 11) ----

    /// <summary>The Actions tab's left list: the Service, then each item by number and title, "⚡" where it has Actions.</summary>
    public IReadOnlyList<ActionOwnerRow> ActionOwners
    {
        get => actionOwners;
        private set => SetProperty(ref actionOwners, value);
    }

    /// <summary>0 for the Service, n for item n; follows the item through moves. Separate from the selected item.</summary>
    public int ActionOwnerIndex
    {
        get => actionOwner is { } id ? Service.Items.Select(i => i.Id).ToList().IndexOf(id) + 1 : 0;
        set
        {
            if (value < 0 || value > Service.Items.Length || value == ActionOwnerIndex) return; // the list passes -1 while its rows are replaced
            actionOwner = value == 0 ? null : Service.Items[value - 1].Id;
            RefreshActions();
        }
    }

    /// <summary>The selected owner's Actions; each change is one undo step.</summary>
    public ActionListViewModel Actions => actions!;

    /// <summary>Draft restored, Service changed elsewhere.</summary>
    public IReadOnlyList<string> Notices => [.. new[] { draftNotice, elsewhereNotice, templateNotice }.OfType<string>()];

    /// <summary>The selected item's Show: the catalog Show of a reference, a copy's own Show, or null.</summary>
    private Show? SelectedShow => SelectedItem is { } item ? sequence.Items.First(i => i.ItemId == item.Id).Show : null;

    private bool SelectedIsOpen => SelectedItem is { } item && IsOpenInCopyEditor(item.Id);

    // ---- Items (decision 7; SVC-002, SVC-020, SVC-027) ----

    /// <summary>Enter, double-click or Add in the search: fills the selected Placeholder, else adds after the selected item.</summary>
    public void AddSelectedShow()
    {
        if (Search.Selected is not { } row) return;
        if (SelectedItem is PlaceholderItem placeholder) FillPlaceholder(placeholder, row.ShowId);
        else AddShow(row.ShowId);
    }

    /// <summary>The search is filling a Placeholder (SVC-031): the Add button reads Fill.</summary>
    public bool IsFilling => SelectedItem is PlaceholderItem;

    public string AddButtonText => IsFilling ? "Fill" : "Add";

    public string SearchHeading => IsFilling ? "Fill from the Catalog" : "Add from the Catalog";

    /// <summary>The Placeholder gets the Show in place, keeping its Id, Actions and Template override (SVC-031); one undo step.</summary>
    private void FillPlaceholder(PlaceholderItem placeholder, Id<Show> id)
    {
        if (library.FindShow(id) is not { } show) return;
        var filled = ShowItems.FillPlaceholder(placeholder, show);
        Change(ServiceItems.Replace(Service, filled), filled.Id);
    }

    /// <summary>
    /// New Show for this Service: fills the selected Placeholder in place with an empty Service-only Show titled with its
    /// label (SVC-036), else adds one titled "New Show" after the selected item (SVC-002). One undo step, the item selected.
    /// </summary>
    public void NewShowForService()
    {
        if (SelectedItem is PlaceholderItem placeholder)
        {
            var filled = ShowItems.FillWithNewShow(placeholder, library.TemplateSet);
            Change(ServiceItems.Replace(Service, filled), filled.Id);
            return;
        }
        var item = ShowCopying.NewBlank("New Show", library.TemplateSet);
        Change(ServiceItems.Insert(Service, itemIndex + 1, item), item.Id);
    }

    /// <summary>The fill panel's New Show for this Service button, shown while filling (SVC-036).</summary>
    public string? NewShowFillToolTip => SelectedItem is PlaceholderItem p
        ? $"Fills \"{p.Placeholder.Label}\" with an empty Show for this Service only"
        : null;

    // ---- Placeholders (SVC-002, SVC-031, SVC-033; C3.3 decisions 8-10) ----

    /// <summary>Add Placeholder…: asks for a label, Category and Kind, then inserts it after the selected item (one undo step).</summary>
    public void AddPlaceholder()
    {
        if (prompts.AskPlaceholder("Add Placeholder", null, library.Categories) is not { } spec) return;
        if (!TryPlaceholder(() => ServiceItems.NewPlaceholder(spec), out var item)) return;
        Change(ServiceItems.Insert(Service, itemIndex + 1, item), item.Id);
    }

    /// <summary>Edit Placeholder…: the same dialog on the selected Placeholder.</summary>
    public void EditPlaceholder()
    {
        if (SelectedItem is not PlaceholderItem current) return;
        if (prompts.AskPlaceholder("Edit Placeholder", current.Placeholder, library.Categories) is not { } spec) return;
        if (TryPlaceholder(() => ServiceItems.EditPlaceholder(current, spec), out var item)) ReplaceSelected(item);
    }

    private bool TryPlaceholder(Func<PlaceholderItem> make, out PlaceholderItem item)
    {
        try
        {
            item = make();
            return true;
        }
        catch (ArgumentException)
        {
            prompts.ShowError("A Placeholder needs a label.");
            item = null!;
            return false;
        }
    }

    /// <summary>Clear to Placeholder: a filled item gives its slot back (SVC-033), not while open in a copy editor.</summary>
    public bool CanClear => SelectedItem is ShowItem { FilledFrom: not null } && !SelectedIsOpen;

    /// <summary>The item was filled from a Placeholder, so Clear to Placeholder is offered.</summary>
    public bool IsFilled => SelectedItem is ShowItem { FilledFrom: not null };

    public string? ClearToolTip => SelectedIsOpen ? CopyOpenReason : null;

    /// <summary>
    /// A Show Copy asks first: its changes for this Service are lost, or, with no catalog original, its slides, which
    /// exist nowhere else (SVC-036).
    /// </summary>
    public void ClearToPlaceholder()
    {
        if (!CanClear || SelectedItem is not ShowItem item) return;
        var question = item switch
        {
            ShowCopyItem { OriginShowId: null } copy => $"\"{copy.LocalShow.Title}\" exists only in this Service. If you clear to placeholder, its slides will be lost.",
            ShowCopyItem => "If you clear to placeholder, you will lose the changes you made to these slides.",
            _ => null,
        };
        if (question is not null && !prompts.Confirm(question, "Clear")) return;
        ReplaceSelected(ShowItems.ClearToPlaceholder(item));
    }

    // ---- Scripture Items (SVC-002, SCR-021; C7.2 decisions 9, 10, 14) ----

    /// <summary>The panel shown in place of the Catalog search while a Scripture Item is selected.</summary>
    public ScripturePanelViewModel Scripture { get; }

    public bool IsScriptureSelected => SelectedItem is ScriptureItem;

    /// <summary>
    /// Add Scripture: an empty slot after the selected item, selected (one undo step). Its Bible: the nearest Scripture
    /// Item's above it, else the last chosen on this computer, else the first by name (decision 14).
    /// </summary>
    public void AddScripture()
    {
        var at = itemIndex + 1;
        var bible = ScriptureItems.DefaultBible(Service, at, scripture?.Local.Load().LastBibleId, library.Bibles) ?? "";
        var item = ScriptureItems.New("", bible);
        Change(ServiceItems.Insert(Service, at, item), item.Id);
    }

    /// <summary>A change from the Scripture panel: one undo step.</summary>
    internal void ReplaceScripture(ScriptureItem item) => ReplaceSelected(item);

    /// <summary>Whether the item's slides are open in the Show Editor (decision 13).</summary>
    internal bool IsOpenInCopyEditor(Id<ServiceItem> id) => copies.Any(c => c.ItemId == id);

    // ---- Save as Service Template (SVC-005; C3.3 decisions 3-5) ----

    /// <summary>
    /// Asks a name (preset to the template this Service came from, else its own name) with the items that will be left out
    /// listed, then saves the Service as it is now, maybe unsaved. A name in use asks to replace.
    /// </summary>
    public void SaveAsServiceTemplate()
    {
        if (templates is null) return;
        var from = Service.CreatedFromServiceTemplateId is { } id ? library.FindServiceTemplate(id) : null;
        var leftOut = ServiceCopying.ToTemplate(Service, "", library.FindShow).LeftOut;
        if (prompts.AskServiceTemplateName(from?.Name ?? Service.Name, leftOut) is not { } name) return;

        var result = templates.SaveFromService(Service, name, replace: false);
        if (result is ServiceTemplateResult.NameInUse)
        {
            if (!prompts.Confirm($"Replace \"{name.Trim()}\"? Services already made from it do not change.", "Replace")) return;
            result = templates.SaveFromService(Service, name, replace: true);
        }

        switch (result)
        {
            case ServiceTemplateResult.Done:
                templateNotice = $"Saved as Service Template \"{name.Trim()}\".";
                OnPropertyChanged(nameof(Notices));
                break;
            case ServiceTemplateResult.NameInUse:
                prompts.ShowError("Another Service Template has that name.");
                break;
            case ServiceTemplateResult.ChangedElsewhere:
                prompts.ShowError("The Service Template was changed elsewhere. Try again.");
                break;
            case ServiceTemplateResult.Refused refused:
                prompts.ShowError(refused.Reason);
                break;
            case ServiceTemplateResult.Failed failed:
                prompts.ShowError(failed.Message);
                break;
        }
    }

    /// <summary>A Show Reference after the selected item, or at the end, with the catalog's Skipped marks; then selected.</summary>
    public void AddShow(Id<Show> id)
    {
        if (library.FindShow(id) is not { } show) return;
        var item = ShowItems.AddReference(show);
        Change(ServiceItems.Insert(Service, itemIndex + 1, item), item.Id);
    }

    /// <summary>Removes the selected item; the one after it (or the new last) is selected.</summary>
    public void RemoveItem()
    {
        if (!CanRemove || SelectedItem is not { } item) return;
        var after = ServiceItems.Remove(Service, item.Id);
        var next = after.Items.IsEmpty ? null : (Id<ServiceItem>?)after.Items[Math.Min(itemIndex, after.Items.Length - 1)].Id;
        Change(after, next);
    }

    public void MoveItemUp() => MoveItem(itemIndex, itemIndex - 1);

    public void MoveItemDown() => MoveItem(itemIndex, itemIndex + 1);

    /// <summary>Drag and drop: the item at <paramref name="from"/> dropped into <paramref name="gap"/> (0 above the first, the count below the last).</summary>
    public void DropItem(int from, int gap) => MoveItem(from, gap > from ? gap - 1 : gap);

    private void MoveItem(int from, int to)
    {
        if (from < 0 || from >= Service.Items.Length) return;
        var moved = ServiceItems.Move(Service, from, to);
        if (!ReferenceEquals(moved, Service)) Change(moved, Service.Items[from].Id);
    }

    // ---- Skipping (decision 8; SVC-021, SVC-025, SVC-028) ----

    /// <summary>Skip or Include a slide of the selected item, any slide, including one the catalog marks Skipped. The catalog is untouched.</summary>
    public void SetSkipped(int slideIndex, bool skipped)
    {
        if (SelectedItem is not ShowItem item || SelectedShow is not { } show || slideIndex < 0 || slideIndex >= show.Slides.Length) return;
        var result = SkipRules.SetSkipped(item, show, show.Slides[slideIndex].Id, skipped);
        if (!result.Succeeded)
        {
            prompts.ShowError(result.RefusedReason!);
            return;
        }
        ReplaceSelected(result.Value);
    }

    /// <summary>Selects the item, as clicking it does. False when the Service has no such item (LIVE-042).</summary>
    public bool SelectItem(Id<ServiceItem> itemId)
    {
        var index = Service.Items.Select(i => i.Id).ToList().IndexOf(itemId);
        if (index < 0) return false;
        ItemIndex = index;
        return true;
    }

    /// <summary>
    /// The operator window's Skip or Include (LIVE-043, C3.4 decisions 3-5): the change is one undo step, then the Service is
    /// saved at once. When there are other unsaved changes, asks first whether to save them with it. True when saved.
    /// </summary>
    public bool SkipAndSave(Id<ServiceItem> itemId, Id<Slide> slideId, bool skipped)
    {
        if (!SelectItem(itemId) || SelectedItem is not ShowItem || SelectedShow is not { } show) return false;
        var slideIndex = show.Slides.ToList().FindIndex(s => s.Id == slideId);
        if (skipped && !CanSkip)
        {
            prompts.ShowError(SkipRules.CuedAudioReason);
            return false;
        }
        if (IsDirty && !prompts.Confirm($"The Service Editor has unsaved changes to \"{Service.Name}\". Save them with this change?", "Save all"))
            return false;

        SetSkipped(slideIndex, skipped);
        return Save();
    }

    /// <summary>The skips go back to the catalog Show's current Skipped marks (SVC-028).</summary>
    public void ResetToCatalog()
    {
        if (CanReset) ReplaceSelected(SkipRules.ResetToCatalog((ShowReferenceItem)SelectedItem!, SelectedShow!));
    }

    private void ReplaceSelected(ServiceItem item)
    {
        if (item != SelectedItem) Change(ServiceItems.Replace(Service, item), item.Id);
    }

    // ---- Editing slides (decisions 10-14; SVC-022, SVC-024) ----

    /// <summary>
    /// Edit slides… on the selected item, at <paramref name="slideIndex"/>. A Show Copy, and a Presentation reference,
    /// open in a copy editor (a reference forks on the first change). A Song reference asks first (Q-002): the catalog
    /// Song, a copy, or nothing. Null when nothing is to open.
    /// </summary>
    public SlideEditOpening? EditSlides(int slideIndex = 0)
    {
        if (!CanEditSlides) return null;
        var item = SelectedItem!;
        var show = SelectedShow!;
        if (copies.FirstOrDefault(c => c.ItemId == item.Id) is { } open) return new SlideEditOpening.ServiceCopy(open, slideIndex);
        if (item is ShowReferenceItem && EditPolicy.ForSlideEdit(show) == SlideEditAction.PromptCatalogOrCopy)
        {
            switch (prompts.AskSongEdit(show.Title))
            {
                case SongEditChoice.Catalog:
                    return new SlideEditOpening.CatalogShow(show.Id, slideIndex);
                case SongEditChoice.Cancel:
                    return null;
            }
        }

        var target = new ServiceShowCopyTarget(this, item.Id, show);
        copies.Add(target);
        Refresh();
        return new SlideEditOpening.ServiceCopy(target, slideIndex);
    }

    /// <summary>Revert to catalog version: confirms, then the item points at the catalog Show again (SVC-024).</summary>
    public void RevertToCatalog()
    {
        if (!CanRevert || SelectedItem is not ShowCopyItem copy) return;
        if (!prompts.Confirm($"Revert \"{copy.LocalShow.Title}\" to the catalog version? Your changes for this Service will be lost.", "Revert")) return;
        ReplaceSelected(ShowCopying.Revert(copy, library.FindShow(copy.OriginShowId!.Value)!));
    }

    /// <summary>A change from a copy editor: straight into the draft, no undo step here (the copy editor has its own).</summary>
    internal void ApplyFromCopy(ServiceItem item)
    {
        session.Change(ServiceItems.Replace(Service, item));
        Refresh();
    }

    /// <summary>A copy editor closed: its changes become one undo step of the Service.</summary>
    internal void CopyClosed(ServiceShowCopyTarget target)
    {
        if (!copies.Remove(target)) return;
        history.Record(Service, SelectedItem?.Id);
        Refresh();
    }

    /// <summary>Closes the copy editors (decision 13). <paramref name="keepPending"/>: their last typing still counts.</summary>
    private void EndCopies(bool keepPending)
    {
        foreach (var copy in copies.ToList())
            copy.End(keepPending);
    }

    // ---- Undo (SAFE-003) ----

    public void Undo()
    {
        if (copies.Count == 0) Restore(history.Undo());
    }

    public void Redo()
    {
        if (copies.Count == 0) Restore(history.Redo());
    }

    private void Restore(UndoSnapshot<Service, Id<ServiceItem>?>? snapshot)
    {
        if (snapshot is null) return;
        session.Change(snapshot.Value);
        Select(snapshot.Caret);
        Refresh();
    }

    // ---- Drafts, Save and close (decision 15) ----

    /// <summary>Called every few seconds: autosaves when due (SAFE-002).</summary>
    public void Tick() => session.AutosaveIfDue();

    /// <summary>The window lost focus: autosave now (SAFE-002).</summary>
    public void Deactivated() => session.AutosaveNow();

    /// <summary>Saves through the overwrite check. True when the Service is saved (LIB-006).</summary>
    public bool Save() => SaveService() is SaveEnd.Saved or SaveEnd.SavedAsCopy;

    /// <summary>
    /// Save, also for a copy editor's Save (decision 12), which passes its own prompts in <paramref name="over"/> so the
    /// questions appear over its window (SAFE-001). Reload and Save as copy close the copy editors.
    /// </summary>
    internal SaveEnd SaveService(IEditorPrompts? over = null)
    {
        var asking = over ?? prompts;
        if (string.IsNullOrWhiteSpace(Service.Name))
        {
            asking.ShowError(EmptyNameReason);
            return SaveEnd.NotSaved;
        }
        var end = EditorFlows.Save(session, asking, Service.Name);
        switch (end)
        {
            case SaveEnd.Saved:
                elsewhereNotice = null;
                draftNotice = null;
                Refresh();
                break;

            case SaveEnd.Reloaded or SaveEnd.SavedAsCopy:
                elsewhereNotice = null;
                StartOver();
                break;
        }
        return end;
    }

    /// <summary>
    /// True when the window may close: no changes, saved, or discarded (SAFE-001). The copy editors close first, their
    /// changes already in the draft (decision 13).
    /// </summary>
    public bool ConfirmClose()
    {
        EndCopies(keepPending: true);
        return EditorFlows.ConfirmClose(session, prompts, Service.Name, Save);
    }

    /// <summary>The window closed: its Variables rows are let go, so nothing WPF keeps reaches the window (PLT-005).</summary>
    public void OnWindowClosed() => variables.Clear();

    /// <summary>
    /// Decision 15: a change to this Service from elsewhere reloads it when there are no unsaved changes, else is only
    /// noted (Save then offers Reload or Save as copy). Our own saves are ignored. Show, Category and Template changes
    /// refresh the rows and the search.
    /// </summary>
    public void OnLibraryChanged(LibraryChanges changes)
    {
        if (!changes.IsOwn && changes.Services.Contains(ServiceId))
        {
            if (!IsDirty && session.Reload() is null)
            {
                StartOver();
            }
            else
            {
                elsewhereNotice = library.FindService(ServiceId) is null
                    ? "This Service was deleted elsewhere. Save as copy keeps it."
                    : "This Service was changed elsewhere. Your edits are kept; Save offers Reload or Save as copy.";
            }
        }
        if (changes.Shows.Count > 0 || changes.Categories) Search.Refresh();
        if (changes.Templates || changes.Settings) slidesShown = default;
        variablesShown = default; // Shows, Templates and the Library list change the rows, marks and thumbnails
        Refresh();
    }

    // ---- Internals ----

    /// <summary>A change to the Service as one undo step, then the item <paramref name="select"/> (or the same one) is selected.</summary>
    private void Change(Service service, Id<ServiceItem>? select = null)
    {
        if (service == Service) return;
        templateNotice = null;
        var keep = select ?? SelectedItem?.Id;
        if (copies.Count > 0) history.Record(Service, SelectedItem?.Id); // a copy editor's changes so far become their own step
        session.Change(service);
        Select(keep);
        history.Record(service, SelectedItem?.Id);
        Refresh();
    }

    private void Select(Id<ServiceItem>? id)
    {
        var items = Service.Items;
        var index = id is { } wanted ? items.Select(i => i.Id).ToList().IndexOf(wanted) : -1;
        itemIndex = index >= 0 ? index : items.IsEmpty ? -1 : Math.Clamp(itemIndex, 0, items.Length - 1);
    }

    /// <summary>A fresh start: after opening, a reload, or Save as copy. The history starts again.</summary>
    private void StartOver()
    {
        EndCopies(keepPending: false);
        itemIndex = Service.Items.IsEmpty ? -1 : 0;
        slidesShown = default;
        variablesShown = default;
        history.Reset(Service, SelectedItem?.Id);
        Refresh();
    }

    private void Refresh()
    {
        sequence = ServiceSequence.Build(Service, library.FindShow);
        Items = [.. Service.Items.Select((item, n) =>
        {
            var entry = sequence.Items[n];
            var (title, kind, status) = ServiceItemRow.Describe(item, entry);
            var fills = item switch
            {
                ShowItem { FilledFrom: { } from } => $"for {from.Label}",
                ScriptureItem { Scripture: { Label.Length: > 0 } spec } when entry.Status != SequenceItemStatus.UnfilledPlaceholder => $"for {spec.Label}",
                _ => null,
            };
            return new ServiceEditorItemRow(n + 1, item.Id, title, kind, status, ServiceItemRow.CopyNoteFor(item), entry.Slides.Count(s => s.IsSkipped), fills);
        })];
        UpdateFillMode();
        Scripture.Show(SelectedItem as ScriptureItem);
        RefreshSlides();
        RefreshVariables();
        RefreshActions();

        foreach (var name in new[]
                 {
                     nameof(Service), nameof(ServiceId), nameof(IsDirty), nameof(Title), nameof(Name), nameof(Date), nameof(PickerDate),
                     nameof(ItemIndex), nameof(SelectedItem), nameof(HasSelection), nameof(CanSkip), nameof(SkipToolTip), nameof(CanReset),
                     nameof(CanRemove), nameof(CanEditSlides), nameof(IsCopy), nameof(CanRevert), nameof(RevertToolTip), nameof(CanUndo),
                     nameof(CanRedo), nameof(UndoToolTip), nameof(RedoToolTip), nameof(Notices), nameof(UnfilledCount),
                     nameof(VariablesHeader), nameof(FirstUnfilledIndex), nameof(IsFilling), nameof(AddButtonText), nameof(SearchHeading), nameof(NewShowFillToolTip),
                     nameof(CanClear), nameof(IsFilled), nameof(ClearToolTip), nameof(IsScriptureSelected),
                 })
        {
            OnPropertyChanged(name);
        }
    }

    /// <summary>
    /// SVC-031, CAT-006: selecting a Placeholder puts the search in fill mode with its filters (a deleted Category counts
    /// as Any); selecting anything else puts the search back as it was.
    /// </summary>
    private void UpdateFillMode()
    {
        if (SelectedItem is PlaceholderItem { Placeholder: var spec } placeholder)
        {
            if (filling is { } current && current.Id == placeholder.Id && current.Spec == spec) return;
            filling = (placeholder.Id, spec);
            var deleted = spec.CategoryFilter is { } category && library.Categories.All(c => c.Id != category);
            Search.EnterFill(spec.Label, spec.KindFilter, spec.CategoryFilter, deleted);
        }
        else if (filling is not null)
        {
            filling = null;
            Search.ExitFill();
        }
    }

    /// <summary>
    /// The slide rows, rebuilt only when the selected item, its Show or the Variables changed (or Templates and settings
    /// did): a value change redraws the thumbnails with it (decision 9).
    /// </summary>
    private void RefreshSlides()
    {
        var item = SelectedItem;
        var show = SelectedShow;
        if (ReferenceEquals(item, slidesShown.Item) && ReferenceEquals(show, slidesShown.Show) && slidesShown.Variables == Service.Variables) return;
        slidesShown = (item, show, Service.Variables);
        if (item is null || show is null)
        {
            Slides = [];
            return;
        }

        var inSequence = sequence.Items[itemIndex].Slides;
        var rows = new List<ServiceEditorSlideRow>();
        for (var n = 0; n < show.Slides.Length; n++)
        {
            var slide = show.Slides[n];
            var row = new ServiceEditorSlideRow(n + 1, ServiceItemRow.SlideText(slide, n), inSequence[n].IsSkipped, SlideTitleColors.Of(slide)?.Hex);
            rows.Add(row);
            if (thumbnails is not null) LoadThumbnail(row, ModelOf(slide, show, item));
        }
        Slides = rows;
    }

    /// <summary>
    /// The Variables rows, recomputed when the items or the values changed. Rows keep their objects while the names
    /// stay in place, so a commit doesn't take the focus away. Each row's "too long" mark and Long text thumbnail come
    /// from the slides (not skipped) that use it, resolved with this Service and laid out as the renderer does (SLD-028).
    /// </summary>
    private void RefreshVariables()
    {
        if (variablesShown.Items == Service.Items && variablesShown.Variables == Service.Variables) return;
        variablesShown = (Service.Items, Service.Variables);

        var domainRows = ServiceVariables.Rows(Service, library.FindShow, library.Settings);
        string UsedIn(VariableRow row) => string.Join(", ", row.UsedIn.Select(id => items.First(i => i.ItemId == id).Title));
        var firstUnused = domainRows.ToList().FindIndex(r => !r.IsUsed);

        var keep = variables.Count == domainRows.Length && variables.Zip(domainRows).All(p => p.First.Name == p.Second.Name);
        if (keep)
        {
            for (var i = 0; i < domainRows.Length; i++) variables[i].Update(domainRows[i], UsedIn(domainRows[i]), i == firstUnused);
        }
        else
        {
            variables.Clear();
            for (var i = 0; i < domainRows.Length; i++)
                variables.Add(new ServiceVariableRow(domainRows[i], UsedIn(domainRows[i]), i == firstUnused, (row, value) => SetVariable(row.Name, value)));
        }
        MarkVariables();
    }

    /// <summary>The owner list and the selected owner's Actions; the list view-model is kept while the owner stays.</summary>
    private void RefreshActions()
    {
        var owners = new List<ActionOwnerRow> { new("Service", Service.Actions.IsEmpty ? null : "⚡") };
        owners.AddRange(Service.Items.Select((item, n) => new ActionOwnerRow($"{n + 1}. {items[n].Title}", item.Actions.IsEmpty ? null : "⚡")));
        if (!actionOwners.SequenceEqual(owners)) ActionOwners = owners;

        var index = ActionOwnerIndex; // a removed item falls back to the Service
        actionOwner = index > 0 ? Service.Items[index - 1].Id : null;
        var kind = index > 0 && Service.Items[index - 1] is PlaceholderItem ? "Placeholder" : "Show";
        var heading = index > 0
            ? $"{kind} {index} \"{items[index - 1].Title}\" Actions in this Service"
            : "Service Actions";

        if (actions is null || actionOwner != actionsShown)
        {
            actionsShown = actionOwner;
            actions = actionOwner is { } id
                ? new ActionListViewModel(ActionLevel.ServiceItem, heading, () => ItemActions(id), a => SetItemActions(id, a), ActionTargetsOfService, id)
                : new ActionListViewModel(ActionLevel.Service, heading, () => Service.Actions, a => Change(Service with { Actions = a }), ActionTargetsOfService);
            OnPropertyChanged(nameof(Actions));
        }
        else
        {
            actions.Heading = heading;
            actions.Refresh();
        }
        OnPropertyChanged(nameof(ActionOwnerIndex));
    }

    private ImmutableArray<TriggeredAction> ItemActions(Id<ServiceItem> id) => Service.Items.FirstOrDefault(i => i.Id == id)?.Actions ?? [];

    private void SetItemActions(Id<ServiceItem> id, ImmutableArray<TriggeredAction> changed)
    {
        if (Service.Items.FirstOrDefault(i => i.Id == id) is { } item) Change(ServiceItems.Replace(Service, item with { Actions = changed }));
    }

    /// <summary>Every item (Go to item) with its slides, Skipped ones too (Go to slide, LIVE-017), and the Library's Timers.</summary>
    private ActionTargets ActionTargetsOfService() => new(
        true,
        [],
        [.. Service.Items.Select((item, n) => new ActionTargetItem(
            item.Id,
            $"{n + 1}. {items[n].Title}",
            ActionTargets.SlidesOf(sequence.Items[n].Show, k => sequence.Items[n].Slides[k].IsSkipped)))],
        ActionTargets.TimersOf(library.Settings));

    private void MarkVariables()
    {
        var tooLong = new HashSet<string>(VariableNames.Comparer);
        var firstSlide = new Dictionary<string, RenderModel>(VariableNames.Comparer);
        var canvas = Placement.CanvasSize(new PixelSize(1920, 1080), library.Settings.Canvas);
        for (var n = 0; n < Service.Items.Length; n++)
        {
            var entry = sequence.Items[n];
            if (entry.Show is not { } show) continue;
            for (var k = 0; k < show.Slides.Length; k++)
            {
                var slide = show.Slides[k];
                var names = slide.TextBoxes.ToDictionary(b => b.Id, b => ServiceVariables.NamesIn(b.Content).ToList());
                if (entry.Slides[k].IsSkipped || names.Values.All(v => v.Count == 0)) continue;

                var model = ModelOf(slide, show, Service.Items[n]);
                foreach (var name in names.Values.SelectMany(v => v)) firstSlide.TryAdd(name, model);
                foreach (var box in model.TextBoxes)
                {
                    if (box.SourceId is { } id && names.TryGetValue(id, out var used) && used.Count > 0 && TextLayout.Layout(box, canvas).Overflows)
                        tooLong.UnionWith(used);
                }
            }
        }

        foreach (var row in variables)
        {
            row.IsTooLong = tooLong.Contains(row.Name);
            if (row.IsLongText && thumbnails is not null && firstSlide.TryGetValue(row.Name, out var model)) LoadThumbnail(row, model);
            else row.Thumbnail = null;
        }
    }

    private async void LoadThumbnail(ServiceVariableRow row, RenderModel model)
    {
        try
        {
            row.Thumbnail = await thumbnails!(model);
        }
        catch (Exception)
        {
            // A missing thumbnail is cosmetic; the provider logs its own failures.
        }
    }

    private RenderModel ModelOf(Slide slide, Show show, ServiceItem item) => SlideResolver.Resolve(slide, new ResolutionContext
    {
        Templates = library.TemplateSet,
        Library = library.Settings,
        Show = show,
        Service = Service,
        Position = SlidePosition.For(show, slide, item),
    });

    private async void LoadThumbnail(ServiceEditorSlideRow row, RenderModel model)
    {
        try
        {
            row.Thumbnail = await thumbnails!(model);
        }
        catch (Exception)
        {
            // A missing thumbnail is cosmetic; the provider logs its own failures.
        }
    }
}
