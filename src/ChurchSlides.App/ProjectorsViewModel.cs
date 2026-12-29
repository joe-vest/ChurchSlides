using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;

namespace ChurchSlides.App;

/// <summary>
/// The Projectors button on Home and the panel under it, a row per projector (PRJ-002, PRJ-004; C11.5 decisions 11 to 14).
/// Nothing shows with no projector set up.
/// </summary>
public sealed class ProjectorsViewModel : ObservableObject, IDisposable
{
    private readonly ProjectorControl control;
    private readonly ProjectorDriver driver;
    private readonly IClock clock;
    private IReadOnlyList<ConnectedProjector> shown = [];
    private IReadOnlyList<ProjectorRow> rows = [];
    private IReadOnlyList<string> notices = [];
    private bool isOpen;

    public ProjectorsViewModel(ProjectorControl control, ProjectorDriver driver, IClock clock)
    {
        this.control = control;
        this.driver = driver;
        this.clock = clock;
        ToggleCommand = new RelayCommand(() => IsOpen = !IsOpen);
        driver.Changed += Refresh;
        Refresh();
    }

    /// <summary>Opens the panel, or closes it.</summary>
    public IRelayCommand ToggleCommand { get; }

    public IReadOnlyList<ProjectorRow> Rows
    {
        get => rows;
        private set => SetProperty(ref rows, value);
    }

    public bool HasProjectors => Rows.Count > 0;

    public bool IsOpen
    {
        get => isOpen;
        set => SetProperty(ref isOpen, value);
    }

    /// <summary>The button's tooltip: the signs in words, a line per projector.</summary>
    public string Tip => string.Join(Environment.NewLine, Rows.Select(r => $"{r.Name}: {r.StateText}"));

    /// <summary>A line for each projector with a problem, for the status bar (decision 14).</summary>
    public IReadOnlyList<string> Notices => notices;

    /// <summary>Each second: "Click again to turn off" goes after its time.</summary>
    public void Tick()
    {
        foreach (var row in Rows)
            row.Tick();
    }

    public void Dispose() => driver.Changed -= Refresh;

    private void Refresh()
    {
        if (!shown.SequenceEqual(control.Connected))
        {
            shown = control.Connected;
            Rows = [.. shown.Select(p => new ProjectorRow(p, driver, clock))];
            OnPropertyChanged(nameof(HasProjectors));
            if (!HasProjectors) IsOpen = false;
        }
        foreach (var row in Rows)
            row.Refresh();
        OnPropertyChanged(nameof(Tip));

        List<string> now = [.. shown.Where(p => p.Projector.Status.Problem is not null).Select(p => $"{p.Name} projector: {p.Projector.Status.Problem}")];
        if (now.SequenceEqual(notices))
            return;
        notices = now;
        OnPropertyChanged(nameof(Notices));
    }
}

/// <summary>One projector in the panel.</summary>
public sealed class ProjectorRow : ObservableObject
{
    public const string ConfirmOffLabel = "Click again to turn off";

    /// <summary>As long as "Click again to end Live" (MODE-006).</summary>
    private static readonly TimeSpan ConfirmOffWindow = TimeSpan.FromSeconds(10);

    private readonly IProjector projector;
    private readonly ProjectorDriver driver;
    private readonly IClock clock;
    private ProjectorStatus status = ProjectorStatus.Connecting;
    private DateTimeOffset? offArmedUntil;

    internal ProjectorRow(ConnectedProjector connected, ProjectorDriver driver, IClock clock)
    {
        projector = connected.Projector;
        Name = connected.Name;
        this.driver = driver;
        this.clock = clock;
        PowerCommand = new RelayCommand(PressPower, () => status.Known is ProjectorState.Off || IsOn);
        BlankCommand = new RelayCommand(() => driver.SetOwnBlank(projector, !HasOwnBlank), () => IsOn && !driver.IsBlack);
    }

    public string Name { get; }

    public ProjectorState State => status.State;

    public string StateText => Describe(status);

    /// <summary>The sign on the button: a shape of its own for each state, so it doesn't depend on color (decision 11).</summary>
    public string Sign => State switch
    {
        ProjectorState.Connecting => "…",
        ProjectorState.Off => "○",
        ProjectorState.WarmingUp => "▲",
        ProjectorState.On => "●",
        ProjectorState.Blank => "■",
        ProjectorState.CoolingDown => "▼",
        _ => "⚠",
    };

    /// <summary>Turn on, or Turn off with a second click (PRJ-002, decision 13). Gray while the power changes or the projector doesn't answer.</summary>
    public IRelayCommand PowerCommand { get; }

    public string PowerLabel => IsOffArmed ? ConfirmOffLabel : IsOn || State == ProjectorState.CoolingDown ? "Turn off" : "Turn on";

    /// <summary>The projector's own Blank (PRJ-004). Gray unless it is on, and while Black is on (decisions 12 and 15).</summary>
    public IRelayCommand BlankCommand { get; }

    public string BlankLabel => HasOwnBlank ? "Show picture" : "Blank";

    /// <summary>Why Blank is gray.</summary>
    public string? BlankTip => !IsOn ? "Only while the projector is on" : driver.IsBlack ? "Black is on, so the projector is blank. Click Black to show the picture again." : null;

    private bool IsOn => status.Known is ProjectorState.On or ProjectorState.Blank;

    private bool HasOwnBlank => driver.HasOwnBlank(projector);

    private bool IsOffArmed => IsOn && offArmedUntil > clock.Now;

    internal static string Describe(ProjectorStatus status) => status.State switch
    {
        ProjectorState.Connecting => "Connecting…",
        ProjectorState.Off => "Off",
        ProjectorState.WarmingUp => "Warming up…",
        ProjectorState.On => "On",
        ProjectorState.Blank => "Blank",
        ProjectorState.CoolingDown => "Cooling down…",
        _ => $"Problem: {status.Problem}",
    };

    internal void Refresh()
    {
        status = projector.Status;
        if (!IsOn) offArmedUntil = null;
        OnPropertyChanged(string.Empty);
        PowerCommand.NotifyCanExecuteChanged();
        BlankCommand.NotifyCanExecuteChanged();
    }

    internal void Tick()
    {
        if (offArmedUntil is null || IsOffArmed)
            return;
        offArmedUntil = null;
        OnPropertyChanged(nameof(PowerLabel));
    }

    private void PressPower()
    {
        if (IsOn && !IsOffArmed)
        {
            offArmedUntil = clock.Now + ConfirmOffWindow;
            OnPropertyChanged(nameof(PowerLabel));
            return;
        }
        offArmedUntil = null;
        driver.SetPower(projector, !IsOn);
        OnPropertyChanged(nameof(PowerLabel));
    }
}
