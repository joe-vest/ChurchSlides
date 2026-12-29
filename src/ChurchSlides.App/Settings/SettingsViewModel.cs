using System.Collections.Immutable;
using System.Globalization;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Settings;

/// <summary>
/// The Settings window (C2.6 decisions 2-11): the Library, Variables and Timers tabs (library.json, shared by every computer)
/// and the This computer and Projectors tabs (settings.json). One Save for both; no draft and no undo (decision 3). A chosen logo is copied into the
/// Library only at Save (decision 6). Library changes from elsewhere reload a clean form or show a notice on a dirty
/// one (decision 7). Use on the UI thread.
/// </summary>
public sealed class SettingsViewModel : ObservableObject
{
    public const string CanvasWarningText = "Slides will stretch to the new shape and may need touch-ups.";
    public const string ElsewhereText = "The Library settings were changed on another computer. Save asks what to do.";
    public const string BuiltInName = "Built-in plain";
    public const string PortRangeText = "The port must be a number from 1024 to 65535.";

    /// <summary>REM-010, C8.1 decision 8: shown the first time the remote is saved on.</summary>
    public static string RemoteNoteText(bool oldWindows) =>
        "Windows may ask whether ChurchSlides can use the network. Allow it on private networks (this may need an administrator).\n\n"
        + "The church Wi-Fi must be set as a private network in Windows, or phones can't connect."
        + (oldWindows ? "\n\nThis PC no longer gets Windows security updates; use the remote only on the church's own network." : "");

    private static readonly string[] Derived =
    [
        nameof(IsDirty), nameof(Title), nameof(CanvasWarning), nameof(IsDurationEnabled), nameof(HasLogo), nameof(LogoName),
        nameof(LogoPreviewFile), nameof(VariableNames), nameof(SelectedKind), nameof(SelectedChoices), nameof(HasSelectedVariable),
        nameof(HasChoices), nameof(CleanUpMediaTip),
    ];

    private readonly SettingsOperations operations;
    private readonly LoadedLibrary loaded;
    private readonly LibraryLayout layout;
    private readonly ILocalSettingsStore localStore;
    private readonly string openFolder;
    private readonly Func<IReadOnlyList<DisplayInfo>> displays;
    private readonly Action<string?> setOutputDisplay;
    private readonly Func<bool> isPresenting;
    private readonly ISettingsPrompts prompts;
    private readonly IRemoteSwitch remote;
    private readonly IProjectorSwitch projectorSwitch;

    private SettingsSnapshot snapshot = null!;
    private LocalSettings savedLocal = null!;
    private CanvasAspect canvas;
    private TransitionKind transition;
    private int crossfadeMilliseconds;
    private string ccliLicense = "";
    private string copyrightFormat = "";
    private LibraryRelativePath? logoPath;
    private string? pendingLogo;
    private EditorChoice<Id<Template>?>? defaultTemplate;
    private IReadOnlyList<EditorChoice<Id<Template>?>> templateChoices = [];
    private string libraryFolder = "";
    private EditorChoice<string?>? outputDisplay;
    private IReadOnlyList<EditorChoice<string?>> displayChoices = [];
    private string? elsewhereNotice;
    private ImmutableArray<VariableDefinition> variables = [];
    private ImmutableArray<CountdownTimer> timers = [];
    private ImmutableArray<string> standardFonts = [];
    private string? selectedVariable;
    private bool remoteEnabled;
    private int remotePort;
    private string remoteAppPassword = "";
    private bool newToken;

    /// <param name="openFolder">The Library folder the app has open.</param>
    /// <param name="setOutputDisplay">Moves the Output once settings.json has the new display (decision 10).</param>
    public SettingsViewModel(
        SettingsOperations operations,
        LoadedLibrary loaded,
        LibraryLayout layout,
        ILocalSettingsStore localStore,
        string openFolder,
        Func<IReadOnlyList<DisplayInfo>> displays,
        Action<string?> setOutputDisplay,
        Func<bool> isPresenting,
        ISettingsPrompts prompts,
        CcliReportViewModel ccliReport,
        SettingsBiblesViewModel bibles,
        IRemoteSwitch remote,
        InstalledFonts installedFonts,
        IProjectorSwitch projectors,
        Func<IReadOnlyList<string>> serialPorts)
    {
        this.operations = operations;
        this.loaded = loaded;
        this.layout = layout;
        this.localStore = localStore;
        this.openFolder = openFolder;
        this.displays = displays;
        this.setOutputDisplay = setOutputDisplay;
        this.isPresenting = isPresenting;
        this.prompts = prompts;
        this.remote = remote;
        projectorSwitch = projectors;
        CcliReport = ccliReport;
        Bibles = bibles;

        SaveCommand = new RelayCommand(() => Save(), () => IsDirty);
        ChooseLogoCommand = new RelayCommand(ChooseLogo);
        RemoveLogoCommand = new RelayCommand(RemoveLogo, () => HasLogo);
        ResetCopyrightCommand = new RelayCommand(() => CopyrightFormat = LibrarySettings.DefaultCopyrightFormat);
        ChooseFolderCommand = new RelayCommand(ChooseFolder);
        AddVariableCommand = new RelayCommand(AddVariable);
        RemoveVariableCommand = new RelayCommand(RemoveVariable, () => HasSelectedVariable);
        RegenerateTokenCommand = new RelayCommand(RegenerateToken, () => savedLocal.RemoteToken is not null && !newToken);
        CleanUpMediaCommand = new RelayCommand(() => CleanUpMediaRequested?.Invoke(), () => !IsLibraryDirty);
        Timers = new SettingsTimersViewModel(Library, EditTimers, () => loaded.Shows, prompts);
        Fonts = new SettingsFontsViewModel(Library, EditFonts, installedFonts);
        Projectors = new SettingsProjectorsViewModel(projectors, serialPorts, Changed);

        LoadLibrary(operations.Load());
        LoadLocal(localStore.Load());
    }

    /// <summary>A new Library folder was saved and the operator chose Restart now (decision 11).</summary>
    public event Action? RestartRequested;

    /// <summary>Unused media Clean up… (LIB-012, C10.6 decision 5): the window opens the Clean up unused media dialog.</summary>
    public event Action? CleanUpMediaRequested;

    public IRelayCommand SaveCommand { get; }
    public IRelayCommand ChooseLogoCommand { get; }
    public IRelayCommand RemoveLogoCommand { get; }
    public IRelayCommand ResetCopyrightCommand { get; }
    public IRelayCommand ChooseFolderCommand { get; }
    public IRelayCommand AddVariableCommand { get; }
    public IRelayCommand RemoveVariableCommand { get; }

    /// <summary>A new token at the next Save, so every phone must scan again (REM-003). Asks first.</summary>
    public IRelayCommand RegenerateTokenCommand { get; }

    /// <summary>
    /// Clean up…: greyed while the Library tab has unsaved changes, since a logo picked but not saved isn't in
    /// library.json yet (C10.6 decision 6).
    /// </summary>
    public IRelayCommand CleanUpMediaCommand { get; }

    public const string SaveFirstText = "Save the settings first";

    public string? CleanUpMediaTip => IsLibraryDirty ? SaveFirstText : null;

    public string Title => IsDirty ? "Settings ●" : "Settings";

    public bool IsDirty => IsLibraryDirty || IsLocalDirty;

    /// <summary>library.json changed elsewhere while the form had unsaved changes (decision 7).</summary>
    public string? ElsewhereNotice
    {
        get => elsewhereNotice;
        private set => SetProperty(ref elsewhereNotice, value);
    }

    // The Library tab.

    public CanvasAspect Canvas
    {
        get => canvas;
        set => Set(ref canvas, value);
    }

    /// <summary>SLD-004, Q-012: shown as soon as the canvas differs from the saved one.</summary>
    public string? CanvasWarning => canvas != snapshot.Settings.Canvas ? CanvasWarningText : null;

    public TransitionKind Transition
    {
        get => transition;
        set => Set(ref transition, value);
    }

    /// <summary>LIVE-030: the duration slider is off for Cut.</summary>
    public bool IsDurationEnabled => transition == TransitionKind.Crossfade;

    /// <summary>100 to 1000 ms in 50 ms steps (decision 4).</summary>
    public int CrossfadeMilliseconds
    {
        get => crossfadeMilliseconds;
        set => Set(ref crossfadeMilliseconds, value);
    }

    /// <summary>CCLI-001: trimmed at Save; empty means none.</summary>
    public string CcliLicense
    {
        get => ccliLicense;
        set => Set(ref ccliLicense, value ?? "");
    }

    /// <summary>CCLI-004.</summary>
    public string CopyrightFormat
    {
        get => copyrightFormat;
        set => Set(ref copyrightFormat, value ?? "");
    }

    public bool HasLogo => pendingLogo is not null || logoPath is not null;

    /// <summary>The chosen or saved logo's file name, or "None".</summary>
    public string LogoName => pendingLogo is { } source ? Path.GetFileName(source)
        : logoPath is { } path ? Path.GetFileName(path.Value) : "None";

    /// <summary>The file to show as the small preview: the chosen file until Save, then the Library's copy.</summary>
    public string? LogoPreviewFile => pendingLogo ?? logoPath?.ResolveUnder(layout.Root);

    /// <summary>TPL-010, the Library level: the Library's Templates by name, after "Built-in plain".</summary>
    public IReadOnlyList<EditorChoice<Id<Template>?>> TemplateChoices
    {
        get => templateChoices;
        private set => SetProperty(ref templateChoices, value);
    }

    public EditorChoice<Id<Template>?>? DefaultTemplate
    {
        get => defaultTemplate;
        set
        {
            if (value is not null) Set(ref defaultTemplate, value);
        }
    }

    // The Variables tab (VAR-009, C3.2 decision 3).

    /// <summary>The Library Variable list's names, alphabetical.</summary>
    public IReadOnlyList<string> VariableNames =>
        [.. variables.Select(d => d.Name).Order(StringComparer.CurrentCultureIgnoreCase)];

    /// <summary>The name whose kind and choices are shown; null when the list is empty.</summary>
    public string? SelectedVariable
    {
        get => selectedVariable;
        set
        {
            if (SetProperty(ref selectedVariable, value)) Changed();
        }
    }

    public bool HasSelectedVariable => Selected is not null;

    /// <summary>Text or Long text. Long text drops the choices.</summary>
    public VariableKind SelectedKind
    {
        get => Selected?.Kind ?? VariableKind.Text;
        set
        {
            if (Selected is { } d && d.Kind != value) EditVariables(VariableListEditing.SetKind(Library(), d.Name, value));
        }
    }

    /// <summary>Only Text has choices.</summary>
    public bool HasChoices => Selected is { Kind: VariableKind.Text };

    /// <summary>The choices one per line; cleaned (trimmed, blanks and repeats dropped) when set.</summary>
    public string SelectedChoices
    {
        get => Selected is { } d ? string.Join(Environment.NewLine, d.Choices) : "";
        set
        {
            if (Selected is not { } d) return;
            var lines = (value ?? "").ReplaceLineEndings("\n").Split('\n');
            EditVariables(VariableListEditing.SetChoices(Library(), d.Name, lines));
            OnPropertyChanged(); // the box shows the cleaned list even when nothing changed
        }
    }

    /// <summary>The Timers tab (C5.1c decision 3): the Library's Timers.</summary>
    public SettingsTimersViewModel Timers { get; }

    /// <summary>The Library tab's Standard fonts (SLD-021d, C10.9 decision 4).</summary>
    public SettingsFontsViewModel Fonts { get; }

    /// <summary>The Library tab's CCLI report (CCLI-020).</summary>
    public CcliReportViewModel CcliReport { get; }

    /// <summary>Settings ▸ Bibles (C7.2b): saved at once, outside this window's Save.</summary>
    public SettingsBiblesViewModel Bibles { get; }

    /// <summary>The Projectors tab (PRJ-001, C11.5 decision 8): only for this computer.</summary>
    public SettingsProjectorsViewModel Projectors { get; }

    private VariableDefinition? Selected => selectedVariable is { } name ? ServiceVariables.Find(Library(), name) : null;

    // The This computer tab.

    /// <summary>PLT-001 (C9.3 decision 6): "1.0.0 (3e4078d)", read only.</summary>
    public string Version => AppVersion.Current;

    /// <summary>LIB-001: the folder in settings.json, or the open one.</summary>
    public string LibraryFolder
    {
        get => libraryFolder;
        private set => Set(ref libraryFolder, value);
    }

    /// <summary>LIVE-001: Automatic, each connected display, and a saved display that isn't connected.</summary>
    public IReadOnlyList<EditorChoice<string?>> DisplayChoices
    {
        get => displayChoices;
        private set => SetProperty(ref displayChoices, value);
    }

    public EditorChoice<string?>? OutputDisplay
    {
        get => outputDisplay;
        set
        {
            if (value is not null) Set(ref outputDisplay, value);
        }
    }

    private bool IsLibraryDirty =>
        pendingLogo is not null
        || Edited(logoPath) with
        {
            Variables = snapshot.Settings.Variables,
            Timers = snapshot.Settings.Timers,
            StandardFonts = snapshot.Settings.StandardFonts,
        } != snapshot.Settings
        || !SameVariables(variables, snapshot.Settings.Variables)
        || !timers.SequenceEqual(snapshot.Settings.Timers)
        || !standardFonts.SequenceEqual(snapshot.Settings.StandardFonts);

    /// <summary>The phone remote runs on this computer (REM-002). Saving starts or stops it.</summary>
    public bool RemoteEnabled
    {
        get => remoteEnabled;
        set => Set(ref remoteEnabled, value);
    }

    /// <summary>The phone remote's port (REM-002), checked at Save.</summary>
    public int RemotePort
    {
        get => remotePort;
        set => Set(ref remotePort, value);
    }

    /// <summary>What other programs send to move the slides (REM-012). Empty: no access. Kept exactly as typed.</summary>
    public string RemoteAppPassword
    {
        get => remoteAppPassword;
        set => Set(ref remoteAppPassword, value);
    }

    /// <summary>"Running: http://…", "Port … is in use…" or "Off" (C8.1 decision 7).</summary>
    public string RemoteStatusText => remote.Status.Text;

    /// <summary>The remote started, stopped or failed: the status line follows.</summary>
    public void OnRemoteStatusChanged() => OnPropertyChanged(nameof(RemoteStatusText));

    private bool IsRemoteDirty => remoteEnabled != savedLocal.RemoteEnabled || remotePort != savedLocal.RemotePort
        || remoteAppPassword != (savedLocal.RemoteAppPassword ?? "") || newToken;

    private bool IsLocalDirty => !SameFolder(libraryFolder, SavedFolder) || outputDisplay?.Value != savedLocal.OutputDisplay || IsRemoteDirty || Projectors.IsDirty;

    private string SavedFolder => savedLocal.LibraryPath ?? openFolder;

    /// <summary>
    /// Saves both tabs (decisions 5-11). A canvas change is confirmed first; declining saves nothing. False when nothing
    /// or not everything was saved.
    /// </summary>
    public bool Save()
    {
        if (IsLibraryDirty && !SaveLibrary()) return false;
        return !IsLocalDirty || SaveLocal();
    }

    /// <summary>Closing (decision 2): with changes, asks Save, Discard or Cancel. False keeps the window open.</summary>
    public bool ConfirmClose()
    {
        if (!IsDirty) return true;
        return prompts.AskSaveChanges("Settings") switch
        {
            CloseChoice.Save => Save(),
            CloseChoice.Discard => true,
            _ => false,
        };
    }

    /// <summary>
    /// After a Library change, ours included. The Template list and the Timers' Used in follow; library.json changed elsewhere reloads a clean
    /// Library tab quietly and shows a notice on a dirty one (decision 7).
    /// </summary>
    public void OnLibraryChanged(LibraryChanges changes)
    {
        if (changes.Templates || changes.Settings) RefreshTemplateChoices();
        if (changes.Shows.Count > 0) Timers.Refresh(force: true);
        if (changes.Bibles) Bibles.Refresh();
        if (!changes.Settings || changes.IsOwn) return;
        if (IsLibraryDirty) ElsewhereNotice = ElsewhereText;
        else LoadLibrary(operations.Load());
    }

    private bool SaveLibrary()
    {
        if (canvas != snapshot.Settings.Canvas &&
            !prompts.Confirm($"Change the canvas to {CanvasName(canvas)}?\n\n{CanvasWarningText} No Show or Template is changed, so switching back restores the old look.", "Change canvas"))
            return false;

        var logo = logoPath;
        if (pendingLogo is { } source)
        {
            var import = MediaFiles.Import(layout, source, MediaFileKind.Image);
            if (import.Path is not { } imported)
            {
                prompts.ShowError(import.Error ?? "The logo can't be copied into the Library.");
                return false;
            }
            logo = imported;
        }

        var settings = Edited(logo);
        switch (operations.Save(settings, snapshot.Stamp))
        {
            case SettingsResult.Done done:
                LoadLibrary(new SettingsSnapshot(settings, done.Stamp));
                return true;
            case SettingsResult.ChangedElsewhere:
                if (prompts.AskReload()) LoadLibrary(operations.Load());
                return false;
            case SettingsResult.Failed failed:
                prompts.ShowError(failed.Message);
                return false;
            default:
                return false;
        }
    }

    private bool SaveLocal()
    {
        if (remotePort is < 1024 or > 65535)
        {
            prompts.ShowError(PortRangeText);
            return false;
        }
        if (Projectors.Refusal is { } refusal)
        {
            prompts.ShowError(refusal);
            return false;
        }

        var folderChanged = !SameFolder(libraryFolder, SavedFolder);
        var display = outputDisplay?.Value;
        var displayChanged = display != savedLocal.OutputDisplay;
        // Read again: the Service Editor may have remembered a Bible since this window opened (C7.2 decision 14).
        var local = localStore.Load() with { LibraryPath = folderChanged ? libraryFolder : savedLocal.LibraryPath, OutputDisplay = display };
        var remoteChanged = IsRemoteDirty;
        var projectorsChanged = Projectors.IsDirty;
        var showNote = remoteEnabled && !local.RemoteNoteShown;
        local = local with
        {
            RemoteEnabled = remoteEnabled,
            RemotePort = remotePort,
            RemoteAppPassword = remoteAppPassword.Length == 0 ? null : remoteAppPassword,
            RemoteToken = newToken || (remoteEnabled && local.RemoteToken is null) ? Remote.RemoteAccess.NewToken() : local.RemoteToken,
            RemoteNoteShown = local.RemoteNoteShown || showNote,
            Projector1 = Projectors.First.Edited,
            Projector2 = Projectors.Second.Edited,
        };
        var result = localStore.Save(local);
        if (result.Outcome != SaveOutcome.Saved)
        {
            prompts.ShowError($"This computer's settings can't be saved: {result.Error ?? result.Outcome.ToString()}");
            return false;
        }

        savedLocal = local;
        newToken = false;
        Projectors.Load(local);
        Changed();
        if (displayChanged) setOutputDisplay(display);
        if (remoteChanged) remote.Apply(local);
        if (projectorsChanged) projectorSwitch.Apply(local);
        if (showNote) prompts.ShowNote(RemoteNoteText(oldWindows: !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)));
        if (folderChanged && prompts.AskRestart(canRestartNow: !isPresenting())) RestartRequested?.Invoke();
        return true;
    }

    private LibrarySettings Edited(LibraryRelativePath? logo) => snapshot.Settings with
    {
        Canvas = canvas,
        LogoPath = logo,
        Transition = transition,
        CrossfadeMilliseconds = crossfadeMilliseconds,
        CcliLicenseNumber = ccliLicense.Trim() is { Length: > 0 } number ? number : null,
        CopyrightFormat = copyrightFormat,
        DefaultTemplateId = defaultTemplate?.Value,
        Variables = variables,
        Timers = timers,
        StandardFonts = standardFonts,
    };

    /// <summary>
    /// The settings with only the Variable, Timer and font lists edited, for <see cref="VariableListEditing"/>,
    /// <see cref="TimerListEditing"/> and <see cref="FontListEditing"/>.
    /// </summary>
    private LibrarySettings Library() => snapshot.Settings with { Variables = variables, Timers = timers, StandardFonts = standardFonts };

    private void LoadLibrary(SettingsSnapshot loadedSnapshot)
    {
        snapshot = loadedSnapshot;
        var s = loadedSnapshot.Settings;
        canvas = s.Canvas;
        transition = s.Transition;
        crossfadeMilliseconds = s.CrossfadeMilliseconds;
        ccliLicense = s.CcliLicenseNumber ?? "";
        copyrightFormat = s.CopyrightFormat;
        logoPath = s.LogoPath;
        pendingLogo = null;
        defaultTemplate = null; // take the snapshot's
        variables = s.Variables;
        timers = s.Timers;
        standardFonts = s.StandardFonts;
        Timers.Refresh();
        Fonts.Refresh();
        if (selectedVariable is null || ServiceVariables.Find(s, selectedVariable) is null)
            selectedVariable = VariableNames.FirstOrDefault();
        RefreshTemplateChoices();
        ElsewhereNotice = null;
        OnPropertyChanged(nameof(Canvas));
        OnPropertyChanged(nameof(Transition));
        OnPropertyChanged(nameof(CrossfadeMilliseconds));
        OnPropertyChanged(nameof(CcliLicense));
        OnPropertyChanged(nameof(CopyrightFormat));
        OnPropertyChanged(nameof(SelectedVariable));
        Changed();
    }

    private void LoadLocal(LocalSettings local)
    {
        savedLocal = local;
        libraryFolder = SavedFolder;
        ListDisplays(local.OutputDisplay);
        remoteEnabled = local.RemoteEnabled;
        remotePort = local.RemotePort;
        remoteAppPassword = local.RemoteAppPassword ?? "";
        newToken = false;
        Projectors.Load(local);
        OnPropertyChanged(nameof(RemoteEnabled));
        OnPropertyChanged(nameof(RemotePort));
        OnPropertyChanged(nameof(RemoteAppPassword));
        OnPropertyChanged(nameof(LibraryFolder));
        OnPropertyChanged(nameof(OutputDisplay));
        Changed();
    }

    /// <summary>
    /// A display was plugged in or out while the window is open (LIVE-001, C10.1 decision 6): the list follows, keeping
    /// the pick, saved or not. A picked display that went away stays picked as "(not connected)". Dirty doesn't change.
    /// </summary>
    public void OnDisplaysChanged()
    {
        ListDisplays(outputDisplay?.Value);
        OnPropertyChanged(nameof(OutputDisplay));
    }

    /// <summary>
    /// Automatic, each connected display, then the saved display and <paramref name="pick"/> when they aren't connected;
    /// <paramref name="pick"/> is chosen.
    /// </summary>
    private void ListDisplays(string? pick)
    {
        var connected = displays();
        var choices = new List<EditorChoice<string?>> { new(null, "Automatic: the first display that isn't the main one") };
        choices.AddRange(connected.Select(d => new EditorChoice<string?>(d.DeviceName, DisplayName(d))));
        foreach (var name in new[] { savedLocal.OutputDisplay, pick }.OfType<string>())
        {
            if (!choices.Any(c => string.Equals(c.Value, name, StringComparison.OrdinalIgnoreCase)))
                choices.Add(new(name, $"{DisplayNumber(name)} (not connected)"));
        }
        DisplayChoices = choices;
        outputDisplay = choices.FirstOrDefault(c => string.Equals(c.Value, pick, StringComparison.OrdinalIgnoreCase)) ?? choices[0];
    }

    /// <summary>The list again, keeping the choice. A saved Id that isn't in the Library is kept as its own entry (TPL-014).</summary>
    private void RefreshTemplateChoices()
    {
        var current = defaultTemplate is null ? snapshot.Settings.DefaultTemplateId : defaultTemplate.Value;
        var choices = TemplateChoiceList.Build(BuiltInName, loaded.Templates, current, BuiltInName);
        TemplateChoices = choices;
        defaultTemplate = choices.First(c => c.Value == current);
        OnPropertyChanged(nameof(DefaultTemplate));
    }

    private void ChooseLogo()
    {
        if (prompts.ChooseImage() is not { } file) return;
        pendingLogo = file;
        Changed();
    }

    private void RemoveLogo()
    {
        pendingLogo = null;
        logoPath = null;
        Changed();
    }

    private void AddVariable()
    {
        if (prompts.AskVariableName() is not { } name) return;
        var result = VariableListEditing.Add(Library(), name);
        if (!result.Succeeded)
        {
            prompts.ShowError(result.RefusedReason!);
            return;
        }
        EditVariables(result.Settings);
        SelectedVariable = name.Trim();
    }

    /// <summary>Only drops the kind and choices: slides that use the name keep working as Text (decision 3).</summary>
    private void RemoveVariable()
    {
        if (Selected is not { } d) return;
        var index = VariableNames.ToList().IndexOf(d.Name);
        EditVariables(VariableListEditing.Remove(Library(), d.Name));
        var names = VariableNames;
        SelectedVariable = names.Count == 0 ? null : names[Math.Min(index, names.Count - 1)];
    }

    private void EditVariables(LibrarySettings edited)
    {
        variables = edited.Variables;
        Changed();
    }

    private void EditTimers(LibrarySettings edited)
    {
        timers = edited.Timers;
        Timers.Refresh();
        Changed();
    }

    private void EditFonts(LibrarySettings edited)
    {
        standardFonts = edited.StandardFonts;
        Fonts.Refresh();
        Changed();
    }

    private static bool SameVariables(ImmutableArray<VariableDefinition> a, ImmutableArray<VariableDefinition> b) =>
        a.Length == b.Length && a.Zip(b).All(p =>
            p.First.Name == p.Second.Name && p.First.Kind == p.Second.Kind && p.First.Choices.SequenceEqual(p.Second.Choices));

    private void ChooseFolder()
    {
        if (prompts.ChooseFolder() is { } folder) LibraryFolder = folder;
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (SetProperty(ref field, value, name)) Changed();
    }

    private void Changed()
    {
        foreach (var name in Derived) OnPropertyChanged(name);
        SaveCommand.NotifyCanExecuteChanged();
        RemoveLogoCommand.NotifyCanExecuteChanged();
        RemoveVariableCommand.NotifyCanExecuteChanged();
        RegenerateTokenCommand.NotifyCanExecuteChanged();
        CleanUpMediaCommand.NotifyCanExecuteChanged();
    }

    private void RegenerateToken()
    {
        if (prompts.Confirm("Make a new access code for the phone remote?\n\nPhones will need to scan the new code.", "New code"))
        {
            newToken = true;
            Changed();
        }
    }

    private static bool SameFolder(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(a), Path.TrimEndingDirectorySeparator(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>"Display 2 · 1920×1080 (main)".</summary>
    internal static string DisplayName(DisplayInfo display) =>
        string.Create(CultureInfo.InvariantCulture, $"{DisplayNumber(display.DeviceName)} · {display.Bounds.Width}×{display.Bounds.Height}")
        + (display.IsPrimary ? " (main)" : "");

    /// <summary><c>\\.\DISPLAY3</c> → "Display 3"; a name without a number is shown as it is.</summary>
    private static string DisplayNumber(string deviceName)
    {
        var digits = deviceName.Length - deviceName.AsSpan().TrimEnd("0123456789").Length;
        return digits > 0 ? "Display " + deviceName[^digits..] : deviceName;
    }

    private static string CanvasName(CanvasAspect aspect) => aspect switch
    {
        CanvasAspect.Ratio16x9 => "16:9",
        CanvasAspect.Ratio4x3 => "4:3",
        _ => "16:10",
    };
}
