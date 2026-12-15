using System.Windows.Media;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Tests.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.App.Tests.Services;

/// <summary>
/// The Services window and Service editor against a temp sample Library, wired as Composition wires them (our own
/// changes go into the loaded Library, then to the view-models), without the render thread or windows. Today is
/// Tuesday 1 December 2026; the sample Service is dated Sunday 6 December.
/// </summary>
internal sealed class ServicesHarness : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-services-" + Guid.NewGuid().ToString("N"));
    private readonly List<ServiceEditorViewModel> editors = [];

    public ServicesHarness()
    {
        Library = new FolderLibrary(Path.Combine(root, "Library"));
        Assert.Empty(SampleLibrary.Write(Library));
        Loaded = LoadedLibrary.Load(Library);
        Search.Load(Loaded.Shows);
        Drafts = new FileDraftStore(new LocalDataPaths(Path.Combine(root, "Local")));
        Operations = new ServiceOperations(Library, Loaded, Drafts, Presenting.Contains, OpenInEditor.Contains, OnChanged);
        Templates = new ServiceTemplateOperations(Library, Loaded, OnChanged);
        ViewModel = new ServicesViewModel(Loaded, Operations, Templates, Prompts, Clock, Presenting.Contains, OpenInEditor.Contains, Opened.Add);
    }

    public FolderLibrary Library { get; }
    public LoadedLibrary Loaded { get; }
    public CatalogSearch Search { get; } = new();
    public FileDraftStore Drafts { get; }
    public ServiceOperations Operations { get; }
    public ServiceTemplateOperations Templates { get; }
    public ServicesViewModel ViewModel { get; }
    public FakeServicePrompts Prompts { get; } = new();
    public FakeClock Clock { get; } = new();
    public HashSet<Id<Service>> Presenting { get; } = [];
    public HashSet<Id<Service>> OpenInEditor { get; } = [];

    /// <summary>The Services the Services window asked to open in (or bring forward in) an editor.</summary>
    public List<Id<Service>> Opened { get; } = [];

    public Show ShowTitled(string title) => Loaded.Shows.Single(s => s.Title == title);

    public Service OnDisk(Id<Service> id) => Library.Services.Load(id)!.Result.Value!;

    /// <summary>A Service editor on the Service, its saves applied as Composition applies them.</summary>
    public ServiceEditorViewModel Edit(Id<Service>? id = null, Func<RenderModel, Task<ImageSource?>>? thumbnails = null, ScriptureEditing? scripture = null)
    {
        var session = ServiceEditSession.Open(Library, Drafts, id ?? SampleLibrary.ServiceId, Clock, Saved, Loaded.FindShow, out var problem)
                      ?? throw new InvalidOperationException(problem);
        var editor = new ServiceEditorViewModel(session, Loaded, Search, Prompts, thumbnails, Templates, scripture);
        editors.Add(editor);
        return editor;
    }

    /// <summary>A change from elsewhere, as the watcher reports it after reloading.</summary>
    /// <summary>Edit slides… on item <paramref name="index"/>, opened in a Show editor as the window layer opens a copy.</summary>
    public ShowEditorViewModel EditCopy(ServiceEditorViewModel editor, int index, int slideIndex = 0, FakePrompts? prompts = null)
    {
        editor.ItemIndex = index;
        var opening = Assert.IsType<SlideEditOpening.ServiceCopy>(editor.EditSlides(slideIndex));
        return new ShowEditorViewModel(opening.Target, Loaded, prompts ?? new FakePrompts(), slideIndex: slideIndex);
    }

    public void ChangedElsewhere(Service service)
    {
        Assert.True(Library.Services.Save(service, Library.Services.Load(service.Id)?.Stamp).Succeeded);
        Loaded.Put(service);
        var changes = new LibraryChanges(new HashSet<Id<Service>> { service.Id }, new HashSet<Id<Show>>(), false, false, false);
        ViewModel.OnLibraryChanged();
        foreach (var editor in editors) editor.OnLibraryChanged(changes);
    }

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private void Saved(Service service)
    {
        Loaded.Put(service);
        OnChanged(LibraryChanges.Own(service.Id));
    }

    private void OnChanged(LibraryChanges changes)
    {
        ViewModel.OnLibraryChanged();
        foreach (var editor in editors) editor.OnLibraryChanged(changes);
    }
}

internal sealed class FakeClock : IClock
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
}

/// <summary>Answers the Services window's and Service editor's questions from queues and records what was asked.</summary>
internal sealed class FakeServicePrompts : IServicePrompts
{
    public Queue<ServiceNameAnswer?> Names { get; } = new();
    public Queue<NewServiceAnswer?> NewServices { get; } = new();
    public Queue<string?> Texts { get; } = new();
    public Queue<PlaceholderSpec?> Placeholders { get; } = new();
    public Queue<string?> TemplateNames { get; } = new();
    public Queue<bool> Confirms { get; } = new();
    public Queue<CloseChoice> Close { get; } = new();
    public Queue<ConflictChoice> Conflicts { get; } = new();
    public Queue<bool> Drafts { get; } = new();
    public Queue<SongEditChoice> SongEdits { get; } = new();
    public List<string> Asked { get; } = [];
    public List<string> Errors { get; } = [];

    /// <summary>The preset name and date of the last New or Duplicate question.</summary>
    public (string Name, DateOnly Date)? LastPreset { get; private set; }

    /// <summary>What the last New Service question offered: the templates, the start and the preset name and date.</summary>
    public (IReadOnlyList<ServiceTemplate> Templates, Id<ServiceTemplate>? StartFrom, string Name, DateOnly Date)? LastNew { get; private set; }

    /// <summary>The items the last Save as Service Template question said would be left out.</summary>
    public IReadOnlyList<LeftOutItem> LastLeftOut { get; private set; } = [];

    /// <summary>The name the last Save as Service Template question was preset to.</summary>
    public string? LastTemplateNamePreset { get; private set; }

    public NewServiceAnswer? AskNewService(IReadOnlyList<ServiceTemplate> templates, Id<ServiceTemplate>? startFrom, string name, DateOnly date)
    {
        Asked.Add("New Service");
        LastNew = (templates, startFrom, name, date);
        return NewServices.Dequeue();
    }

    public string? AskText(string heading, string message, string text)
    {
        Asked.Add(heading);
        return Texts.Dequeue();
    }

    public PlaceholderSpec? AskPlaceholder(string heading, PlaceholderSpec? current, IReadOnlyList<Category> categories)
    {
        Asked.Add(heading);
        return Placeholders.Dequeue();
    }

    public string? AskServiceTemplateName(string name, IReadOnlyList<LeftOutItem> leftOut)
    {
        Asked.Add("Save as Service Template");
        LastTemplateNamePreset = name;
        LastLeftOut = leftOut;
        return TemplateNames.Dequeue();
    }

    public ServiceNameAnswer? AskNameAndDate(string heading, string name, DateOnly date)
    {
        Asked.Add(heading);
        LastPreset = (name, date);
        return Names.Dequeue();
    }

    public bool Confirm(string message, string action)
    {
        Asked.Add(message);
        return Confirms.Dequeue();
    }

    public CloseChoice AskSaveChanges(string title)
    {
        Asked.Add("close");
        return Close.Dequeue();
    }

    public ConflictChoice AskChangedElsewhere(string title)
    {
        Asked.Add("conflict");
        return Conflicts.Dequeue();
    }

    public bool AskRestoreDraft(string title, bool stale)
    {
        Asked.Add("draft");
        return Drafts.Dequeue();
    }

    public SongEditChoice AskSongEdit(string title)
    {
        Asked.Add("song");
        return SongEdits.Dequeue();
    }

    public string? AskName(string what) => throw new NotSupportedException("The Service editor asks for no names.");

    public string? ChooseImage() => throw new NotSupportedException("The Service editor asks for no images.");

    public string? ChoosePicture() => throw new NotSupportedException("The Service editor asks for no pictures.");

    public string? ChooseAudio() => throw new NotSupportedException("The Service editor asks for no audio.");

    public bool AskInsertScripture(InsertScriptureViewModel dialog) => throw new NotSupportedException("Insert Scripture is in the Show editor.");

    public string? AskAutoAdvance(string seconds) => throw new NotSupportedException("Auto-advance is in the Show editor.");

    public bool AskDetachOnMove() => throw new NotSupportedException("Boxes are moved in the Show editor.");

    public void ShowError(string message) => Errors.Add(message);
}
