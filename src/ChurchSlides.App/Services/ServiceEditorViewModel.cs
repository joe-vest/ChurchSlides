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
using ChurchSlides.Storage.Search;

namespace ChurchSlides.App.Services;

/// <summary>An item in the Service editor's list (C2.5 decision 6).</summary>
public sealed record ServiceEditorItemRow(int Number, Id<ServiceItem> ItemId, string Title, string Kind, string? Status, bool IsModified, int SkippedCount)
{
    /// <summary>"2 skipped", or null when no slide is skipped.</summary>
    public string? SkippedNote => SkippedCount > 0 ? $"{SkippedCount} skipped" : null;
}

/// <summary>A slide of the selected item: its Slide title, Skipped, and a thumbnail resolved against the Service.</summary>
public sealed class ServiceEditorSlideRow(int number, string label, bool isSkipped) : ObservableObject
{
    private ImageSource? thumbnail;

    public int Number { get; } = number;
    public string Label { get; } = label;

    /// <summary>Skipped in this Service (SVC-021): dimmed with "Skipped".</summary>
    public bool IsSkipped { get; } = isSkipped;

    public ImageSource? Thumbnail
    {
        get => thumbnail;
        internal set => SetProperty(ref thumbnail, value);
    }
}

/// <summary>
/// The Service editor (C2.5 decisions 6-9, 15): name and date, the item list, the slides of the selected item, Add from
/// the Catalog search, remove, move and drop, Skip and Include, Reset to catalog defaults, undo and redo over
/// whole-Service snapshots (SAFE-003), and the draft, Save and close flows of every editor (SAFE-001, LIB-006). Placeholders,
/// Scripture Items and missing Shows can be moved and removed, nothing else. Use on the UI thread.
/// </summary>
public sealed class ServiceEditorViewModel : ObservableObject
{
    public const int UndoSteps = 50;
    public const string EmptyNameReason = "A Service needs a name.";

    private readonly ServiceEditSession session;
    private readonly LoadedLibrary library;
    private readonly IServicePrompts prompts;
    private readonly Func<RenderModel, Task<ImageSource?>>? thumbnails;
    private readonly UndoHistory<Service, Id<ServiceItem>?> history = new(UndoSteps, VersionedFile.Serialize);
    private ServiceSequence sequence = null!;
    private IReadOnlyList<ServiceEditorItemRow> items = [];
    private IReadOnlyList<ServiceEditorSlideRow> slides = [];
    private (ServiceItem? Item, Show? Show) slidesShown;
    private int itemIndex = -1;
    private string? draftNotice;
    private string? elsewhereNotice;

    public ServiceEditorViewModel(
        ServiceEditSession session,
        LoadedLibrary library,
        ICatalogSearch search,
        IServicePrompts prompts,
        Func<RenderModel, Task<ImageSource?>>? thumbnails = null)
    {
        this.session = session;
        this.library = library;
        this.prompts = prompts;
        this.thumbnails = thumbnails;
        Search = new ShowSearchViewModel(search, () => library.Categories);
        draftNotice = EditorFlows.OfferDraft(session, prompts, session.Draft.Name, "Service");
        StartOver();
    }

    public Service Service => session.Draft;

    public Id<Service> ServiceId => session.Id;

    public bool IsDirty => session.IsDirty;

    /// <summary>"Sunday Service · 6 Dec 2026" with a dot while there are unsaved changes.</summary>
    public string Title => string.Create(CultureInfo.CurrentCulture, $"{Service.Name} · {Service.Date:d MMM yyyy}") + (IsDirty ? " ●" : "");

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

    /// <summary>Skip and Include work on the selected item's slides; not for a Show with cued audio (SVC-025).</summary>
    public bool CanSkip => SelectedItem is ShowItem && SelectedShow is { } show && SkipRules.CanSkip(show);

    /// <summary>The reason on the disabled Skip and Include, or null.</summary>
    public string? SkipToolTip => SelectedItem is ShowItem && SelectedShow is { } show && !SkipRules.CanSkip(show) ? SkipRules.CuedAudioReason : null;

    /// <summary>Reset to catalog defaults: references to a Show that is in the Catalog (SVC-028).</summary>
    public bool CanReset => SelectedItem is ShowReferenceItem && SelectedShow is not null;

    public bool CanUndo => history.CanUndo;

    public bool CanRedo => history.CanRedo;

    /// <summary>Draft restored, Service changed elsewhere.</summary>
    public IReadOnlyList<string> Notices => [.. new[] { draftNotice, elsewhereNotice }.OfType<string>()];

    /// <summary>The selected item's Show: the catalog Show of a reference, a copy's own Show, or null.</summary>
    private Show? SelectedShow => SelectedItem is { } item ? sequence.Items.First(i => i.ItemId == item.Id).Show : null;

    // ---- Items (decision 7; SVC-002, SVC-020, SVC-027) ----

    /// <summary>Enter, double-click or Add in the search.</summary>
    public void AddSelectedShow()
    {
        if (Search.Selected is { } row) AddShow(row.ShowId);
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
        if (SelectedItem is not { } item) return;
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

    /// <summary>The skips go back to the catalog Show's current Skipped marks (SVC-028).</summary>
    public void ResetToCatalog()
    {
        if (CanReset) ReplaceSelected(SkipRules.ResetToCatalog((ShowReferenceItem)SelectedItem!, SelectedShow!));
    }

    private void ReplaceSelected(ServiceItem item)
    {
        if (item != SelectedItem) Change(ServiceItems.Replace(Service, item), item.Id);
    }

    // ---- Undo (SAFE-003) ----

    public void Undo() => Restore(history.Undo());

    public void Redo() => Restore(history.Redo());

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
    public bool Save()
    {
        if (string.IsNullOrWhiteSpace(Service.Name))
        {
            prompts.ShowError(EmptyNameReason);
            return false;
        }
        var end = EditorFlows.Save(session, prompts, Service.Name);
        switch (end)
        {
            case SaveEnd.Saved:
                elsewhereNotice = null;
                draftNotice = null;
                Refresh();
                return true;

            case SaveEnd.Reloaded or SaveEnd.SavedAsCopy:
                elsewhereNotice = null;
                StartOver();
                return end == SaveEnd.SavedAsCopy;

            default:
                return false;
        }
    }

    /// <summary>True when the window may close: no changes, saved, or discarded (SAFE-001).</summary>
    public bool ConfirmClose() => EditorFlows.ConfirmClose(session, prompts, Service.Name, Save);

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
        Refresh();
    }

    // ---- Internals ----

    /// <summary>A change to the Service as one undo step, then the item <paramref name="select"/> (or the same one) is selected.</summary>
    private void Change(Service service, Id<ServiceItem>? select = null)
    {
        if (service == Service) return;
        var keep = select ?? SelectedItem?.Id;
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
        itemIndex = Service.Items.IsEmpty ? -1 : 0;
        slidesShown = default;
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
            return new ServiceEditorItemRow(n + 1, item.Id, title, kind, status, item is ShowCopyItem, entry.Slides.Count(s => s.IsSkipped));
        })];
        RefreshSlides();

        foreach (var name in new[]
                 {
                     nameof(Service), nameof(ServiceId), nameof(IsDirty), nameof(Title), nameof(Name), nameof(Date), nameof(PickerDate),
                     nameof(ItemIndex), nameof(SelectedItem), nameof(HasSelection), nameof(CanSkip), nameof(SkipToolTip), nameof(CanReset),
                     nameof(CanUndo), nameof(CanRedo), nameof(Notices),
                 })
        {
            OnPropertyChanged(name);
        }
    }

    /// <summary>The slide rows, rebuilt only when the selected item or its Show changed (or Templates and settings did).</summary>
    private void RefreshSlides()
    {
        var item = SelectedItem;
        var show = SelectedShow;
        if (ReferenceEquals(item, slidesShown.Item) && ReferenceEquals(show, slidesShown.Show)) return;
        slidesShown = (item, show);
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
            var row = new ServiceEditorSlideRow(n + 1, ServiceItemRow.SlideText(slide, n), inSequence[n].IsSkipped);
            rows.Add(row);
            if (thumbnails is not null) LoadThumbnail(row, ModelOf(slide, show, item));
        }
        Slides = rows;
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
