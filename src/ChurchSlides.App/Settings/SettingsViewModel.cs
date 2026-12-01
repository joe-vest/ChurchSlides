using System.Globalization;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Settings;

/// <summary>
/// The Settings window (C2.6 decisions 2-11): the Library tab (library.json, shared by every computer) and the This
/// computer tab (settings.json). One Save for both; no draft and no undo (decision 3). A chosen logo is copied into the
/// Library only at Save (decision 6). Library changes from elsewhere reload a clean form or show a notice on a dirty
/// one (decision 7). Use on the UI thread.
/// </summary>
public sealed class SettingsViewModel : ObservableObject
{
    public const string CanvasWarningText = "Slides will stretch to the new shape and may need touch-ups.";
    public const string ElsewhereText = "The Library settings were changed on another computer. Save asks what to do.";
    public const string BuiltInName = "Built-in plain";

    private static readonly string[] Derived =
    [
        nameof(IsDirty), nameof(Title), nameof(CanvasWarning), nameof(IsDurationEnabled), nameof(HasLogo), nameof(LogoName),
        nameof(LogoPreviewFile),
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
        ISettingsPrompts prompts)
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

        SaveCommand = new RelayCommand(() => Save(), () => IsDirty);
        ChooseLogoCommand = new RelayCommand(ChooseLogo);
        RemoveLogoCommand = new RelayCommand(RemoveLogo, () => HasLogo);
        ResetCopyrightCommand = new RelayCommand(() => CopyrightFormat = LibrarySettings.DefaultCopyrightFormat);
        ChooseFolderCommand = new RelayCommand(ChooseFolder);

        LoadLibrary(operations.Load());
        LoadLocal(localStore.Load());
    }

    /// <summary>A new Library folder was saved and the operator chose Restart now (decision 11).</summary>
    public event Action? RestartRequested;

    public IRelayCommand SaveCommand { get; }
    public IRelayCommand ChooseLogoCommand { get; }
    public IRelayCommand RemoveLogoCommand { get; }
    public IRelayCommand ResetCopyrightCommand { get; }
    public IRelayCommand ChooseFolderCommand { get; }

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

    // The This computer tab.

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

    private bool IsLibraryDirty => pendingLogo is not null || Edited(logoPath) != snapshot.Settings;

    private bool IsLocalDirty => !SameFolder(libraryFolder, SavedFolder) || outputDisplay?.Value != savedLocal.OutputDisplay;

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
    /// After a Library change, ours included. The Template list follows; library.json changed elsewhere reloads a clean
    /// Library tab quietly and shows a notice on a dirty one (decision 7).
    /// </summary>
    public void OnLibraryChanged(LibraryChanges changes)
    {
        if (changes.Templates || changes.Settings) RefreshTemplateChoices();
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
        var folderChanged = !SameFolder(libraryFolder, SavedFolder);
        var display = outputDisplay?.Value;
        var displayChanged = display != savedLocal.OutputDisplay;
        var local = savedLocal with { LibraryPath = folderChanged ? libraryFolder : savedLocal.LibraryPath, OutputDisplay = display };
        var result = localStore.Save(local);
        if (result.Outcome != SaveOutcome.Saved)
        {
            prompts.ShowError($"This computer's settings can't be saved: {result.Error ?? result.Outcome.ToString()}");
            return false;
        }

        savedLocal = local;
        Changed();
        if (displayChanged) setOutputDisplay(display);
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
    };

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
        RefreshTemplateChoices();
        ElsewhereNotice = null;
        OnPropertyChanged(nameof(Canvas));
        OnPropertyChanged(nameof(Transition));
        OnPropertyChanged(nameof(CrossfadeMilliseconds));
        OnPropertyChanged(nameof(CcliLicense));
        OnPropertyChanged(nameof(CopyrightFormat));
        Changed();
    }

    private void LoadLocal(LocalSettings local)
    {
        savedLocal = local;
        libraryFolder = SavedFolder;
        var connected = displays();
        var choices = new List<EditorChoice<string?>> { new(null, "Automatic: the first display that isn't the main one") };
        choices.AddRange(connected.Select(d => new EditorChoice<string?>(d.DeviceName, DisplayName(d))));
        if (local.OutputDisplay is { } saved && !connected.Any(d => string.Equals(d.DeviceName, saved, StringComparison.OrdinalIgnoreCase)))
            choices.Add(new(saved, $"{DisplayNumber(saved)} (not connected)"));
        DisplayChoices = choices;
        outputDisplay = choices.FirstOrDefault(c => string.Equals(c.Value, local.OutputDisplay, StringComparison.OrdinalIgnoreCase)) ?? choices[0];
        OnPropertyChanged(nameof(LibraryFolder));
        OnPropertyChanged(nameof(OutputDisplay));
        Changed();
    }

    /// <summary>The list again, keeping the choice. A saved Id that isn't in the Library is kept as its own entry (TPL-014).</summary>
    private void RefreshTemplateChoices()
    {
        var current = defaultTemplate is null ? snapshot.Settings.DefaultTemplateId : defaultTemplate.Value;
        var choices = new List<EditorChoice<Id<Template>?>> { new(null, BuiltInName) };
        choices.AddRange(loaded.TemplateSet.Templates.Values
            .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(t => new EditorChoice<Id<Template>?>(t.Id, t.Name)));
        if (current is { } id && choices.All(c => c.Value != id))
            choices.Add(new(id, $"Missing Template ({BuiltInName} is used)"));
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
