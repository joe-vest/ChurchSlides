using System.Windows;
using System.Windows.Media;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The open Show editor windows: one per Show (opening it again brings it forward, C2.3 decision 15). Passes Library
/// changes on to them (LIB-007) and runs every editor's close flow before the app exits.
/// </summary>
public sealed class ShowEditors : IDisposable
{
    private readonly Composition composition;
    private readonly FileLog log;
    private readonly List<ShowEditorWindow> open = [];

    public ShowEditors(Composition composition, FileLog log)
    {
        this.composition = composition;
        this.log = log;
        composition.LibraryChanged += OnLibraryChanged;
    }

    /// <summary>Edit Show… (decision 2): the Show picker, then the editor.</summary>
    public void Pick(Window owner)
    {
        if (ShowPicker.Choose(owner, composition.Loaded.Shows) is { } id)
            Open(id, owner);
    }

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
