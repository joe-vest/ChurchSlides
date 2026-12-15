using System.Windows;
using ChurchSlides.App.Catalog;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The Catalog window (one at a time, C2.4 decision 2) and the open Show editor windows: one per Show (opening it again
/// brings it forward, C2.3 decision 15). Passes Library changes on to them (LIB-007) and runs every editor's close flow
/// before the app exits.
/// </summary>
public sealed class ShowEditors : IDisposable
{
    private readonly Composition composition;
    private readonly FileLog log;
    private readonly List<ShowEditorWindow> open = [];
    private CatalogWindow? catalog;

    /// <summary>An editor window closed: Home checks the waiting drafts again (SAFE-004, C9.1 decision 4).</summary>
    public event Action? EditorClosed;

    public ShowEditors(Composition composition, FileLog log)
    {
        this.composition = composition;
        this.log = log;
        composition.LibraryChanged += OnLibraryChanged;
    }

    /// <summary>Catalog (C2.4 decision 2): opens the Catalog window, or brings it forward.</summary>
    public void OpenCatalog()
    {
        if (catalog is not null)
        {
            catalog.Activate();
            return;
        }

        var prompts = new CatalogPrompts();
        CatalogWindow? window = null;
        var vm = new CatalogViewModel(composition.Loaded, composition.Search, composition.Catalog(IsOpen), prompts, IsOpen, id => Open(id, window!),
            composition.Library.UsageLogs, composition.Clock, log.Write);
        window = new CatalogWindow(vm);
        prompts.Owner = window;
        composition.UsageLogSaved += vm.OnUsageLogSaved; // C10.4 decision 6
        window.Closed += (_, _) =>
        {
            composition.UsageLogSaved -= vm.OnUsageLogSaved;
            catalog = null;
        };
        catalog = window;
        window.Show();
    }

    /// <summary>The open windows, for the leak tests (C9.2 decision 4).</summary>
    internal IEnumerable<Window> Windows => catalog is null ? open : [catalog, .. open];

    /// <summary>Whether an editor has the Show open (C2.4 decision 6).</summary>
    public bool IsOpen(Id<Show> id) => open.Any(w => w.Edits(id));

    /// <summary>Opens the catalog Show at <paramref name="slideIndex"/>, or brings its editor forward at that slide.</summary>
    public void Open(Id<Show> id, Window owner, int slideIndex = 0)
    {
        if (open.FirstOrDefault(w => w.Edits(id)) is { } existing)
        {
            existing.ViewModel.SlideIndex = slideIndex;
            existing.Activate();
            return;
        }
        if (composition.EditShow(id, out var problem) is not { } session)
        {
            MessageBox.Show(owner, problem, "ChurchSlides");
            return;
        }

        var window = OpenWindow(new CatalogShowTarget(session), owner, slideIndex);
        window.Closed += (_, _) =>
        {
            open.Remove(window);
            EditorClosed?.Invoke();
        };
        open.Add(window);
    }

    /// <summary>A Show editor window on <paramref name="target"/>, shown (also for a Service copy, C2.5 decision 12).</summary>
    public ShowEditorWindow OpenWindow(IShowEditTarget target, Window owner, int slideIndex)
    {
        var prompts = new WindowPrompts(owner);
        var vm = new ShowEditorViewModel(target, composition.Loaded, prompts, composition.ThumbnailAsync, slideIndex, composition.ImportImage, composition.AudioTools(), composition.ScriptureEditing(), composition.Search.Tags,
            composition.SlidePane());
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu);
        prompts.Owner = window;
        window.Show();
        return window;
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
        catalog?.ViewModel.OnLibraryChanged();
        foreach (var window in open)
            window.ViewModel.OnLibraryChanged(changes);
    }
}
