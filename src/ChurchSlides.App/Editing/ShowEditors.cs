using System.Windows;
using System.Windows.Media;
using ChurchSlides.App.Catalog;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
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
        var vm = new CatalogViewModel(composition.Loaded, composition.Search, composition.Catalog(IsOpen), prompts, IsOpen, id => Open(id, window!));
        window = new CatalogWindow(vm);
        prompts.Owner = window;
        window.Closed += (_, _) => catalog = null;
        catalog = window;
        window.Show();
    }

    /// <summary>Whether an editor has the Show open (C2.4 decision 6).</summary>
    public bool IsOpen(Id<Show> id) => open.Any(w => w.Edits(id));

    public void Open(Id<Show> id, Window owner)
    {
        if (open.FirstOrDefault(w => w.Edits(id)) is { } existing)
        {
            existing.Activate();
            return;
        }
        if (composition.EditShow(id, out var problem) is not { } session)
        {
            MessageBox.Show(owner, problem, "ChurchSlides");
            return;
        }

        var prompts = new WindowPrompts(owner);
        var vm = new ShowEditorViewModel(session, composition.Loaded, prompts, ThumbnailAsync);
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log);
        prompts.Owner = window;
        window.Closed += (_, _) => open.Remove(window);
        open.Add(window);
        window.Show();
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

    private async Task<ImageSource?> ThumbnailAsync(RenderModel model)
    {
        try
        {
            return await composition.Thumbnails.GetAsync(model);
        }
        catch (Exception e)
        {
            log.Error("Editor thumbnail failed", e);
            return null;
        }
    }
}
