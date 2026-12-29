using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Actions;
using ChurchSlides.Engine.Audio;
using ChurchSlides.Engine.Check;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App;

/// <summary>A Service in the toolbar's drop-down (C2.2 decision 5).</summary>
public sealed record ServiceChoice(Id<Service> Id, string Label);

/// <summary>
/// The operator window (LIVE-003, LIVE-004, LIVE-013, LIVE-016; C2.2 decisions 5, 7, 11). Every command goes through the
/// session's <see cref="ICommandApi"/> as the Operator, so buttons, hotkeys and clicks follow the same rules. Rows are
/// rebuilt when the sequence changes (a Library change, LIVE-040) and only re-marked when the position moves.
/// Use on the UI thread.
/// </summary>
public sealed class OperatorViewModel : ObservableObject, IDisposable
{
    private const CommandOrigin Operator = CommandOrigin.Operator;

    private readonly Composition composition;
    private readonly FileLog log;
    private readonly IOperatorPrompts prompts;
    private readonly IRemoteSwitch? remote;
    private readonly ErrorGuard? errors;
    private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
    private PresentationSession? session;
    private ServiceSequence? shownSequence;
    private IReadOnlyList<ServiceItemRow> items = [];
    private IReadOnlyList<ServiceChoice> services = [];
    private ServiceChoice? selectedService;
    private string? placementNotice;
    private string? unavailableNotice;
    private string? deletedNotice;
    private string? reopenNotice;
    private string? draftsNotice;
    private string? errorNotice;
    private DateTimeOffset errorNoticeUntil;
    private AudioStatus audio = AudioStatus.None;
    private IReadOnlyList<PendingAction> pending = [];
    private bool actionsPaused;
    private DateTimeOffset? endLiveArmedUntil;
    private bool endLiveArmed;
    private bool wasPresenting;
    private bool isCheckOpen;
    private bool isProblemsOpen;

    /// <param name="remote">The phone remote, for the 📱 Remote button (C8.1 decision 9); null hides it.</param>
    /// <param name="errors">The UI thread's guard, for the error notice (SAFE-006); null shows none.</param>
    public OperatorViewModel(Composition composition, FileLog log, IOperatorPrompts prompts, IRemoteSwitch? remote = null, ErrorGuard? errors = null)
    {
        this.composition = composition;
        this.log = log;
        this.prompts = prompts;
        this.remote = remote;
        this.errors = errors;
        placementNotice = composition.Placement.Notice;

        GoLiveCommand = new RelayCommand(GoLive, () => session is not null); // also while Rehearsing: switches to Live (MODE-002)
        RehearseCommand = new RelayCommand(() => StartOrStop(ServiceMode.Rehearse, IsRehearsing), () => session is not null && (!IsPresenting || IsRehearsing));
        PreviousCommand = new RelayCommand(() => session?.Previous(Operator), () => IsPresenting);
        NextCommand = new RelayCommand(() => session?.Next(Operator), () => IsPresenting);
        PreviousItemCommand = new RelayCommand(() => session?.PreviousItem(Operator), () => IsPresenting);
        NextItemCommand = new RelayCommand(() => session?.NextItem(Operator), () => IsPresenting);
        BlackCommand = new RelayCommand(() => session?.ToggleScreen(ScreenState.Black, Operator), () => IsPresenting);
        ClearCommand = new RelayCommand(() => session?.ToggleScreen(ScreenState.Clear, Operator), () => IsPresenting);
        LogoCommand = new RelayCommand(() => session?.ToggleScreen(ScreenState.Logo, Operator), () => IsPresenting);
        PlayAudioCommand = new RelayCommand(() => session?.RestartAudio(Operator), CanPlayAudio);
        StopAudioCommand = new RelayCommand(() => session?.StopAudio(Operator), () => audio.IsPlaying);
        ClickSlideCommand = new RelayCommand<SlideRow>(ClickSlide);
        ClickItemCommand = new RelayCommand<ServiceItemRow>(ClickItem);
        EditSlideCommand = new RelayCommand<SlideRow>(row =>
        {
            if (row is not null && session is { } open)
                EditSlideRequested?.Invoke(open.State.Service.Id, row.Ref, row.Index);
        });
        SetSkippedCommand = new RelayCommand<SlideRow>(
            row =>
            {
                if (row is not null && session is { } open)
                    SkipRequested?.Invoke(open.State.Service.Id, row.Ref, !row.IsSkipped);
            },
            row => row is { SkipBlockedReason: null });
        CatalogCommand = new RelayCommand(() => CatalogRequested?.Invoke());
        TemplatesCommand = new RelayCommand(() => TemplatesRequested?.Invoke());
        ServicesCommand = new RelayCommand(() => ServicesRequested?.Invoke());
        SettingsCommand = new RelayCommand(() => SettingsRequested?.Invoke());
        PhoneRemoteCommand = new RelayCommand(() => PhoneRemoteRequested?.Invoke());
        HelpCommand = new RelayCommand(() => HelpRequested?.Invoke());
        EditServiceCommand = new RelayCommand(() => EditServiceRequested?.Invoke(selectedService!.Id), () => selectedService is not null);
        Check = new CheckPanelViewModel(composition.PreServiceCheckInput, composition.CheckDismissals, e => log.Error("Pre-service check failed", e));
        Check.OpenRequested += OpenWarning;
        CheckCommand = new RelayCommand(() => IsCheckOpen = !IsCheckOpen, () => session is not null);
        Problems = new LibraryProblemsViewModel(() => composition.Library.Monitor.Problems, composition.Library.Layout.Root);
        ProblemsCommand = new RelayCommand(() => IsProblemsOpen = !IsProblemsOpen);
        Projectors = new ProjectorsViewModel(composition.Projectors, composition.ProjectorDriver, composition.Clock);
        Projectors.PropertyChanged += OnProjectors;

        composition.SessionOpened += Attach;
        composition.LibraryChanged += OnLibraryChanged;
        composition.LibraryUnavailable += OnLibraryUnavailable;
        composition.LibraryAvailable += OnLibraryAvailable;
        composition.PlacementChanged += OnPlacementChanged;
        composition.SecondTicked += OnSecond;
        composition.LibraryProblemsChanged += OnProblemsChanged;
        if (remote is not null)
            remote.StatusChanged += OnRemoteStatus;
        if (errors is not null)
            errors.Caught += ShowError;
        RefreshServices();
        var leftover = composition.FindLeftoverDrafts();
        foreach (var file in leftover.Gone)
            log.Write($"Draft {file} is left in the drafts folder: its object is no longer in the Library.");
        foreach (var problem in leftover.Problems)
            log.Write($"Draft {problem}");
        ShowDrafts(leftover.Waiting);
        if (composition.Session is { } open)
            Attach(open);
    }

    /// <summary>Checks the waiting drafts again (SAFE-004): the App calls it whenever an editor window closes.</summary>
    public void RefreshDrafts() => ShowDrafts(composition.FindLeftoverDrafts().Waiting);

    /// <summary>"Unsaved changes are waiting: …" naming the first three drafts (C9.1 decision 4); none, no notice.</summary>
    private void ShowDrafts(IReadOnlyList<LeftoverDraft> waiting)
    {
        var names = string.Join(", ", waiting.Take(3).Select(d => $"{KindLabel(d.Kind)} \"{d.Name}\""));
        var more = waiting.Count > 3 ? string.Create(CultureInfo.CurrentCulture, $" and {waiting.Count - 3} more") : "";
        var notice = waiting.Count == 0 ? null : $"Unsaved changes are waiting: {names}{more}. Open each to restore or discard it.";
        if (notice == draftsNotice)
            return;
        draftsNotice = notice;
        OnPropertyChanged(nameof(Notices));
    }

    private static string KindLabel(DraftKind kind) => kind == DraftKind.ServiceTemplate ? "Service Template" : kind.ToString();

    /// <summary>
    /// Starts presenting in Live Mode. While Rehearsing, switches to Live and presenting carries on (MODE-002). While lit,
    /// the first press shows <see cref="EndLiveLabel"/> for 10 s and a second press in that time stops (MODE-005,
    /// MODE-006; G1a: no separate Stop button).
    /// </summary>
    public IRelayCommand GoLiveCommand { get; }

    /// <summary>Starts presenting in Rehearse Mode; pressed again while lit, stops.</summary>
    public IRelayCommand RehearseCommand { get; }
    public IRelayCommand PreviousCommand { get; }
    public IRelayCommand NextCommand { get; }
    public IRelayCommand PreviousItemCommand { get; }
    public IRelayCommand NextItemCommand { get; }
    public IRelayCommand BlackCommand { get; }
    public IRelayCommand ClearCommand { get; }
    public IRelayCommand LogoCommand { get; }

    /// <summary>
    /// Play on the current item when its Show has audio that isn't playing; Restart only while a track plays, from any
    /// item (AUD-013, C4.1 decision 10). One command: the session goes to the song's first slide and plays from Trim
    /// Start. Off while the playing item has been removed from the Service.
    /// </summary>
    public IRelayCommand PlayAudioCommand { get; }

    /// <summary>Stops the playing track, from any item (AUD-013).</summary>
    public IRelayCommand StopAudioCommand { get; }

    /// <summary>Displays the slide while presenting (LIVE-004, LIVE-017), only selects it otherwise (DEC-021).</summary>
    public IRelayCommand<SlideRow> ClickSlideCommand { get; }

    /// <summary>The item's first displayable slide (LIVE-016); nothing for an item with none (LIVE-006).</summary>
    public IRelayCommand<ServiceItemRow> ClickItemCommand { get; }

    /// <summary>Right-click ▸ Edit… (LIVE-042, C3.4 decision 1): the app opens the Service editor at the item and the slide editor at the slide.</summary>
    public IRelayCommand<SlideRow> EditSlideCommand { get; }

    public event Action<Id<Service>, SlideRef, int>? EditSlideRequested;

    /// <summary>
    /// Right-click ▸ Skip, or Include on a Skipped slide (LIVE-043, C3.4 decision 3): the app changes the Service and saves
    /// it at once. Off for a Show with cued audio (SVC-025). Allowed while presenting (decision 6).
    /// </summary>
    public IRelayCommand<SlideRow> SetSkippedCommand { get; }

    /// <summary>The Service, the slide, and whether it is to be Skipped (true) or Included (false).</summary>
    public event Action<Id<Service>, SlideRef, bool>? SkipRequested;

    /// <summary>Catalog (C2.4 decision 2): the app opens the Catalog window. Allowed while presenting; a save updates the Output (LIVE-040).</summary>
    public IRelayCommand CatalogCommand { get; }

    public event Action? CatalogRequested;

    /// <summary>Templates (C3.1 decision 2): the app opens the Templates window. Allowed while presenting; a save updates the Output (TPL-003).</summary>
    public IRelayCommand TemplatesCommand { get; }

    public event Action? TemplatesRequested;

    /// <summary>Services (C2.5 decision 2): the app opens the Services window.</summary>
    public IRelayCommand ServicesCommand { get; }

    /// <summary>Edit Service: the app opens the editor for the Service chosen in the drop-down. Allowed while presenting (LIVE-040).</summary>
    public IRelayCommand EditServiceCommand { get; }

    public event Action? ServicesRequested;

    public event Action<Id<Service>>? EditServiceRequested;

    /// <summary>Settings (C2.6 decision 2): the app opens the Settings window. Allowed while presenting.</summary>
    public IRelayCommand SettingsCommand { get; }

    public event Action? SettingsRequested;

    /// <summary>📱 Remote (C8.1 decision 9): the app opens the Phone Remote window with the QR code.</summary>
    public IRelayCommand PhoneRemoteCommand { get; }

    public event Action? PhoneRemoteRequested;

    /// <summary>Help (HLP-001, C11.1): the app opens Help home in the default browser.</summary>
    public IRelayCommand HelpCommand { get; }

    public event Action? HelpRequested;

    /// <summary>The 📱 Remote button shows only while the phone remote runs (C8.1 decision 9).</summary>
    public bool IsRemoteOn => remote?.Status.State == RemoteRunState.Running;

    private void OnRemoteStatus() => OnPropertyChanged(nameof(IsRemoteOn));

    /// <summary>Check (C6.2 decision 6): opens the pre-service check panel, running the check, or closes it.</summary>
    public IRelayCommand CheckCommand { get; }

    /// <summary>The pre-service check panel below the Next preview (CHK-001..003).</summary>
    public CheckPanelViewModel Check { get; }

    /// <summary>Whether the check panel shows. Opening it runs the check (C6.2 decision 8) and closes the problems panel.</summary>
    public bool IsCheckOpen
    {
        get => isCheckOpen;
        set
        {
            if (value == isCheckOpen) return;
            if (value)
            {
                Check.Run();
                IsProblemsOpen = false;
            }
            SetProperty(ref isCheckOpen, value);
        }
    }

    /// <summary>Library problems (3) (LIB-009, C9.1 decision 6): opens the problems panel in the check panel's place, or closes it.</summary>
    public IRelayCommand ProblemsCommand { get; }

    /// <summary>The read-only list of Library files that aren't loaded, and the toolbar button's count.</summary>
    public LibraryProblemsViewModel Problems { get; }

    /// <summary>Whether the problems panel shows. Opening it closes the check panel: one panel at a time.</summary>
    public bool IsProblemsOpen
    {
        get => isProblemsOpen;
        set
        {
            if (value == isProblemsOpen) return;
            if (value) IsCheckOpen = false;
            SetProperty(ref isProblemsOpen, value);
        }
    }

    /// <summary>The Projectors button and its panel (PRJ-002, PRJ-004).</summary>
    public ProjectorsViewModel Projectors { get; }

    private void OnProjectors(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ProjectorsViewModel.Notices)) OnPropertyChanged(nameof(Notices));
    }

    /// <summary>The watcher saw problem files come or go: the list and count follow, and the panel closes with none left.</summary>
    private void OnProblemsChanged()
    {
        Problems.Refresh();
        if (!Problems.HasProblems) IsProblemsOpen = false;
    }

    /// <summary>The guard caught an exception (SAFE-006, C9.1 decision 7): a notice for 60 s, gone on the first tick after.</summary>
    private void ShowError()
    {
        var now = composition.Clock.Now;
        errorNoticeUntil = now + ErrorNoticeTime;
        errorNotice = string.Create(CultureInfo.InvariantCulture, $"Something went wrong and was written to the log at {now:HH:mm}. Presenting goes on.");
        OnPropertyChanged(nameof(Notices));
    }

    private static readonly TimeSpan ErrorNoticeTime = TimeSpan.FromSeconds(60);

    /// <summary>A check row with a Show but no slide (CHK-003): the app opens the Service Editor with that Show selected.</summary>
    public event Action<Id<Service>, Id<ServiceItem>>? EditItemRequested;

    public IReadOnlyList<ServiceChoice> Services
    {
        get => services;
        private set => SetProperty(ref services, value);
    }

    /// <summary>Opens the chosen Service (decision 5). Refused while presenting.</summary>
    public ServiceChoice? SelectedService
    {
        get => selectedService;
        set
        {
            if (value is null || value == selectedService)
                return;
            if (IsPresenting)
            {
                OnPropertyChanged(); // the drop-down goes back to the open Service
                return;
            }
            selectedService = value;
            OnPropertyChanged();
            composition.Open(value.Id);
        }
    }

    public bool CanChooseService => !IsPresenting;

    /// <summary>Under the lit Go Live button after its first press (MODE-006).</summary>
    public const string EndLiveLabel = "Click again to end Live";

    private static readonly TimeSpan EndLiveWindow = TimeSpan.FromSeconds(10);

    /// <summary>Live, and Go Live was pressed once less than 10 s ago: the label shows and the next press ends Live (MODE-006).</summary>
    public bool IsEndLiveArmed => IsLive && endLiveArmedUntil > composition.Clock.Now;

    private void GoLive()
    {
        if (IsRehearsing)
        {
            session?.SetMode(ServiceMode.Live, Operator);
            return;
        }
        if (IsLive && !IsEndLiveArmed)
        {
            endLiveArmedUntil = composition.Clock.Now + EndLiveWindow;
            NotifyEndLiveArmed();
            return;
        }
        StartOrStop(ServiceMode.Live, IsLive);
    }

    /// <summary>Raises the change only when the label shows or goes, so the once-a-second check is cheap.</summary>
    private void NotifyEndLiveArmed()
    {
        if (endLiveArmed == IsEndLiveArmed) return;
        endLiveArmed = !endLiveArmed;
        OnPropertyChanged(nameof(IsEndLiveArmed));
    }

    /// <summary>Closing the app (MODE-007): asks first while Live; true to go on closing.</summary>
    public bool ConfirmClose() => !IsLive || prompts.ConfirmCloseWhileLive();

    private void StartOrStop(ServiceMode mode, bool lit)
    {
        if (lit)
            session?.StopPresenting(Operator);
        else
            session?.StartPresenting(mode, Operator);
    }

    public IReadOnlyList<ServiceItemRow> Items
    {
        get => items;
        private set => SetProperty(ref items, value);
    }

    public bool IsPresenting => State?.IsPresenting == true;

    /// <summary>Presenting in Live Mode (MODE-005): the Go Live button lights up as the Mode indicator (G1a).</summary>
    public bool IsLive => IsPresenting && State?.Mode == ServiceMode.Live;

    /// <summary>Presenting in Rehearse Mode: the Rehearse button lights up.</summary>
    public bool IsRehearsing => IsPresenting && State?.Mode == ServiceMode.Rehearse;

    /// <summary>"Show 4 of 9 · Slide 2 of 6" while presenting.</summary>
    public string Position => State switch
    {
        null => "No Service",
        { IsPresenting: false } => "Not presenting",
        { CurrentRemoved: true } => "The current slide was removed",
        { ItemNumber: { } show, SlideNumber: { } slide } s => $"Show {show} of {s.ItemCount} · Slide {slide} of {s.SlideCount}",
        _ => "Nothing to show",
    };

    /// <summary>The active screen button (LIVE-013): at most one is on.</summary>
    public bool IsBlack => State?.Screen == ScreenState.Black;

    public bool IsClear => State?.Screen == ScreenState.Clear;

    public bool IsLogo => State?.Screen == ScreenState.Logo;

    /// <summary>A track plays: the indicator shows it, wherever the operator is (AUD-013).</summary>
    public bool IsAudioPlaying => audio.IsPlaying;

    /// <summary>"Amazing Grace  1:23 / 4:05" while playing; empty otherwise (the ♪ stays, grey).</summary>
    public string AudioText => audio is { IsPlaying: true } a
        ? $"{a.ShowTitle}  {Clock(a.Position)}{(a.Length is { } length ? " / " + Clock(length) : "")}"
        : "";

    /// <summary>The Play / Restart button shows while presenting when there is a song to go to.</summary>
    public bool ShowsPlayAudio => IsPresenting && AudioTarget is not null;

    public string PlayAudioLabel => !audio.IsPlaying && CurrentItemHasAudio ? "Play" : "Restart";

    /// <summary>
    /// The soonest delayed Action and its time left, beside the audio indicator (ACT-043, C5.2 decision 9): "Next slide
    /// in 5 s", "Go to Show 4. Welcome in 1:30". Empty when nothing waits. Counts down each second; no cancel (ACT-044).
    /// </summary>
    public string PendingText => pending.Count > 0
        ? $"{pending[0].Description} in {TimeLeft(pending[0].DueAt - composition.Clock.Now)}"
        : "";

    public bool HasPending => pending.Count > 0;

    /// <summary>The loop guard stopped the current item's Actions (ACT-040, C5.2 decision 8), until another item is current.</summary>
    public const string ActionsPausedNotice = "Automation paused for this Show: Actions changed slides too quickly";

    /// <summary>
    /// Output fallback (LIVE-002), Library unavailable, Service deleted, an audio file missing or the device changed,
    /// Actions paused for the current item, reopened after a crash (SAFE-005), drafts waiting (SAFE-004), an error caught
    /// and logged (SAFE-006), a projector with a problem (PRJ-002).
    /// </summary>
    public IReadOnlyList<string> Notices =>
        [.. new[] { errorNotice, reopenNotice, placementNotice, unavailableNotice, deletedNotice, audio.Notice, actionsPaused ? ActionsPausedNotice : null, draftsNotice }.OfType<string>(), .. Projectors.Notices];

    private bool CurrentItemHasAudio => State is { Current: { } current, CurrentRemoved: false } && Row(current.ItemId)?.HasAudio == true;

    /// <summary>The item Play / Restart goes to: the playing one, else the current one if its Show has audio.</summary>
    private Id<ServiceItem>? AudioTarget => audio.ItemId ?? (CurrentItemHasAudio ? State?.Current?.ItemId : null);

    private PresentationState? State => session?.State;

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(SelectedService)) EditServiceCommand.NotifyCanExecuteChanged();
    }

    /// <summary>A hotkey runs the same command as its button (LIVE-020).</summary>
    public void Press(Hotkey hotkey)
    {
        var command = hotkey switch
        {
            Hotkey.Next => NextCommand,
            Hotkey.Previous => PreviousCommand,
            Hotkey.Black => BlackCommand,
            Hotkey.Clear => ClearCommand,
            Hotkey.Logo => LogoCommand,
            _ => throw new ArgumentOutOfRangeException(nameof(hotkey)),
        };
        command.Execute(null);
    }

    private bool CanPlayAudio() => IsPresenting && AudioTarget is { } target && Row(target) is not null;

    private ServiceItemRow? Row(Id<ServiceItem> itemId) => Items.FirstOrDefault(i => i.ItemId == itemId);

    private static string Clock(TimeSpan time) => string.Create(CultureInfo.CurrentCulture, $"{(int)time.TotalMinutes}:{time.Seconds:00}");

    public void Dispose()
    {
        composition.SessionOpened -= Attach;
        composition.LibraryChanged -= OnLibraryChanged;
        composition.LibraryUnavailable -= OnLibraryUnavailable;
        composition.LibraryAvailable -= OnLibraryAvailable;
        composition.PlacementChanged -= OnPlacementChanged;
        composition.SecondTicked -= OnSecond;
        composition.LibraryProblemsChanged -= OnProblemsChanged;
        if (remote is not null)
            remote.StatusChanged -= OnRemoteStatus;
        if (errors is not null)
            errors.Caught -= ShowError;
        Check.OpenRequested -= OpenWarning;
        Projectors.PropertyChanged -= OnProjectors;
        Projectors.Dispose();
        Detach();
    }

    private void ClickSlide(SlideRow? slide)
    {
        if (slide is null || session is null)
            return;
        if (IsPresenting)
            session.GoToSlide(new SlideTarget(slide.SlideId, slide.Ref.ItemId), Operator);
        else
            session.Select(slide.Ref.ItemId, slide.SlideId, Operator);
    }

    private void ClickItem(ServiceItemRow? item)
    {
        if (item is null || session is null)
            return;
        if (IsPresenting)
            session.GoToItem(item.ItemId, Operator);
        else
            session.Select(item.ItemId, null, Operator);
    }

    private void Attach(PresentationSession opened)
    {
        Detach();
        session = opened;
        session.StateChanged += OnState;
        session.AudioChanged += OnAudio;
        session.PendingActionsChanged += OnPending;
        deletedNotice = null;
        reopenNotice = ReferenceEquals(opened, composition.Reopened) && !opened.State.IsPresenting
            ? $"ChurchSlides didn't close properly. \"{opened.State.Service.Name}\" is open at the slide that was showing. Press Rehearse or Go Live to carry on."
            : null; // until presenting starts or another Service is chosen (C9.1 decision 3)
        IsCheckOpen = false;
        Check.Clear();
        selectedService = Services.FirstOrDefault(s => s.Id == opened.State.Service.Id);
        OnPropertyChanged(nameof(SelectedService));
        OnPropertyChanged(nameof(Notices));
        OnState(opened.State);
        OnAudio(opened.Audio);
        OnPending(opened.PendingActions);
    }

    private void Detach()
    {
        if (session is not null)
        {
            session.StateChanged -= OnState;
            session.AudioChanged -= OnAudio;
            session.PendingActionsChanged -= OnPending;
        }
        session = null;
        shownSequence = null;
        wasPresenting = false;
    }

    private void OnState(PresentationState state)
    {
        if (!ReferenceEquals(state.Sequence, shownSequence))
        {
            shownSequence = state.Sequence;
            Items = [.. state.Sequence.Items.Select((item, n) =>
                new ServiceItemRow(n + 1, state.Service.Items.First(i => i.Id == item.ItemId), item, ThumbnailAsync))];
        }

        foreach (var item in Items)
        {
            item.IsCurrent = state.Current?.ItemId == item.ItemId && !state.CurrentRemoved;
            foreach (var slide in item.Slides)
            {
                slide.IsCurrent = slide.Ref == state.Current;
                slide.IsSelected = slide.Ref == state.Selected;
            }
        }

        OnPropertyChanged(nameof(IsPresenting));
        OnPropertyChanged(nameof(CanChooseService));
        OnPropertyChanged(nameof(IsLive));
        OnPropertyChanged(nameof(IsRehearsing));
        if (!IsLive) endLiveArmedUntil = null; // Live ended another way: starting again shows no label
        NotifyEndLiveArmed();
        OnPropertyChanged(nameof(Position));
        OnPropertyChanged(nameof(IsBlack));
        OnPropertyChanged(nameof(IsClear));
        OnPropertyChanged(nameof(IsLogo));
        if (actionsPaused != (state.ActionsPausedItemId is not null))
        {
            actionsPaused = !actionsPaused;
            OnPropertyChanged(nameof(Notices));
        }
        if (state.IsPresenting && reopenNotice is not null)
        {
            reopenNotice = null;
            OnPropertyChanged(nameof(Notices));
        }
        if (state.IsPresenting && !wasPresenting)
            dispatcher.BeginInvoke(DispatcherPriority.Background, CheckAfterStart);
        wasPresenting = state.IsPresenting;
        foreach (var command in new[] { CheckCommand, GoLiveCommand, RehearseCommand, PreviousCommand, NextCommand, PreviousItemCommand, NextItemCommand, BlackCommand, ClearCommand, LogoCommand })
            command.NotifyCanExecuteChanged();
        OnAudio(audio);
    }

    /// <summary>
    /// CHK-004, C6.2 decision 8: once presenting has started and the first slide is up, the check runs at Background
    /// priority and the panel opens only when warnings remain. Nothing waits for it (DEC-012).
    /// </summary>
    private void CheckAfterStart()
    {
        if (!IsPresenting) return;
        Check.Run();
        if (Check.Rows.Count > 0) IsCheckOpen = true;
    }

    /// <summary>
    /// A check row's click (CHK-003, decision 10): a slide opens as Edit… does; a Show, or a slide no longer in it, opens
    /// the Service Editor with the Show selected.
    /// </summary>
    internal void OpenWarning(CheckWarning warning)
    {
        if (session is not { } open || warning.ItemId is not { } itemId) return;
        var slides = open.State.Sequence.Items.FirstOrDefault(i => i.ItemId == itemId)?.Show?.Slides.Select(s => s.Id).ToList() ?? [];
        if (warning.SlideId is { } slideId && slides.IndexOf(slideId) is var index and >= 0)
            EditSlideRequested?.Invoke(open.State.Service.Id, new SlideRef(itemId, slideId), index);
        else
            EditItemRequested?.Invoke(open.State.Service.Id, itemId);
    }

    /// <summary>The indicator, its buttons, the header ♪ and the audio notice (AUD-013, C4.1 decision 10).</summary>
    private void OnAudio(AudioStatus status)
    {
        var noticeChanged = status.Notice != audio.Notice;
        audio = status;
        foreach (var item in Items)
            item.IsAudioPlaying = item.ItemId == status.ItemId;
        OnPropertyChanged(nameof(IsAudioPlaying));
        OnPropertyChanged(nameof(AudioText));
        OnPropertyChanged(nameof(ShowsPlayAudio));
        OnPropertyChanged(nameof(PlayAudioLabel));
        if (noticeChanged)
            OnPropertyChanged(nameof(Notices));
        PlayAudioCommand.NotifyCanExecuteChanged();
        StopAudioCommand.NotifyCanExecuteChanged();
    }

    private void OnPending(IReadOnlyList<PendingAction> actions)
    {
        pending = actions;
        OnPropertyChanged(nameof(HasPending));
        OnPropertyChanged(nameof(PendingText));
    }

    private void OnSecond()
    {
        if (pending.Count > 0) OnPropertyChanged(nameof(PendingText));
        if (errorNotice is not null && composition.Clock.Now >= errorNoticeUntil)
        {
            errorNotice = null;
            OnPropertyChanged(nameof(Notices));
        }
        NotifyEndLiveArmed();
        Projectors.Tick();
    }

    /// <summary>Whole seconds, rounded up so it never shows 0 while waiting: "5 s", "1:30", "1:00:00".</summary>
    internal static string TimeLeft(TimeSpan left)
    {
        var seconds = Math.Max(1, (long)Math.Ceiling(left.TotalSeconds));
        var time = TimeSpan.FromSeconds(seconds);
        return seconds switch
        {
            < 60 => $"{seconds} s",
            < 3600 => string.Create(CultureInfo.CurrentCulture, $"{time.Minutes}:{time.Seconds:00}"),
            _ => string.Create(CultureInfo.CurrentCulture, $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"),
        };
    }

    private async Task<ImageSource?> ThumbnailAsync(SlideRef slide)
    {
        try
        {
            return composition.ModelFor(slide) is { } model ? await composition.Thumbnails.GetAsync(model) : null;
        }
        catch (Exception e)
        {
            log.Error("Thumbnail failed", e);
            return null;
        }
    }

    /// <summary>Rows follow through the session's new sequence; here the drop-down and the notices (decision 11).</summary>
    private void OnLibraryChanged(LibraryChanges changes)
    {
        if (changes.Services.Count > 0)
            RefreshServices();
        if (session is { } open && composition.Loaded.FindService(open.State.Service.Id) is null)
            deletedNotice = $"\"{open.State.Service.Name}\" was deleted from the Library. It keeps presenting from memory.";
        OnPropertyChanged(nameof(Notices));
    }

    private void OnLibraryUnavailable()
    {
        unavailableNotice = "The Library folder can't be reached. Presenting goes on from memory.";
        OnPropertyChanged(nameof(Notices));
    }

    private void OnLibraryAvailable()
    {
        unavailableNotice = null;
        OnPropertyChanged(nameof(Notices));
    }

    private void OnPlacementChanged(OutputPlacement placement)
    {
        placementNotice = placement.Notice;
        OnPropertyChanged(nameof(Notices));
    }

    /// <summary>The Library's Services, newest first, plus the open one if it was deleted (it still presents).</summary>
    private void RefreshServices()
    {
        var list = composition.Loaded.Services.Select(Choice).ToList();
        if (session?.State.Service is { } open && list.All(c => c.Id != open.Id))
            list.Add(Choice(open));
        Services = list;
        selectedService = session is null ? null : list.FirstOrDefault(c => c.Id == session.State.Service.Id);
        OnPropertyChanged(nameof(SelectedService));
    }

    private static ServiceChoice Choice(Service service) =>
        new(service.Id, string.Create(CultureInfo.CurrentCulture, $"{service.Name} · {service.Date:ddd d MMM yyyy}"));
}
