using System.Windows;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Services;

/// <summary>
/// The Services window (one at a time) and the open Service editor windows: one per Service, opening it again brings it
/// forward (C2.5 decision 2), and the copy editors opened from them (decisions 10-13). Passes Library changes on to them
/// and runs every editor's close flow before the app exits.
/// </summary>
public sealed class ServiceEditors : IDisposable
{
    private readonly Composition composition;
    private readonly ShowEditors shows;
    private readonly List<ServiceEditorWindow> open = [];
    private readonly Dictionary<ServiceShowCopyTarget, ShowEditorWindow> copies = [];
    private ServicesWindow? services;

    /// <summary>An editor window closed: Home checks the waiting drafts again (SAFE-004, C9.1 decision 4).</summary>
    public event Action? EditorClosed;

    public ServiceEditors(Composition composition, ShowEditors shows)
    {
        this.composition = composition;
        this.shows = shows;
        composition.LibraryChanged += OnLibraryChanged;
    }

    /// <summary>Services: opens the Services window, or brings it forward.</summary>
    public void OpenServices()
    {
        if (services is not null)
        {
            services.Activate();
            return;
        }

        var prompts = new ServicePrompts(null);
        ServicesWindow? window = null;
        var vm = new ServicesViewModel(
            composition.Loaded, composition.Services(composition.IsPresenting, IsOpen), composition.ServiceTemplates(), prompts, composition.Clock,
            composition.IsPresenting, IsOpen, id => Open(id, window!));
        window = new ServicesWindow(vm);
        prompts.Owner = window;
        window.Closed += (_, _) => services = null;
        services = window;
        window.Show();
    }

    /// <summary>The open windows, for the leak tests (C9.2 decision 4).</summary>
    internal IEnumerable<Window> Windows => services is null ? open : [services, .. open];

    /// <summary>Whether an editor has the Service open (decision 5).</summary>
    public bool IsOpen(Id<Service> id) => open.Any(w => w.Edits(id));

    /// <summary>
    /// Opens the Service in its editor, or brings that editor forward, with the Show <paramref name="select"/> selected when
    /// given (the pre-service check's click, CHK-003).
    /// </summary>
    public void Open(Id<Service> id, Window? owner, Id<ServiceItem>? select = null)
    {
        if (open.FirstOrDefault(w => w.Edits(id)) is { } existing)
        {
            existing.Activate();
            if (select is { } item) existing.ViewModel.SelectItem(item);
            return;
        }
        if (composition.EditService(id, out var problem) is not { } session)
        {
            new ServicePrompts(owner).ShowError(problem ?? "The Service can't be opened.");
            return;
        }

        var prompts = new ServicePrompts(owner);
        var vm = new ServiceEditorViewModel(session, composition.Loaded, composition.Search, prompts, composition.ThumbnailAsync, composition.ServiceTemplates(), composition.ScriptureEditing());
        var window = new ServiceEditorWindow(vm);
        prompts.Owner = window;
        window.SlideEditRequested += opening => OpenSlides(opening, window);
        window.Closed += (_, _) =>
        {
            open.Remove(window);
            EditorClosed?.Invoke();
        };
        open.Add(window);
        window.Show();
        if (select is { } selected) vm.SelectItem(selected);
    }

    /// <summary>
    /// The operator window's Edit… (LIVE-042, C3.4 decision 1): the Service editor opens (or comes forward) with the item
    /// selected, then its Edit slides… runs at that slide. The editor stays open.
    /// </summary>
    public void EditFromOperator(Id<Service> serviceId, Id<ServiceItem> itemId, int slideIndex, Window? owner)
    {
        Open(serviceId, owner);
        if (open.FirstOrDefault(w => w.Edits(serviceId)) is not { } window || !window.ViewModel.SelectItem(itemId)) return;
        window.EditSlidesAt(slideIndex);
    }

    /// <summary>
    /// The operator window's Skip or Include (LIVE-043, C3.4 decisions 3 and 4): through the open Service editor when there
    /// is one, else a short-lived edit session. Saves at once. True when saved.
    /// </summary>
    public bool SkipFromOperator(Id<Service> serviceId, Id<ServiceItem> itemId, Id<Slide> slideId, bool skipped, Window? owner)
    {
        if (open.FirstOrDefault(w => w.Edits(serviceId)) is { } window)
            return window.ViewModel.SkipAndSave(itemId, slideId, skipped);
        var skipping = new ServiceSkipping(
            id =>
            {
                var session = composition.EditService(id, out var problem);
                return (session, problem);
            },
            composition.Loaded,
            composition.Drafts);
        return skipping.SetSkipped(serviceId, itemId, slideId, skipped, new ServicePrompts(owner));
    }

    /// <summary>Edit slides…: the catalog Song in the ordinary Show editor, or a copy editor on the Service's draft.</summary>
    private void OpenSlides(SlideEditOpening opening, ServiceEditorWindow owner)
    {
        switch (opening)
        {
            case SlideEditOpening.CatalogShow catalog:
                shows.Open(catalog.ShowId, owner, catalog.SlideIndex);
                break;

            case SlideEditOpening.ServiceCopy { Target: var target } when copies.TryGetValue(target, out var existing):
                existing.ViewModel.SlideIndex = opening.SlideIndex;
                existing.Activate();
                break;

            case SlideEditOpening.ServiceCopy { Target: var target }:
                var window = shows.OpenWindow(target, owner, opening.SlideIndex);
                void End() => window.Close();
                target.Ended += End;
                window.Closed += (_, _) =>
                {
                    target.Ended -= End;
                    copies.Remove(target);
                    target.Close();
                };
                copies.Add(target, window);
                break;
        }
    }

    /// <summary>Asks each editor with changes to save (SAFE-001). False when one was cancelled: the app stays open.</summary>
    public bool CloseAll()
    {
        foreach (var window in open.ToList())
        {
            window.Close();
            if (open.Contains(window)) return false;
        }
        return true;
    }

    public void Dispose() => composition.LibraryChanged -= OnLibraryChanged;

    private void OnLibraryChanged(LibraryChanges changes)
    {
        services?.ViewModel.OnLibraryChanged();
        foreach (var window in open)
            window.ViewModel.OnLibraryChanged(changes);
        foreach (var window in copies.Values.ToList())
            window.ViewModel.OnLibraryChanged(changes);
    }
}
