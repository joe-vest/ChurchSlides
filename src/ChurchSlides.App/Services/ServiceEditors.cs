using System.Windows;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Services;

/// <summary>
/// The Services window (one at a time) and the open Service editor windows: one per Service, opening it again brings it
/// forward (C2.5 decision 2). Passes Library changes on to them and runs every editor's close flow before the app exits.
/// </summary>
public sealed class ServiceEditors : IDisposable
{
    private readonly Composition composition;
    private readonly List<ServiceEditorWindow> open = [];
    private ServicesWindow? services;

    public ServiceEditors(Composition composition)
    {
        this.composition = composition;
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
            composition.Loaded, composition.Services(composition.IsPresenting, IsOpen), prompts, composition.Clock,
            composition.IsPresenting, IsOpen, id => Open(id, window!));
        window = new ServicesWindow(vm);
        prompts.Owner = window;
        window.Closed += (_, _) => services = null;
        services = window;
        window.Show();
    }

    /// <summary>Whether an editor has the Service open (decision 5).</summary>
    public bool IsOpen(Id<Service> id) => open.Any(w => w.Edits(id));

    /// <summary>Opens the Service in its editor, or brings that editor forward.</summary>
    public void Open(Id<Service> id, Window? owner)
    {
        if (open.FirstOrDefault(w => w.Edits(id)) is { } existing)
        {
            existing.Activate();
            return;
        }
        if (composition.EditService(id, out var problem) is not { } session)
        {
            new ServicePrompts(owner).ShowError(problem ?? "The Service can't be opened.");
            return;
        }

        var prompts = new ServicePrompts(owner);
        var vm = new ServiceEditorViewModel(session, composition.Loaded, composition.Search, prompts, composition.ThumbnailAsync);
        var window = new ServiceEditorWindow(vm);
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
        services?.ViewModel.OnLibraryChanged();
        foreach (var window in open)
            window.ViewModel.OnLibraryChanged(changes);
    }
}
