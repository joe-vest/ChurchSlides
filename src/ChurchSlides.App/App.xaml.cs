using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using ChurchSlides.Audio;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.App.Settings;
using ChurchSlides.App.Templates;
using ChurchSlides.Domain.Time;
using ChurchSlides.Projectors;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App;

/// <summary>
/// Startup and shutdown (ARCH 4.3): one instance (a second start brings this one to the front), the log and exception guards (SAFE-006), the Library folder
/// (LIB-010), then the <see cref="Composition"/>, the operator window and the Output window (shown only while presenting), with hotkeys on both.
/// A new Library folder saved in Settings restarts the app (C2.6 decision 11): the new copy starts once the
/// single-instance lock is released.
/// </summary>
public partial class App : Application
{
    private const long ImageCacheCap = 300L << 20;
    private const long WaveformCacheCap = 50L << 20;

    private SingleInstance? single;
    private FileLog? log;
    private ErrorGuard? errors;
    private Composition? composition;
    private OutputWindow? output;
    private OperatorViewModel? vm;
    private SystemReadout? readout;
    private ShowEditors? editors;
    private ServiceEditors? serviceEditors;
    private TemplateEditors? templateEditors;
    private SettingsWindow? settings;
    private UnusedMediaWindow? unusedMedia;
    private RemoteControl? remote;
    private PhoneRemoteWindow? phoneRemote;
    private string[] args = [];
    private bool restart;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        single = SingleInstance.Claim(() => Dispatcher.BeginInvoke(BringToFront));
        if (single is null)
        {
            Shutdown(); // the running copy comes to the front instead (C9.1 decision 5)
            return;
        }

        args = e.Args;
        var paths = LocalDataPaths.Default();
        log = new FileLog(paths.LogFile);
        errors = new ErrorGuard(Dispatcher, log); // never close the app or blank the Output (SAFE-006)
        TaskScheduler.UnobservedTaskException += (_, a) =>
        {
            log.Error("Unobserved task exception", a.Exception);
            a.SetObserved();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, a) => log.Write($"Fatal exception: {a.ExceptionObject}");
        log.Write($"Starting ChurchSlides {AppVersion.Current}"); // PLT-001 (C9.3 decision 6)
        var help = new HelpOpener(Path.Combine(AppContext.BaseDirectory, "help"), Path.Combine(paths.Root, "cache"), ShellOpen,
            message => MessageBox.Show(message, "ChurchSlides Help", MessageBoxButton.OK, MessageBoxImage.Information), log.Write);
        // F1 in any window, the Library prompt included (HLP-002, C11.1 decision 8): WPF binds F1 to ApplicationCommands.Help.
        CommandManager.RegisterClassCommandBinding(typeof(Window), new CommandBinding(ApplicationCommands.Help, (sender, a) =>
        {
            help.Open(sender is Window w ? HelpTopics.TargetFor(w) ?? HelpTopics.Home : HelpTopics.Home);
            a.Handled = true;
        }));

        DateTime started;
        using (var process = Process.GetCurrentProcess())
            started = process.StartTime;
        var startup = new StartupTimes(() => DateTime.Now - started, () => System.Runtime.JitInfo.GetCompiledMethodCount(), log.Write); // PLT-002 (C9.2 decision 2, C9.3 decision 1)
        var folder = LibraryPrompt.Resolve(new LocalSettingsStore(paths), log, paths.BibleCacheFolder);
        if (folder is null)
        {
            Shutdown();
            return;
        }
        startup.Mark(StartupPhase.Settings);
        SweepCaches(paths, log);

        composition = new Composition(paths, folder, new SystemClock(), Displays.All(), log, new NAudioPlayer(folder, log.Write), new NAudioPlayer(folder, log.Write),
            port => ProjectorLink.Start(port, new SystemClock(), log.Write));
        startup.Mark(StartupPhase.Library);

        remote = new RemoteControl(composition, log);
        vm = new OperatorViewModel(composition, log, new OperatorPrompts(() => MainWindow), remote, errors);
        vm.Problems.ShowInFolderRequested += ShowInFolder;
        readout = new SystemReadout(composition.Frames);
        readout.Sampled += composition.ReportWorkingSet; // the presenting summary's peak (PLT-005)
        var main = new MainWindow(vm, readout, composition.CurrentPreview, composition.NextPreview);
        MainWindow = main;
        KeyRouter.Attach(main, vm.Press);
        var shows = editors = new ShowEditors(composition, log);
        vm.CatalogRequested += shows.OpenCatalog;
        var services = serviceEditors = new ServiceEditors(composition, shows);
        vm.ServicesRequested += services.OpenServices;
        vm.EditServiceRequested += id => services.Open(id, main);
        vm.EditItemRequested += (service, item) => services.Open(service, main, item);
        vm.EditSlideRequested += (service, slide, index) => services.EditFromOperator(service, slide.ItemId, index, main);
        vm.SkipRequested += (service, slide, skipped) => services.SkipFromOperator(service, slide.ItemId, slide.SlideId, skipped, main);
        var templates = templateEditors = new TemplateEditors(composition, log);
        vm.TemplatesRequested += templates.OpenTemplates;
        vm.SettingsRequested += () => OpenSettings(paths);
        vm.PhoneRemoteRequested += OpenPhoneRemote;
        vm.HelpRequested += () => help.Open(HelpTopics.Home);
        shows.EditorClosed += vm.RefreshDrafts; // the drafts notice follows (SAFE-004)
        services.EditorClosed += vm.RefreshDrafts;
        templates.EditorClosed += vm.RefreshDrafts;
        main.Closing += (_, a) => a.Cancel = !vm.ConfirmClose() || !shows.CloseAll() || !services.CloseAll() || !templates.CloseAll() || !CloseSettings(); // Live asks first (MODE-007), then each editor asks to save (SAFE-001)
        main.Closed += (_, _) => Shutdown();
        main.ContentRendered += (_, _) => startup.Mark(StartupPhase.MainWindow);
        main.Show();

        output = new OutputWindow(composition.OutputStage, composition.Placement);
        composition.PlacementChanged += output.Place;
        composition.OutputShownChanged += shown => output.Visibility = shown ? Visibility.Visible : Visibility.Hidden; // only while presenting (LIVE-001, F20)
        KeyRouter.Attach(output, vm.Press); // hotkeys work whichever window has focus (LIVE-021)
        if (composition.Placement.Notice is { } notice)
            log.Write(notice);
        SystemEvents.DisplaySettingsChanged += OnDisplaysChanged;
        var local = new LocalSettingsStore(paths).Load();
        remote.Apply(local); // the phone remote, if it is on here (REM-002)
        composition.Projectors.Apply(local); // the projectors, if any are set up here (PRJ-001)
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplaysChanged;
        if (output is not null)
        {
            output.AllowClose = true;
            output.Close();
        }
        readout?.Dispose();
        editors?.Dispose();
        serviceEditors?.Dispose();
        templateEditors?.Dispose();
        vm?.Dispose();
        remote?.Dispose();
        composition?.Dispose();
        errors?.Dispose();
        log?.Write("Exited");
        single?.Dispose();
        if (restart && Environment.ProcessPath is { } exe)
            Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false });
        base.OnExit(e);
    }

    /// <summary>The disk caches' startup sweep (C9.2 decision 3), off the UI thread.</summary>
    private static void SweepCaches(LocalDataPaths paths, FileLog log) => Task.Run(() =>
    {
        CacheSweep.Run(paths.ImageCacheFolder, ImageCacheCap, log.Write);
        CacheSweep.Run(paths.WaveformCacheFolder, WaveformCacheCap, log.Write);
    });

    /// <summary>Settings (C2.6 decision 2): opens the one Settings window, or brings it forward.</summary>
    private void OpenSettings(LocalDataPaths paths)
    {
        if (settings is not null)
        {
            settings.Activate();
            return;
        }
        var c = composition!;
        var prompts = new SettingsPrompts(null);
        var model = new SettingsViewModel(
            c.Settings(), c.Loaded, c.Library.Layout, new LocalSettingsStore(paths), c.Library.Layout.Root, () => c.Displays,
            c.SetOutputDisplay, () => c.Session?.State.IsPresenting == true, prompts,
            new CcliReportViewModel(c.Library.UsageLogs, c.Clock, prompts, line => log?.Write(line)),
            new SettingsBiblesViewModel(c.Loaded, c.Library, c.BibleCacheFolder, prompts, c.ApplyChanges), remote!, c.InstalledFonts,
            c.Projectors, SerialPorts.Names);
        var window = new SettingsWindow(model);
        prompts.Owner = window;
        c.LibraryChanged += model.OnLibraryChanged;
        c.DisplaysChanged += model.OnDisplaysChanged;
        remote!.StatusChanged += model.OnRemoteStatusChanged;
        c.Projectors.StatusChanged += model.Projectors.OnStatusChanged;
        model.RestartRequested += () => Dispatcher.BeginInvoke(Restart); // after the Save (or the close) that asked has finished
        model.CleanUpMediaRequested += () => OpenUnusedMedia(window);
        window.Closed += (_, _) =>
        {
            c.LibraryChanged -= model.OnLibraryChanged;
            c.DisplaysChanged -= model.OnDisplaysChanged;
            remote.StatusChanged -= model.OnRemoteStatusChanged;
            c.Projectors.StatusChanged -= model.Projectors.OnStatusChanged;
            settings = null;
        };
        settings = window;
        window.Show();
    }

    /// <summary>Settings ▸ Library ▸ Clean up… (LIB-012, C10.6 decision 5): the one Clean up unused media window, owned by Settings.</summary>
    private void OpenUnusedMedia(Window owner)
    {
        if (unusedMedia is not null)
        {
            unusedMedia.Activate();
            return;
        }
        var c = composition!;
        var model = new UnusedMediaViewModel(c.FindUnusedMedia, c.Library.Layout.Root, new ShellRecycleBin(), line => log?.Write(line));
        unusedMedia = new UnusedMediaWindow(model) { Owner = owner };
        unusedMedia.Closed += (_, _) => unusedMedia = null;
        unusedMedia.Show();
    }

    /// <summary>📱 Remote (C8.1 decision 9): opens the one Phone Remote window, or brings it forward.</summary>
    private void OpenPhoneRemote()
    {
        if (phoneRemote is not null)
        {
            phoneRemote.Activate();
            return;
        }
        phoneRemote = new PhoneRemoteWindow(remote!) { Owner = MainWindow };
        phoneRemote.Closed += (_, _) => phoneRemote = null;
        phoneRemote.Show();
    }

    /// <summary>Show in folder (LIB-009): Explorer opens the file's folder with the file selected.</summary>
    private void ShowInFolder(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = false });
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            log?.Error("Show in folder failed", e);
        }
    }

    /// <summary>Opens a Help page in the default browser (HLP-001, PLT-004). The browser opens on its own; the app doesn't wait.</summary>
    private void ShellOpen(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            log?.Error("Opening Help failed", e);
        }
    }

    /// <summary>Asks the Settings window to close (it asks to save first). False when cancelled.</summary>
    private bool CloseSettings()
    {
        settings?.Close();
        return settings is null;
    }

    /// <summary>Closes the main window, so each editor asks to save first; when it closes, <see cref="OnExit"/> starts the new copy.</summary>
    private void Restart()
    {
        log?.Write("Restarting to open another Library");
        restart = true;
        MainWindow?.Close();
        if (MainWindow is { IsVisible: true })
            restart = false; // an editor's Cancel kept the app open
    }

    /// <summary>Another copy was started (C9.1 decision 5): the operator window comes to the front, restored if minimised.</summary>
    private void BringToFront()
    {
        if (MainWindow is not { IsVisible: true } main)
            return;
        if (main.WindowState == WindowState.Minimized)
            main.WindowState = WindowState.Normal;
        main.Activate();
    }

    /// <summary>Raised on a system thread: re-check the displays on the UI thread (ARCH 7.5).</summary>
    private void OnDisplaysChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() => composition?.SetDisplays(Displays.All()));
}
