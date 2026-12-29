namespace ChurchSlides.Engine;

/// <summary>
/// Decides which projectors are blank (PRJ-003, PRJ-004; C11.5 decisions 15 to 18): all of them while Black is on, and any
/// with a Blank of its own, which stays when Black goes off. Follows the session as <see cref="OutputDriver"/> does, so the
/// button, the keys, the phone and an Action all work the same. It never waits for a projector (PRJ-005). Use on the UI thread.
/// </summary>
public sealed class ProjectorDriver
{
    private readonly List<Entry> _entries = [];
    private PresentationSession? _session;

    private sealed class Entry(IProjector projector)
    {
        public IProjector Projector => projector;

        /// <summary>The state at the last <see cref="Update"/>; null when it wasn't known.</summary>
        public ProjectorState? Known { get; set; }

        public bool HasOwnBlank { get; set; }
    }

    /// <summary>Black is on, so every projector is blanked.</summary>
    public bool IsBlack { get; private set; }

    /// <summary>A projector's state, its own Blank or <see cref="IsBlack"/> may have changed.</summary>
    public event Action? Changed;

    /// <summary>Follows this session instead of the last one. With none, a blank that Black caused ends (decision 17).</summary>
    public void Follow(PresentationSession? session)
    {
        if (_session is not null)
            _session.StateChanged -= OnState;
        _session = session;
        if (session is not null)
            session.StateChanged += OnState;
        SetBlack(session is not null && ShowsBlack(session.State));
    }

    /// <summary>
    /// The projectors connected now, after one came, went or changed its state. Call it before one that goes is closed, so
    /// it isn't left dark by Black.
    /// </summary>
    public void Update(IReadOnlyCollection<IProjector> connected)
    {
        foreach (var gone in _entries.Where(e => !connected.Contains(e.Projector)).ToList())
        {
            _entries.Remove(gone);
            if (IsBlack)
                gone.Projector.SetBlank(gone.HasOwnBlank);
        }
        foreach (var added in connected.Where(p => Find(p) is null).ToList())
        {
            _entries.Add(new Entry(added));
            if (IsBlack)
                added.SetBlank(true);
        }
        foreach (var entry in _entries)
            Observe(entry);
        Changed?.Invoke();
    }

    /// <summary>Blanked by its own button, by its own remote, or already at the start (decision 17); not by Black.</summary>
    public bool HasOwnBlank(IProjector projector) => Find(projector)?.HasOwnBlank == true;

    /// <summary>The projector's own Blank (PRJ-004). Does nothing while Black is on (decision 15).</summary>
    public void SetOwnBlank(IProjector projector, bool blank)
    {
        if (IsBlack || Find(projector) is not { } entry)
            return;
        entry.HasOwnBlank = blank;
        projector.SetBlank(blank);
        Changed?.Invoke();
    }

    /// <summary>Turns it on or off (PRJ-002). Turned on while Black is on, it warms up into a blank (decision 18).</summary>
    public void SetPower(IProjector projector, bool on)
    {
        projector.SetPower(on);
        if (on && IsBlack)
            projector.SetBlank(true);
    }

    private void OnState(PresentationState state) => SetBlack(ShowsBlack(state));

    private static bool ShowsBlack(PresentationState state) => state.IsPresenting && state.Screen == ScreenState.Black;

    private void SetBlack(bool black)
    {
        if (black == IsBlack)
            return;
        IsBlack = black;
        foreach (var entry in _entries)
            entry.Projector.SetBlank(black || entry.HasOwnBlank);
        Changed?.Invoke();
    }

    private void Observe(Entry entry)
    {
        var isChanging = entry.Projector.IsBlankChanging; // before the state: a change that ends in between is seen next time
        var known = entry.Projector.Status.Known;
        var wasOn = IsOn(entry.Known);
        entry.Known = known;
        if (known is null)
            return;
        if (!IsOn(known))
            entry.HasOwnBlank = false; // decision 18
        else if (!IsBlack && !isChanging)
            entry.HasOwnBlank = known == ProjectorState.Blank; // also what its own remote did (decision 6)
        else if (IsBlack && !wasOn && known == ProjectorState.On)
            entry.Projector.SetBlank(true); // it came on by itself: a blank for a projector that is off was dropped
    }

    private static bool IsOn(ProjectorState? state) => state is ProjectorState.On or ProjectorState.Blank;

    private Entry? Find(IProjector projector) => _entries.Find(e => e.Projector == projector);
}
