using ChurchSlides.App.Catalog;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.App.Tests.Catalog;

/// <summary>
/// The Catalog's pieces against a temp sample Library, wired as Composition wires them (our own changes go into the
/// search, then to the view-model), without the render thread or windows.
/// </summary>
internal sealed class CatalogHarness : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-catalog-" + Guid.NewGuid().ToString("N"));

    public CatalogHarness()
    {
        Library = new FolderLibrary(Path.Combine(root, "Library"));
        Assert.Empty(SampleLibrary.Write(Library));
        Loaded = LoadedLibrary.Load(Library);
        Search.Load(Loaded.Shows);
        Operations = new CatalogOperations(Library, Loaded, new FileDraftStore(new LocalDataPaths(Path.Combine(root, "Local"))), OpenInEditor.Contains, OnChanged);
        ViewModel = new CatalogViewModel(Loaded, Search, Operations, Prompts, OpenInEditor.Contains, Opened.Add, Library.UsageLogs, Clock, Log.Add);
    }

    public FolderLibrary Library { get; }
    public LoadedLibrary Loaded { get; }
    public CatalogSearch Search { get; } = new();
    public CatalogOperations Operations { get; }
    public CatalogViewModel ViewModel { get; }
    public FakeCatalogPrompts Prompts { get; } = new();
    public HashSet<Id<Show>> OpenInEditor { get; } = [];
    public HarnessClock Clock { get; } = new();

    /// <summary>The app.log lines.</summary>
    public List<string> Log { get; } = [];

    /// <summary>The Shows the view-model asked to open in (or bring forward in) an editor.</summary>
    public List<Id<Show>> Opened { get; } = [];

    public Id<Category> CategoryNamed(string name) => Loaded.Categories.Single(c => c.Name == name).Id;

    public Show ShowTitled(string title) => Loaded.Shows.Single(s => s.Title == title);

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private void OnChanged(LibraryChanges changes)
    {
        foreach (var id in changes.Shows)
        {
            if (Loaded.FindShow(id) is { } show) Search.Upsert(show);
            else Search.Remove(id);
        }
        ViewModel.OnLibraryChanged();
    }
}

internal sealed class HarnessClock : IClock
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);
}

/// <summary>Answers the Catalog's questions from queues and records what was asked.</summary>
internal sealed class FakeCatalogPrompts : ICatalogPrompts
{
    public Queue<NewShowAnswer?> NewShows { get; } = new();
    public Queue<string?> Texts { get; } = new();
    public Queue<Id<Category>?> Categories { get; } = new();
    public Queue<bool> Confirms { get; } = new();
    public List<string> Asked { get; } = [];
    public List<string> Errors { get; } = [];

    /// <summary>The preset Category of the last New or Category question.</summary>
    public Id<Category>? LastPreset { get; private set; }

    public NewShowAnswer? AskNewShow(string heading, IReadOnlyList<Category> categories, Id<Category> preset)
    {
        Asked.Add(heading);
        LastPreset = preset;
        return NewShows.Dequeue();
    }

    public string? AskText(string message, string initial)
    {
        Asked.Add(message);
        return Texts.Dequeue();
    }

    public Id<Category>? AskCategory(string message, IReadOnlyList<Category> categories, Id<Category>? preset)
    {
        Asked.Add(message);
        LastPreset = preset;
        return Categories.Dequeue();
    }

    public bool Confirm(string message, string action)
    {
        Asked.Add(message);
        return Confirms.Dequeue();
    }

    public Queue<string?> Folders { get; } = new();

    public string? ChooseFolder(string title)
    {
        Asked.Add(title);
        return Folders.Dequeue();
    }

    public void ShowError(string message) => Errors.Add(message);
}
