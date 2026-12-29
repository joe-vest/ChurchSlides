using System.Globalization;
using System.Windows.Media;
using System.Windows.Threading;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Time;
using ChurchSlides.Audio;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Actions;
using ChurchSlides.Engine.Audio;
using ChurchSlides.Engine.Check;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Rendering;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Migration;
using ChurchSlides.Storage.Search;
using ChurchSlides.Storage.Watching;

namespace ChurchSlides.App;

/// <summary>
/// Builds the app's objects by hand, once, at startup (C2.2 decision 3: no DI container). Build it on the UI thread:
/// Library changes and display changes are applied there. Windows are not made here, so a test can build the whole
/// graph. <see cref="Dispose"/> stops things in order: the watcher, then the session and stages (audio stops), the Cue
/// poller and the player, then the render thread.
/// </summary>
public sealed class Composition : IDisposable
{
    private const long ImageCacheBytes = 48L << 20;
    private const long ThumbnailBytes = 16L << 20;
    private const long PictureBytes = 4L << 20;

    /// <summary>About 2,500 songs of waveform peaks on disk (C5.2g decision 4).</summary>
    private const long WaveformCacheBytes = 5L << 20;

    private readonly FileLog log;
    private readonly LocalDataPaths paths;
    private readonly IClock clock;
    private readonly Dispatcher dispatcher;
    private readonly SlideModels models;
    private readonly PresentingPower power = new();
    private readonly PresentingFigures figures = new();
    private readonly IAudioPlayer? audio;
    private readonly IAudioPlayer? editorPlayer;
    private readonly CuePoller? poller;
    private readonly SecondTicker ticker;
    private readonly ActionWaker waker;
    private readonly Lazy<InstalledFonts> installedFonts = new(InstalledFonts.FromSystem);
    private OutputDriver? driver;
    private ServiceStateRecorder? recorder;
    private readonly LastSessionStore lastSession;
    private LastSessionRecorder? lastSessionRecorder;
    private UsageLogRecorder? usageLog;
    private CanvasAspect aspect;
    private string? outputDisplay;
    private IReadOnlyList<DisplayInfo> displays;

    /// <param name="audio">
    /// Plays Show audio for every session (C4.1); owned and disposed here. Null means no audio (AUD-020): tests pass a
    /// fake or nothing, never a real sound device.
    /// </param>
    /// <param name="editorAudio">The Show editors' own player (C4.2 decision 5), owned and disposed here; null turns their playback off.</param>
    /// <param name="connectProjector">Connects to the projector on a port (C11.5 decision 1); null means no projectors: tests never open a real port.</param>
    public Composition(LocalDataPaths paths, string libraryFolder, IClock clock, IReadOnlyList<DisplayInfo> displays, FileLog log,
        IAudioPlayer? audio = null, IAudioPlayer? editorAudio = null, Func<string, IProjector>? connectProjector = null)
    {
        this.log = log;
        this.paths = paths;
        this.clock = clock;
        this.displays = displays;
        dispatcher = Dispatcher.CurrentDispatcher;
        this.audio = audio;
        if (audio is not null)
        {
            // The player and the poller run on other threads: both reach the session on this one (STATUS, C0.4b).
            audio.Ended += reason => dispatcher.BeginInvoke(() => Session?.ReportAudioEnded(reason));
            poller = new CuePoller(audio, () => Session?.NextCueAt, new DispatcherSynchronizationContext(dispatcher), () => Session?.ReportAudioPosition(),
                e => log.Error("Cue poller failed", e)); // SAFE-006
        }
        editorPlayer = editorAudio;
        if (editorAudio is not null)
            EditorAudio = new EditorAudio(editorAudio, dispatcher);
        Projectors = new ProjectorControl(connectProjector, action => dispatcher.BeginInvoke(action));
        Projectors.StatusChanged += () => ProjectorDriver.Update([.. Projectors.Connected.Select(p => p.Projector)]);
        Drafts = new FileDraftStore(paths);
        outputDisplay = new LocalSettingsStore(paths).Load().OutputDisplay;

        var droppedTimers = new HashSet<string>(VariableNames.Comparer);
        Library = new FolderLibrary(libraryFolder, migrations: LibraryMigrations.Create(name => droppedTimers.Add(name)));
        Loaded = LoadedLibrary.Load(Library);
        LogDroppedTimers(droppedTimers);
        models = new SlideModels(Loaded);
        Search.Load(Loaded.Shows);
        CheckDismissals = new CheckDismissals(Library.ServiceStates, log.Write);
        Library.Monitor.Scan(); // the startup state, so the watcher reports only later changes (C1.4a)
        Watcher = new FolderWatcher(Library.Monitor, clock);
        Watcher.Updated += update => dispatcher.BeginInvoke(() => Guard("Library update", () => ApplyLibraryUpdate(update)));
        Watcher.Unavailable += () => dispatcher.BeginInvoke(() => LibraryUnavailable?.Invoke());
        Watcher.Available += () => dispatcher.BeginInvoke(() => LibraryAvailable?.Invoke());
        Watcher.Failed += e => log.Error("Library watcher failed", e); // SAFE-006: it looks at everything again next tick

        RenderThread = new RenderThread(e => log.Error("Render thread failed", e)); // SAFE-006
        Images = new ImageCache(paths.ImageCacheFolder, libraryFolder, ImageCacheBytes);
        Waveforms = new EditorWaveforms(new WaveformCache(paths.WaveformCacheFolder, WaveformCacheBytes), Library.Layout.Root, log.Write);
        Placement = OutputPlacement.Choose(displays, outputDisplay);
        Frames = new FrameCounter { RefreshHz = Placement.Display.RefreshHz };
        aspect = Loaded.Settings.Canvas;
        Thumbnails = new Thumbnails(RenderThread, Images, aspect, ThumbnailBytes);
        Pictures = new SlidePictures(RenderThread, Images, Thumbnails, aspect, PictureBytes);

        var window = NewWindow();
        OutputStage = new OutputStage(window, residentNext: true, Frames); // C9.2b: the resident next slide stays
        CurrentPreview = new OutputStage(window);
        NextPreview = new OutputStage(window);
        OutputStage.RenderFailed += e => log.Error("Output render failed", e);
        CurrentPreview.RenderFailed += e => log.Error("Preview render failed", e);
        NextPreview.RenderFailed += e => log.Error("Preview render failed", e);
        OutputStage.Swapped += (_, time) => OnSwapped(time);
        Frames.FadeMeasured += figures.Fade;
        OutputStage.TimersRedrawn += time =>
        {
            figures.TimerRedraw(time);
            LogSlowRedraw("Output", time);
        };
        CurrentPreview.TimersRedrawn += time => LogSlowRedraw("Current Preview", time);
        NextPreview.TimersRedrawn += time => LogSlowRedraw("Next Preview", time);
        RefreshLogo();
        ticker = new SecondTicker(clock, OnSecond, dispatcher);
        waker = new ActionWaker(clock, () => Session?.NextActionDue, () => Session?.RunDueActions(), dispatcher); // C5.2 decision 4

        Watcher.Start();
        lastSession = new LastSessionStore(paths);
        var last = lastSession.Load();
        WriteLastSession(new LastSession { Running = true });
        if (!Reopen(last) && Loaded.Services.Count > 0)
            Open(Loaded.Services[0].Id); // newest first (decision 5)
    }

    /// <summary>
    /// After a crash while presenting (SAFE-005, C9.1 decision 3): opens that Service with the slide that was showing
    /// selected, and nothing presented. False when the last run ended cleanly, wasn't presenting, or its Service is gone.
    /// </summary>
    private bool Reopen(LastSession last)
    {
        if (!last.Running)
            return false;
        if (!last.Presenting || last.ServiceId is not { } id || Loaded.FindService(id) is null)
        {
            log.Write(last.Presenting
                ? "ChurchSlides didn't close properly; the Service it was presenting is no longer in the Library."
                : "ChurchSlides didn't close properly (it wasn't presenting).");
            return false;
        }
        Open(id);
        if (last.ItemId is { } item && last.SlideId is { } slide)
            Session!.Select(item, slide, CommandOrigin.Operator); // a slide no longer there selects nothing
        Reopened = Session;
        log.Write($"ChurchSlides didn't close properly; reopened \"{Session!.State.Service.Name}\" at the slide that was showing.");
        return true;
    }

    /// <summary>A Service was opened (decision 5).</summary>
    public event Action<PresentationSession>? SessionOpened;

    /// <summary>The Library changed on disk and was reloaded (decision 11), or we saved something (<c>IsOwn</c>, C2.4 decision 16).</summary>
    public event Action<LibraryChanges>? LibraryChanged;

    /// <summary>Just after each whole second, once the Timers have ticked: the operator's pending-Action line counts down (ACT-043).</summary>
    public event Action? SecondTicked;

    /// <summary>The Library folder's problem files changed (LIB-009, C9.1 decision 6): read <see cref="LibraryMonitor.Problems"/> again.</summary>
    public event Action? LibraryProblemsChanged;

    /// <summary>The Library folder went away; what is in memory keeps presenting.</summary>
    public event Action? LibraryUnavailable;

    /// <summary>The Library folder is back (LIB-007); <see cref="LibraryChanged"/> follows if something in it changed.</summary>
    public event Action? LibraryAvailable;

    /// <summary>The Output moved to another display or size (LIVE-002, ARCH 7.5).</summary>
    public event Action<OutputPlacement>? PlacementChanged;

    /// <summary>This computer wrote a Service's usage log while Live (C10.4 decision 6), on the UI thread: an open Catalog recounts.</summary>
    public event Action<ServiceUsageLog>? UsageLogSaved;

    /// <summary>The connected displays changed (<see cref="SetDisplays"/>), for the Settings window's list (LIVE-001).</summary>
    public event Action? DisplaysChanged;

    public FolderLibrary Library { get; }
    public LoadedLibrary Loaded { get; }

    /// <summary>The Catalog index (CAT-003..005), kept in step with <see cref="Loaded"/>.</summary>
    public CatalogSearch Search { get; } = new();

    /// <summary>The editors' autosaved drafts, machine-local (SAFE-001).</summary>
    public IDraftStore Drafts { get; }
    public RenderThread RenderThread { get; }
    public ImageCache Images { get; }
    public Thumbnails Thumbnails { get; private set; }
    public SlidePictures Pictures { get; private set; }
    public FrameCounter Frames { get; }
    public OutputStage OutputStage { get; }
    public OutputStage CurrentPreview { get; }
    public OutputStage NextPreview { get; }
    public OutputPlacement Placement { get; private set; }

    /// <summary>The Output window is shown only while presenting, Rehearse or Live (LIVE-001, F20); the projector shows the desktop otherwise.</summary>
    public bool IsOutputShown { get; private set; }

    /// <summary><see cref="IsOutputShown"/> changed.</summary>
    public event Action<bool>? OutputShownChanged;

    /// <summary>The connected displays, for the Settings window's Output display list (LIVE-001).</summary>
    public IReadOnlyList<DisplayInfo> Displays => displays;

    /// <summary>Today and now, for presets such as the coming Sunday (CLAUDE.md rule 10).</summary>
    public IClock Clock => clock;

    /// <summary>The Show editors' player, blocked while the service's audio plays (C4.2 decision 5); null when there is none.</summary>
    public EditorAudio? EditorAudio { get; }

    /// <summary>The projectors set up on this computer (PRJ-001).</summary>
    public ProjectorControl Projectors { get; }

    /// <summary>Blanks the projectors with Black or by themselves (PRJ-003, PRJ-004).</summary>
    public ProjectorDriver ProjectorDriver { get; } = new();

    /// <summary>The Audio tab's waveforms, read only while no service is presenting (C5.2g decision 3).</summary>
    public EditorWaveforms Waveforms { get; }

    /// <summary>The pre-service check's dismissals, in the Service state file (CHK-002).</summary>
    public CheckDismissals CheckDismissals { get; }

    /// <summary>The open Service's session, or null when the Library has no Service.</summary>
    public PresentationSession? Session { get; private set; }

    /// <summary>The session reopened at startup after a crash while presenting (SAFE-005); null after a clean exit.</summary>
    public PresentationSession? Reopened { get; private set; }

    /// <summary>The editors' drafts waiting from an earlier run, for the Home notice (SAFE-004).</summary>
    public LeftoverDraftsResult FindLeftoverDrafts() => LeftoverDrafts.Find(Drafts, Loaded);

    internal FolderWatcher Watcher { get; }

    /// <summary>Opens a Service (decision 5). The caller keeps this away from a session that is presenting.</summary>
    public void Open(Id<Service> serviceId)
    {
        if (Loaded.FindService(serviceId) is not { } service)
            return;
        CloseSession();
        var session = new PresentationSession(service, Loaded.FindShow, () => Loaded.Settings.Timers, e => log.Error("Presentation listener failed", e), clock, audio);
        Session = session;
        driver = new OutputDriver(session, models, () => Loaded.Settings, OutputStage, CurrentPreview, NextPreview);
        ProjectorDriver.Follow(session); // after the Output, which goes black first (PRJ-003)
        recorder = new ServiceStateRecorder(session, Library.ServiceStates, log.Write);
        lastSessionRecorder = new LastSessionRecorder(session, lastSession, clock, log.Write); // SAFE-005
        usageLog = new UsageLogRecorder(session, Library.UsageLogs, Loaded.FindShow, clock, log.Write); // CCLI-010
        usageLog.Saved += saved => dispatcher.BeginInvoke(() => UsageLogSaved?.Invoke(saved)); // C10.4 decision 6
        session.StateChanged += OnState;
        session.AudioChanged += OnAudio;
        session.PendingActionsChanged += OnPendingActions;
        SessionOpened?.Invoke(session);
    }

    /// <summary>
    /// Opens a catalog Show for editing (C2.3c). Its saves update what is presented at once (LIVE-040, decision 15).
    /// Null, with <paramref name="problem"/> set, when the Show can't be edited.
    /// </summary>
    public ShowEditSession? EditShow(Id<Show> id, out string? problem) =>
        ShowEditSession.Open(Library, Drafts, id, clock, ApplySavedShow, out problem);

    /// <summary>The Catalog's operations (C2.4). <paramref name="isOpenInEditor"/> keeps them off Shows being edited (decision 6).</summary>
    public CatalogOperations Catalog(Func<Id<Show>, bool> isOpenInEditor) =>
        new(Library, Loaded, Drafts, isOpenInEditor, ApplyChanges);

    /// <summary>
    /// Opens a Service for editing (C2.5). Its saves update the operator's list and a presenting session at once
    /// (LIVE-040, ARCH 5.2). Null, with <paramref name="problem"/> set, when the Service can't be edited.
    /// </summary>
    public ServiceEditSession? EditService(Id<Service> id, out string? problem) =>
        ServiceEditSession.Open(Library, Drafts, id, clock, ApplySavedService, Loaded.FindShow, out problem);

    /// <summary>The Services window's operations (C2.5 decisions 4 and 5).</summary>
    public ServiceOperations Services(Func<Id<Service>, bool> isPresenting, Func<Id<Service>, bool> isOpenInEditor) =>
        new(Library, Loaded, Drafts, isPresenting, isOpenInEditor, ApplyChanges);

    /// <summary>Save as Service Template and the Service Templates tab (C3.3 decisions 5 and 7).</summary>
    public ServiceTemplateOperations ServiceTemplates() => new(Library, Loaded, ApplyChanges);

    /// <summary>The Settings window's Library tab (C2.6). Saves reach the Output as a change from elsewhere does (decision 8).</summary>
    public SettingsOperations Settings() => new(Library, Loaded, ApplyChanges);

    /// <summary>Clean up unused media's scan (LIB-012, C10.6 decision 2): the Library files and this computer's drafts, read fresh.</summary>
    public MediaScan FindUnusedMedia() => UnusedMedia.Find(Library, Drafts);

    /// <summary>
    /// Opens a Template for editing (C3.1). Its saves reach every slide that resolves to it at once (TPL-003, decision
    /// 14). Null, with <paramref name="problem"/> set, when the Template can't be edited.
    /// </summary>
    public TemplateEditSession? EditTemplate(Id<Template> id, out string? problem) =>
        TemplateEditSession.Open(Library, Loaded, Drafts, id, clock, ApplySavedTemplate, out problem);

    /// <summary>The Templates window's operations (C3.1 decisions 2, 9 and 10).</summary>
    public TemplateOperations Templates(Func<Id<Template>, bool> isOpenInEditor) =>
        new(Library, Loaded, Drafts, isOpenInEditor, ApplyChanges);

    /// <summary>
    /// The Service Editor's Scripture panel (C7.2b): the Library's Bibles read through this computer's cache, fitted with
    /// the check's measure, and this computer's last chosen Bible (decision 14).
    /// </summary>
    public Services.ScriptureEditing ScriptureEditing() => new(BibleSources, new LocalSettingsStore(paths));

    /// <summary>The Show Editor's Slide pane state on this computer (C11.3 decision 9).</summary>
    public Editing.SlidePaneSetting SlidePane() => new(new LocalSettingsStore(paths));

    private ScriptureSources BibleSources() =>
        ScriptureSources.For(Loaded, Library.Layout, paths.BibleCacheFolder, SlideMeasure.Overflowing(Loaded.Settings.Canvas));

    /// <summary>The cache folder Bibles are indexed into on import (SCR-005).</summary>
    public string BibleCacheFolder => paths.BibleCacheFolder;

    /// <summary>Copies a chosen image into the Library's media/images/ (LIB-003; the slide background override, C3.1 decision 13).</summary>
    public MediaImport ImportImage(string path) => MediaFiles.Import(Library.Layout, path, MediaFileKind.Image);

    /// <summary>Copies a chosen MP3 into <c>media/audio/</c> (LIB-003, C4.2 decision 8).</summary>
    public MediaImport ImportAudio(string path) => MediaFiles.Import(Library.Layout, path, MediaFileKind.Audio);

    /// <summary>A Show editor's Audio tab tools: its own handle on the editors' player, file lengths, import. Null without a player.</summary>
    public EditorAudioTools? AudioTools() => EditorAudio is { } shared
        ? new EditorAudioTools(shared.NewHandle(), path => AudioFiles.LengthOf(path.ResolveUnder(Library.Layout.Root)), ImportAudio, Waveforms)
        : null;

    /// <summary>After a Template editor save: the Template goes into the loaded Library, then as for any own change.</summary>
    internal void ApplySavedTemplate(Template template)
    {
        Loaded.Put(template);
        ApplyChanges(LibraryChanges.OwnTemplates());
    }

    /// <summary>After a Service editor save: the Service goes into the loaded Library, then as for any own change.</summary>
    internal void ApplySavedService(Service service)
    {
        Loaded.Put(service);
        ApplyChanges(LibraryChanges.Own(service.Id));
    }

    /// <summary>After an editor save (the watcher doesn't report our own saves): the Show goes into the loaded Library.</summary>
    internal void ApplySavedShow(Show show)
    {
        Loaded.Put(show);
        ApplyChanges(LibraryChanges.Own([show.Id]));
    }

    /// <summary>
    /// After a change already in <see cref="Loaded"/>, our own or one from elsewhere: the search is updated, every cached
    /// model dropped, settings applied and the current slide re-sent with a Cut (LIVE-040), then
    /// <see cref="LibraryChanged"/> raised (C2.4 decision 16).
    /// </summary>
    internal void ApplyChanges(LibraryChanges changes)
    {
        SyncSearch(changes);
        models.Clear();
        if (changes.Settings)
            ApplySettingsChange();
        RefreshSession();
        LibraryChanged?.Invoke(changes);
    }

    /// <summary>Whether this Service is open in the operator window and presenting (C2.5 decision 5).</summary>
    public bool IsPresenting(Id<Service> id) => Session?.State is { IsPresenting: true } state && state.Service.Id == id;

    /// <summary>An editor's thumbnail of a resolved slide. Null, logged, when it fails: a missing thumbnail is cosmetic.</summary>
    public async Task<ImageSource?> ThumbnailAsync(RenderModel model)
    {
        try
        {
            return await Thumbnails.GetAsync(model);
        }
        catch (Exception e)
        {
            log.Error("Editor thumbnail failed", e);
            return null;
        }
    }

    /// <summary>The fonts this computer has (C10.9 decision 3), read the first time they're needed and kept.</summary>
    public InstalledFonts InstalledFonts => installedFonts.Value;

    /// <summary>The editors' font menu as it stands now (SLD-021e): the Library's standard fonts, then this computer's.</summary>
    public IReadOnlyList<FontMenuItem> FontMenu() => Editing.FontMenu.Build(Loaded.Settings.StandardFonts, InstalledFonts);

    /// <summary>A slide's resolved model in the open Service, for its thumbnail. Null when the slide isn't there.</summary>
    public RenderModel? ModelFor(SlideRef slide) => Session is { } session ? models.For(session.State, slide) : null;

    /// <summary>A slide's JPEG for a program (REM-014), or null when the slide isn't in the open Service. Call on the UI thread; it never waits for it.</summary>
    public async Task<byte[]?> PictureAsync(SlideRef slide, bool medium, CancellationToken cancel) =>
        ModelFor(slide) is { } model ? await Pictures.GetAsync(model, medium, cancel).ConfigureAwait(false) : null;

    /// <summary>
    /// What the pre-service check reads for the open Service (C6.2 decision 1): overflow measured by
    /// <see cref="TextLayout"/> at 1080 lines (SLD-028), media looked up in the Library folder (LIB-011), the monitor's
    /// problems (LIB-009), whether the Output is full screen on a second display (LIVE-002) and whether a font is installed
    /// here (SLD-021d), and Scripture references read in their Bible (C11.2 decision 5). Null with no Service open.
    /// Measuring runs on this thread.
    /// </summary>
    public CheckInput? PreServiceCheckInput()
    {
        if (Session is not { } session)
            return null;
        var root = Library.Layout.Root;
        return CheckInput.For(session.State.Service, Loaded) with
        {
            Overflowing = SlideMeasure.Overflowing(Loaded.Settings.Canvas),
            MediaExists = path => File.Exists(path.ResolveUnder(root)),
            LibraryProblems = Library.Monitor.Problems,
            OutputFullScreen = Placement.FullScreen,
            FontInstalled = InstalledFonts.Contains,
            ReferenceError = ScriptureItems.ReferenceErrors(BibleSources()),
        };
    }

    /// <summary>
    /// Re-chooses the Output display after a display change (ARCH 7.5), then raises <see cref="DisplaysChanged"/>. The Output
    /// stays put when the choice is the same.
    /// </summary>
    public void SetDisplays(IReadOnlyList<DisplayInfo> displays)
    {
        this.displays = displays;
        Place();
        DisplaysChanged?.Invoke();
    }

    /// <summary>
    /// The Output display chosen in Settings (LIVE-001, C2.6 decision 10), already written to settings.json by the
    /// caller; null is automatic. The Output moves at once, as for a display change.
    /// </summary>
    public void SetOutputDisplay(string? deviceName)
    {
        outputDisplay = deviceName;
        Place();
    }

    private void Place()
    {
        var placement = OutputPlacement.Choose(displays, outputDisplay);
        if (placement == Placement)
            return;
        var resize = placement.Size != Placement.Size;
        Placement = placement;
        Frames.RefreshHz = placement.Display.RefreshHz;
        if (resize)
            ReplaceWindow();
        PlacementChanged?.Invoke(placement);
    }

    /// <summary>
    /// Applies a watcher update on the UI thread (decision 11): reloads the files, drops every cached model, refreshes
    /// the session and re-sends the current slide with a Cut (LIVE-040). A deleted current Service keeps presenting
    /// from memory. Changed problem files raise <see cref="LibraryProblemsChanged"/> (LIB-009).
    /// </summary>
    internal void ApplyLibraryUpdate(LibraryUpdate update)
    {
        var changes = Loaded.Apply(update, Library);
        if (!changes.IsEmpty)
            ApplyChanges(changes);
        if (update.ProblemsChanged)
            LibraryProblemsChanged?.Invoke();
    }

    /// <summary>
    /// Settings changed here or elsewhere (C2.6 decision 8): a new canvas gets a new pre-render window and thumbnails
    /// (SLD-004: nothing is rewritten, the slides stretch); otherwise the logo is fetched again (LIVE-012). The
    /// transition and copyright settings are read at the next send.
    /// </summary>
    private void ApplySettingsChange()
    {
        if (Loaded.Settings.Canvas == aspect)
        {
            RefreshLogo();
            return;
        }
        aspect = Loaded.Settings.Canvas;
        Thumbnails = new Thumbnails(RenderThread, Images, aspect, ThumbnailBytes);
        Pictures = new SlidePictures(RenderThread, Images, Thumbnails, aspect, PictureBytes);
        ReplaceWindow();
    }

    /// <summary>The search takes the changed Shows from <see cref="Loaded"/>, with no second file read (CAT-005).</summary>
    private void SyncSearch(LibraryChanges changes)
    {
        foreach (var id in changes.Shows)
        {
            if (Loaded.FindShow(id) is { } show)
                Search.Upsert(show);
            else
                Search.Remove(id);
        }
    }

    private void RefreshSession()
    {
        if (Session is not { } session)
            return;
        session.Refresh(Loaded.FindService(session.State.Service.Id) ?? session.State.Service);
        driver?.RefreshCurrent();
    }

    public void Dispose()
    {
        Watcher.Dispose();
        ticker.Dispose();
        waker.Dispose();
        CloseSession();
        WriteLastSession(new LastSession()); // a clean exit (SAFE-005)
        Projectors.Dispose();
        poller?.Dispose();
        (audio as IDisposable)?.Dispose();
        (editorPlayer as IDisposable)?.Dispose();
        power.Dispose();
        RenderThread.Dispose();
    }

    /// <summary>
    /// C5.1c decision 2: a Timer a version 1 Service or Service Template had, and the Library list lacks, gets one log
    /// line, so it can be added again in Settings.
    /// </summary>
    private void LogDroppedTimers(IEnumerable<string> names)
    {
        foreach (var name in names.Where(n => TimerListEditing.Find(Loaded.Settings, n) is null))
            log.Write($"Timer \"{name}\" was on a Service from an older version and isn't in the Library's Timers: add it in Settings ▸ Timers.");
    }

    /// <summary>C5.1 decision 4: a Timer slot redraw over 10 ms is logged, to be read on the church PC.</summary>
    private void LogSlowRedraw(string stage, TimeSpan time)
    {
        if (time.TotalMilliseconds > 10)
            log.Write(string.Create(CultureInfo.InvariantCulture, $"{stage} Timer redraw {time.TotalMilliseconds:F1} ms"));
    }

    /// <summary>PLT-006: every swap goes into the presenting summary; only a slow one gets its own line (C9.2 decision 1).</summary>
    private void OnSwapped(TimeSpan time)
    {
        figures.Swap(time);
        if (PresentingFigures.SlowSwapLine(time) is { } line)
            log.Write(line);
    }

    /// <summary>The status bar's working-set sample, each second (PLT-005): its peak while presenting goes into the summary.</summary>
    public void ReportWorkingSet(long bytes) => figures.WorkingSet(bytes);

    /// <summary>A presenting run ended (stop, a Service closed or exit): its summary line (C9.2 decision 1).</summary>
    private void WriteFigures()
    {
        if (figures.Stop(clock.Now) is { } line)
            log.Write(line);
    }

    /// <summary>A new pre-render window for the output size and canvas aspect (C2.1b follow-up), then everything re-sent.</summary>
    private void ReplaceWindow()
    {
        var window = NewWindow();
        OutputStage.Window = window;
        CurrentPreview.Window = window;
        NextPreview.Window = window;
        RefreshLogo();
        driver?.RefreshCurrent();
    }

    /// <summary>Logs one line per Output pre-render (on the render thread), so the shadow's and outline's cost can be read on the church PC (SLD-025, SLD-025a).</summary>
    private PreRenderWindow NewWindow()
    {
        var size = Placement.Size;
        return new(RenderThread, Images, size, aspect, (model, time) => log.Write(PreRenderLog.Line(model, time, size)));
    }

    private void RefreshLogo()
    {
        var window = OutputStage.Window;
        LogoLayer.GetAsync(Images, Loaded.Settings.LogoPath, window.Output, window.Aspect).ContinueWith(task => dispatcher.BeginInvoke(() =>
        {
            if (!task.IsCompletedSuccessfully)
            {
                log.Error("Logo failed", task.Exception!.GetBaseException());
                return;
            }
            if (!ReferenceEquals(window, OutputStage.Window))
                return; // a newer size asked for its own
            OutputStage.SetLogo(task.Result);
            CurrentPreview.SetLogo(task.Result);
            if (Session?.State.Screen == ScreenState.Logo)
                driver?.RefreshCurrent(); // the Logo screen is showing the old one
        }), TaskScheduler.Default);
    }

    private void OnState(PresentationState state)
    {
        power.Set(state.IsPresenting);
        Waveforms.SetPresenting(state.IsPresenting);
        if (state.IsPresenting && !figures.IsRunning)
            figures.Start(clock.Now);
        else if (!state.IsPresenting)
            WriteFigures();
        SetOutputShown(state.IsPresenting);
    }

    private void SetOutputShown(bool shown)
    {
        if (shown == IsOutputShown)
            return;
        IsOutputShown = shown;
        OutputShownChanged?.Invoke(shown);
    }

    /// <summary>Each second from the <see cref="SecondTicker"/> (tests call it too). The session ignores ticks while not presenting.</summary>
    internal void OnSecond()
    {
        Session?.TickTimers();
        lastSessionRecorder?.Tick();
        SecondTicked?.Invoke();
    }

    private void OnPendingActions(IReadOnlyList<PendingAction> _) => waker.Arm();

    /// <summary>Audio started: the poller watches its position until it stops (C4.1 decision 5), and the editors may not play (C4.2 decision 5).</summary>
    private void OnAudio(AudioStatus status)
    {
        if (status.IsPlaying)
            poller?.Wake();
        EditorAudio?.SetBlocked(status.IsPlaying);
    }

    private void CloseSession()
    {
        if (Session is null)
            return;
        Session.StateChanged -= OnState;
        Session.AudioChanged -= OnAudio;
        Session.PendingActionsChanged -= OnPendingActions;
        audio?.Stop(); // the session is going: nothing may play on without it
        WriteFigures(); // exit while presenting
        EditorAudio?.SetBlocked(false);
        driver?.Dispose();
        ProjectorDriver.Follow(null); // a blank that Black caused ends (C11.5 decision 17)
        recorder?.Dispose();
        lastSessionRecorder?.Dispose();
        usageLog?.Dispose();
        power.Set(false);
        Waveforms.SetPresenting(false);
        SetOutputShown(false);
        Session = null;
        driver = null;
        recorder = null;
        lastSessionRecorder = null;
        usageLog = null;
        waker.Arm(); // no session: stops
    }

    private void WriteLastSession(LastSession session)
    {
        var result = lastSession.Save(session);
        if (!result.Succeeded)
            log.Write($"Last session: not saved ({result.Outcome} {result.Error}).");
    }

    private void Guard(string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            log.Error(what, e); // SAFE-006: a bad update never takes the Output down
        }
    }
}
