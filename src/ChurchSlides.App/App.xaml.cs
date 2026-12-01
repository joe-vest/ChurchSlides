using System.Windows;
using Microsoft.Win32;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App;

/// <summary>
/// Startup and shutdown (ARCH 4.3): one instance, the log and exception guards (SAFE-006), the Library folder
/// (LIB-010), then the <see cref="Composition"/>, the operator window and the Output window, with hotkeys on both.
/// Start switch: <c>--no-resident-next</c> turns off the resident next slide for the G1 comparison (decision 9).
/// </summary>
public partial class App : Application
{
    private Mutex? single;
    private FileLog? log;
    private Composition? composition;
    private OutputWindow? output;
    private OperatorViewModel? vm;
    private SystemReadout? readout;
    private ShowEditors? editors;
    private ServiceEditors? serviceEditors;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        single = new Mutex(true, @"Local\ChurchSlides.SingleInstance", out var first);
        if (!first)
        {
            single = null;
            MessageBox.Show("ChurchSlides is already running.", "ChurchSlides");
            Shutdown();
            return;
        }

        var paths = LocalDataPaths.Default();
        log = new FileLog(paths.LogFile);
        DispatcherUnhandledException += (_, a) =>
        {
            log.Error("Unhandled exception", a.Exception);
            a.Handled = true; // never close the app or blank the Output (SAFE-006)
        };
        TaskScheduler.UnobservedTaskException += (_, a) =>
        {
            log.Error("Unobserved task exception", a.Exception);
            a.SetObserved();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, a) => log.Write($"Fatal exception: {a.ExceptionObject}");
        log.Write("Starting");

        var folder = LibraryPrompt.Resolve(new LocalSettingsStore(paths), log);
        if (folder is null)
        {
            Shutdown();
            return;
        }

        var residentNext = !e.Args.Contains("--no-resident-next", StringComparer.OrdinalIgnoreCase);
        composition = new Composition(paths, folder, new SystemClock(), Displays.All(), log, residentNext);

        vm = new OperatorViewModel(composition, log);
        readout = new SystemReadout(composition.Frames);
        var main = new MainWindow(vm, readout, composition.CurrentPreview, composition.NextPreview);
        MainWindow = main;
        KeyRouter.Attach(main, vm.Press);
        var shows = editors = new ShowEditors(composition, log);
        vm.CatalogRequested += shows.OpenCatalog;
        var services = serviceEditors = new ServiceEditors(composition, shows);
        vm.ServicesRequested += services.OpenServices;
        vm.EditServiceRequested += id => services.Open(id, main);
        main.Closing += (_, a) => a.Cancel = !shows.CloseAll() || !services.CloseAll(); // each editor asks to save first (SAFE-001)
        main.Closed += (_, _) => Shutdown();
        main.Show();

        output = new OutputWindow(composition.OutputStage, composition.Placement);
        composition.PlacementChanged += output.Place;
        KeyRouter.Attach(output, vm.Press); // hotkeys work whichever window has focus (LIVE-021)
        output.Show();
        if (composition.Placement.Notice is { } notice)
            log.Write(notice);
        SystemEvents.DisplaySettingsChanged += OnDisplaysChanged;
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
        vm?.Dispose();
        composition?.Dispose();
        log?.Write("Exited");
        single?.ReleaseMutex();
        single?.Dispose();
        base.OnExit(e);
    }

    /// <summary>Raised on a system thread: re-check the displays on the UI thread (ARCH 7.5).</summary>
    private void OnDisplaysChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() => composition?.SetDisplays(Displays.All()));
}
