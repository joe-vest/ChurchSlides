using System.Windows;
using ChurchSlides.App.Catalog;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Templates;

/// <summary>
/// The Templates window (one at a time) and the open Template editor windows: one per Template, opening it again brings
/// it forward (C3.1 decision 2). Passes Library changes on to them (LIB-007) and runs every editor's close flow before
/// the app exits.
/// </summary>
public sealed class TemplateEditors : IDisposable
{
    private readonly Composition composition;
    private readonly FileLog log;
    private readonly List<TemplateEditorWindow> open = [];
    private TemplatesWindow? list;

    /// <summary>An editor window closed: Home checks the waiting drafts again (SAFE-004, C9.1 decision 4).</summary>
    public event Action? EditorClosed;

    public TemplateEditors(Composition composition, FileLog log)
    {
        this.composition = composition;
        this.log = log;
        composition.LibraryChanged += OnLibraryChanged;
    }

    /// <summary>Templates: opens the Templates window, or brings it forward.</summary>
    public void OpenTemplates()
    {
        if (list is not null)
        {
            list.Activate();
            return;
        }

        var prompts = new CatalogPrompts();
        TemplatesWindow? window = null;
        var vm = new TemplatesViewModel(composition.Loaded, composition.Templates(IsOpen), prompts, IsOpen, id => Open(id, window!));
        window = new TemplatesWindow(vm);
        prompts.Owner = window;
        window.Closed += (_, _) => list = null;
        list = window;
        window.Show();
    }

    /// <summary>The open windows, for the leak tests (C9.2 decision 4).</summary>
    internal IEnumerable<Window> Windows => list is null ? open : [list, .. open];

    /// <summary>Whether an editor has the Template open (decision 10: no rename or delete then).</summary>
    public bool IsOpen(Id<Template> id) => open.Any(w => w.ViewModel.TemplateId == id);

    /// <summary>Opens the Template in its editor, or brings that editor forward.</summary>
    public void Open(Id<Template> id, Window owner)
    {
        if (open.FirstOrDefault(w => w.ViewModel.TemplateId == id) is { } existing)
        {
            existing.Activate();
            return;
        }
        if (composition.EditTemplate(id, out var problem) is not { } session)
        {
            MessageBox.Show(owner, problem, "ChurchSlides");
            return;
        }

        var prompts = new TemplatePrompts(owner);
        var vm = new TemplateEditorViewModel(session, composition.Templates(IsOpen), composition.Loaded, prompts, composition.InstalledFonts);
        var window = new TemplateEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu);
        prompts.Owner = window;
        window.Closed += (_, _) =>
        {
            open.Remove(window);
            list?.ViewModel.OnEditorsChanged();
            EditorClosed?.Invoke();
        };
        open.Add(window);
        list?.ViewModel.OnEditorsChanged();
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
        list?.ViewModel.OnLibraryChanged();
        foreach (var window in open)
            window.ViewModel.OnLibraryChanged(changes);
    }
}
