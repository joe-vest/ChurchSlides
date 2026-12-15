using ChurchSlides.App.Editing;
using ChurchSlides.App.Templates;
using ChurchSlides.App.Tests.Catalog;
using ChurchSlides.App.Tests.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Templates;

/// <summary>
/// The Templates window's and Template editor's pieces against a temp sample Library, wired as Composition wires them
/// (saves go into the loaded Library and are reported), without the render thread or windows.
/// </summary>
internal sealed class TemplatesHarness : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-templates-" + Guid.NewGuid().ToString("N"));

    public TemplatesHarness()
    {
        Library = new FolderLibrary(Path.Combine(root, "Library"));
        Assert.Empty(SampleLibrary.Write(Library));
        Loaded = LoadedLibrary.Load(Library);
        Drafts = new FileDraftStore(new LocalDataPaths(Path.Combine(root, "Local")));
        Operations = new TemplateOperations(Library, Loaded, Drafts, OpenInEditor.Contains, OnChanged);
        ViewModel = new TemplatesViewModel(Loaded, Operations, Prompts, OpenInEditor.Contains, Opened.Add);
    }

    public FolderLibrary Library { get; }
    public LoadedLibrary Loaded { get; }
    public FileDraftStore Drafts { get; }
    public TemplateOperations Operations { get; }
    public TemplatesViewModel ViewModel { get; }
    public FakeCatalogPrompts Prompts { get; } = new();
    public FakeTemplatePrompts EditorPrompts { get; } = new();

    /// <summary>This computer's fonts: every font the sample Templates use, and Georgia.</summary>
    public InstalledFonts Installed => new([.. Loaded.Templates.SelectMany(t => t.Boxes).Select(b => b.Defaults.FontFamily), "Georgia"]);
    public FakeClock Clock { get; } = new();
    public HashSet<Id<Template>> OpenInEditor { get; } = [];
    public List<Id<Template>> Opened { get; } = [];
    public List<LibraryChanges> Changes { get; } = [];

    public static Id<Template> IdNamed(ILibrary library, string name) =>
        library.Templates.LoadAll().Select(f => f.Result.Value!).Single(t => t.Name == name).Id;

    public Template Named(string name) => Loaded.Templates.Single(t => t.Name == name);

    /// <summary>An editor on the named Template, its saves going into the loaded Library as Composition's do.</summary>
    public TemplateEditorViewModel OpenEditor(string name)
    {
        var session = TemplateEditSession.Open(Library, Loaded, Drafts, Named(name).Id, Clock, OnSaved, out var problem)
            ?? throw new InvalidOperationException(problem);
        return new TemplateEditorViewModel(session, Operations, Loaded, EditorPrompts, Installed);
    }

    /// <summary>A small PNG outside the Library folder, for Choose image.</summary>
    public string ImageOutsideTheLibrary(string name)
    {
        var folder = Path.Combine(root, "Pictures");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        File.WriteAllBytes(path, Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
        return path;
    }

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private void OnSaved(Template template)
    {
        Loaded.Put(template);
        OnChanged(LibraryChanges.OwnTemplates());
    }

    private void OnChanged(LibraryChanges changes)
    {
        Changes.Add(changes);
        ViewModel.OnLibraryChanged();
    }

    internal sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }
}

/// <summary>Answers the Template editor's questions from queues and records what was asked.</summary>
internal sealed class FakeTemplatePrompts : ITemplateEditorPrompts
{
    private readonly FakePrompts editor = new();

    public Queue<CloseChoice> Close => editor.Close;
    public Queue<ConflictChoice> Conflicts => editor.Conflicts;
    public Queue<string?> Texts { get; } = new();
    public Queue<bool> Confirms { get; } = new();
    public Queue<string?> Images { get; } = new();

    public Queue<string?> Pictures { get; } = new();
    public List<string> Asked => editor.Asked;
    public List<string> Errors => editor.Errors;
    public List<string> Confirmations { get; } = [];

    public CloseChoice AskSaveChanges(string title) => editor.AskSaveChanges(title);

    public ConflictChoice AskChangedElsewhere(string title) => editor.AskChangedElsewhere(title);

    public bool AskRestoreDraft(string title, bool stale) => editor.AskRestoreDraft(title, stale);

    public string? AskName(string what) => editor.AskName(what);

    public void ShowError(string message) => editor.ShowError(message);

    public string? AskText(string message, string initial)
    {
        Asked.Add(message);
        return Texts.Dequeue();
    }

    public bool Confirm(string message, string action)
    {
        Confirmations.Add(message);
        return Confirms.Dequeue();
    }

    public string? ChooseImage() => Images.Dequeue();

    public string? ChoosePicture() => Pictures.Dequeue();

    public string? ChooseAudio() => throw new NotSupportedException("The Template editor asks for no audio.");

    public bool AskInsertScripture(InsertScriptureViewModel dialog) => throw new NotSupportedException("The Template editor has no Insert Scripture.");

    public bool AskDetachOnMove() => throw new NotSupportedException("A Template Box has nothing to detach from.");

    public string? AskAutoAdvance(string seconds) => throw new NotSupportedException("The Template editor has no Actions.");
}
