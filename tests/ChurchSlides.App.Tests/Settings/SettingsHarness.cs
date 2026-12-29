using ChurchSlides.App.Editing;
using ChurchSlides.App.Settings;
using ChurchSlides.App.Tests.Services;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Settings;

/// <summary>
/// The Settings window's view-model against a temp sample Library and temp local settings, wired as Composition wires it
/// (our own saves go into the loaded Library, then back to the view-model), without windows. Two displays: the main
/// one (<c>\\.\DISPLAY1</c>) and a projector (<c>\\.\DISPLAY2</c>).
/// </summary>
internal sealed class SettingsHarness : IDisposable
{
    public static readonly DisplayInfo Main = new(@"\\.\DISPLAY1", new PixelRect(0, 0, 1920, 1080), IsPrimary: true, RefreshHz: 60);
    public static readonly DisplayInfo Projector = new(@"\\.\DISPLAY2", new PixelRect(1920, 0, 1280, 800), IsPrimary: false, RefreshHz: 60);

    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-settings-" + Guid.NewGuid().ToString("N"));
    private SettingsViewModel? vm;

    public SettingsHarness()
    {
        LibraryFolder = Path.Combine(root, "Library");
        Library = new FolderLibrary(LibraryFolder);
        Assert.Empty(SampleLibrary.Write(Library));
        Loaded = LoadedLibrary.Load(Library);
        LocalStore = new LocalSettingsStore(new LocalDataPaths(Path.Combine(root, "Local")));
        Assert.Equal(SaveOutcome.Saved, LocalStore.Save(new LocalSettings { LibraryPath = LibraryFolder }).Outcome);
        Directory.CreateDirectory(Outside);
    }

    public string LibraryFolder { get; }
    public FolderLibrary Library { get; }
    public LoadedLibrary Loaded { get; }
    public LocalSettingsStore LocalStore { get; }
    public FakeSettingsPrompts Prompts { get; } = new();
    public List<DisplayInfo> Displays { get; } = [Main, Projector];
    public bool Presenting { get; set; }

    /// <summary>The fonts installed on this computer (C10.9 decision 3).</summary>
    public List<string> InstalledFontNames { get; } = ["Segoe UI", "Georgia", "Arial"];

    /// <summary>The phone remote: records what Save asked it to run (C8.1).</summary>
    public FakeRemoteSwitch Remote { get; } = new();

    /// <summary>The projectors: records what Save asked for (C11.5a).</summary>
    public FakeProjectorSwitch Projectors { get; } = new();

    /// <summary>This computer's COM ports.</summary>
    public List<string> SerialPorts { get; } = ["COM3", "COM7", "COM12"];

    /// <summary>Today is Sunday 6 December 2026.</summary>
    public FakeClock Clock { get; } = new() { Now = new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero) };

    /// <summary>The lines written to the app log.</summary>
    public List<string> Log { get; } = [];

    /// <summary>The Output displays the view-model asked the Output to move to.</summary>
    public List<string?> Moves { get; } = [];
    public int Restarts { get; private set; }

    /// <summary>The <c>Bibles</c> flag of each own change Settings ▸ Bibles reported.</summary>
    public List<bool> BiblesChanged { get; } = [];

    /// <summary>A folder outside the Library, for files the operator picks.</summary>
    public string Outside => Path.Combine(root, "Outside");

    /// <summary>Made on first use, so a test can change the files first.</summary>
    public SettingsViewModel Vm => vm ??= Create();

    public LibrarySettings OnDisk() => Library.Settings.Load().Result.Value!;

    public string[] MediaFiles() =>
        [.. Directory.EnumerateFiles(Path.Combine(LibraryFolder, "media"), "*", SearchOption.AllDirectories).Order()];

    /// <summary>A picture file outside the Library, with some bytes.</summary>
    public string Picture(string name, byte fill = 1)
    {
        var path = Path.Combine(Outside, name);
        File.WriteAllBytes(path, Enumerable.Repeat(fill, 64).ToArray());
        return path;
    }

    /// <summary>library.json changed on another computer, as the watcher reports it after reloading.</summary>
    public void ChangedElsewhere(Func<LibrarySettings, LibrarySettings> change)
    {
        var file = Library.Settings.Load();
        var changed = change(file.Result.Value!);
        Assert.True(new FolderLibrary(LibraryFolder).Settings.Save(changed, file.Stamp).Succeeded);
        Loaded.PutSettings(changed);
        Vm.OnLibraryChanged(new LibraryChanges(new HashSet<Id<Service>>(), new HashSet<Id<Show>>(), false, false, true));
    }

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>A new view-model, not kept here: the leak tests open each window on its own, as the app does.</summary>
    public SettingsViewModel Create()
    {
        SettingsViewModel? created = null;
        var operations = new SettingsOperations(Library, Loaded, changes => created?.OnLibraryChanged(changes));
        var bibles = new SettingsBiblesViewModel(Loaded, Library, Path.Combine(root, "Local", "cache", "bibles"), Prompts, changes =>
        {
            BiblesChanged.Add(changes.Bibles);
            created?.OnLibraryChanged(changes);
        });
        created = new SettingsViewModel(
            operations, Loaded, Library.Layout, LocalStore, LibraryFolder, () => Displays, Moves.Add, () => Presenting, Prompts,
            new CcliReportViewModel(Library.UsageLogs, Clock, Prompts, Log.Add), bibles, Remote,
            new InstalledFonts(InstalledFontNames), Projectors, () => SerialPorts);
        created.RestartRequested += () => Restarts++;
        return created;
    }
}

/// <summary>Answers the Settings window's questions from queues and records what was asked.</summary>
internal sealed class FakeSettingsPrompts : ISettingsPrompts
{
    public Queue<CloseChoice> Close { get; } = new();
    public Queue<bool> Confirms { get; } = new();
    public Queue<bool> Reloads { get; } = new();
    public Queue<bool> Restarts { get; } = new();
    public Queue<string?> Images { get; } = new();
    public Queue<string?> Folders { get; } = new();
    public Queue<string?> VariableNames { get; } = new();
    public Queue<string?> TimerNames { get; } = new();
    public Queue<string?> CsvFiles { get; } = new();
    public Queue<string?> BibleFiles { get; } = new();
    public Queue<BibleNames?> BibleNames { get; } = new();

    /// <summary>The heading and presets of the last Bible dialog.</summary>
    public (string Heading, string Name, string Abbreviation)? LastBibleNames { get; private set; }

    /// <summary>The default file name each Save dialog offered.</summary>
    public List<string> CsvNames { get; } = [];
    public List<string> Asked { get; } = [];
    public List<string> Errors { get; } = [];

    /// <summary>The <c>canRestartNow</c> of each restart question.</summary>
    public List<bool> RestartOffers { get; } = [];

    public CloseChoice AskSaveChanges(string title)
    {
        Asked.Add("close");
        return Close.Dequeue();
    }

    public bool Confirm(string message, string action)
    {
        Asked.Add(message);
        return Confirms.Dequeue();
    }

    public bool AskReload()
    {
        Asked.Add("reload");
        return Reloads.Dequeue();
    }

    public bool AskRestart(bool canRestartNow)
    {
        Asked.Add("restart");
        RestartOffers.Add(canRestartNow);
        var answer = Restarts.Dequeue();
        return canRestartNow && answer;
    }

    public string? ChooseImage() => Images.Dequeue();

    public string? ChooseFolder() => Folders.Dequeue();

    public string? AskVariableName() => VariableNames.Dequeue();

    public string? ChooseCsvFile(string defaultName)
    {
        CsvNames.Add(defaultName);
        return CsvFiles.Dequeue();
    }

    public string? AskTimerName()
    {
        Asked.Add("timer name");
        return TimerNames.Dequeue();
    }

    public string? ChooseBibleFile() => BibleFiles.Dequeue();

    public BibleNames? AskBibleNames(string heading, string name, string abbreviation)
    {
        LastBibleNames = (heading, name, abbreviation);
        return BibleNames.Dequeue();
    }

    public void ShowError(string message) => Errors.Add(message);

    /// <summary>The notes shown (REM-010).</summary>
    public List<string> Notes { get; } = [];

    public void ShowNote(string message) => Notes.Add(message);
}

/// <summary>Projectors that only record the settings they were given and the ports tested.</summary>
internal sealed class FakeProjectorSwitch : IProjectorSwitch
{
    public List<LocalSettings> Applied { get; } = [];
    public List<string> Tested { get; } = [];
    public Dictionary<string, ProjectorStatus> Statuses { get; } = [];

    public ProjectorStatus? StatusOf(string port) => Statuses.GetValueOrDefault(port);

    public void Apply(LocalSettings settings) => Applied.Add(settings);

    public void Test(string port) => Tested.Add(port);
}

/// <summary>A phone remote that only records the settings it was given and reports the status a test sets.</summary>
internal sealed class FakeRemoteSwitch : IRemoteSwitch
{
    public List<LocalSettings> Applied { get; } = [];

    public RemoteStatus Status { get; private set; } = RemoteStatus.Off;

    public string? PhoneUrl => Status.State == RemoteRunState.Running ? "http://192.168.1.20:8088/?t=token" : null;

    public event Action? StatusChanged;

    public void Apply(LocalSettings settings) => Applied.Add(settings);

    public void Set(RemoteStatus status)
    {
        Status = status;
        StatusChanged?.Invoke();
    }
}
