using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine.Actions;
using ChurchSlides.Engine.Audio;
using ChurchSlides.Engine.Timers;
using Kind = ChurchSlides.Engine.PresentationEventKind;

namespace ChurchSlides.Engine;

/// <summary>
/// The one <see cref="ICommandApi"/> implementation, for one open Service (ARCH 6.1, 6.2). Not thread-safe: call it
/// from one thread (the UI thread). Events are raised synchronously on that thread in the fixed ACT-005 order:
/// ItemChanged (item change only) → SlideEnded → ShowEnded (item change only) → <see cref="StateChanged"/> →
/// ShowStarted (item change only) → SlideDisplayed. A command issued by a listener is queued and runs after the
/// current command finishes (ARCH 6.3). A throwing listener goes to <c>onListenerError</c> and the move goes on (SAFE-006).
/// With an <see cref="IAudioPlayer"/>, the session also owns the audio rules (ARCH 6.5): an operator change of item fades
/// audio out before ItemChanged (DEC-020, AUD-022), and Cues reported by the poller move slides as Automation (AUD-006, AUD-017).
/// The session also owns the Timers (ARCH 6.4): displaying a slide starts them (TMR-013), and <see cref="TickTimers"/>,
/// called each whole second, updates their values without a new state (TMR-010).
/// The session runs Actions too (ARCH 6.3): each step's zero-delay Actions finish inside the step, moves they make wait
/// for the running command, and delayed ones wait for <see cref="RunDueActions"/>.
/// </summary>
public sealed class PresentationSession : ICommandApi, IActionHost
{
    private readonly Func<Id<Show>, Show?> _findShow;
    private readonly Func<IEnumerable<CountdownTimer>> _libraryTimers;
    private readonly Action<Exception> _onListenerError;
    private readonly AudioController? _audio;
    private readonly TimerService _timers;
    private readonly ActionProcessor _actions;
    private readonly Queue<Action> _queue = new();
    private AudioStatus _lastAudio = AudioStatus.None;
    private bool _running;
    private bool _inline;

    // The last sequence that held the current slide: its order gives a removed slide's old neighbours (LIVE-041).
    private ServiceSequence _anchor;

    /// <param name="findShow">Looks up catalog Shows; null means missing (SVC-026).</param>
    /// <param name="libraryTimers">The Library's Timers (TMR-001), read again on each <see cref="Refresh"/>.</param>
    /// <param name="onListenerError">Receives exceptions thrown by listeners (the App logs them).</param>
    /// <param name="clock">The time the Timers and delayed Actions count by.</param>
    /// <param name="audio">Plays Show audio; null means no audio (AUD-020).</param>
    public PresentationSession(
        Service service,
        Func<Id<Show>, Show?> findShow,
        Func<IEnumerable<CountdownTimer>> libraryTimers,
        Action<Exception> onListenerError,
        IClock clock,
        IAudioPlayer? audio = null)
    {
        _findShow = findShow;
        _libraryTimers = libraryTimers;
        _onListenerError = onListenerError;
        _audio = audio is null ? null : new AudioController(audio);
        _anchor = ServiceSequence.Build(service, findShow);
        State = new PresentationState { Service = service, Sequence = _anchor };
        _timers = new TimerService(clock, libraryTimers());
        Timers = _timers.Values();
        _actions = new ActionProcessor(this, clock, onListenerError);
    }

    public PresentationState State { get; private set; }

    /// <summary>Every new state (ACT-005 step 4). The Output, Preview and lists render from it.</summary>
    public event Action<PresentationState>? StateChanged;

    /// <summary>Every step of a move. Audio and Actions hook in here.</summary>
    public event Action<PresentationEvent>? EventRaised;

    /// <summary>The audio indicator's status (AUD-013): start, stop, end, position reports and notices.</summary>
    public event Action<AudioStatus>? AudioChanged;

    public AudioStatus Audio => _audio?.Status ?? AudioStatus.None;

    /// <summary>The file time of the playing track's next Cue, or null. Safe to read from the poller's thread.</summary>
    public TimeSpan? NextCueAt => _audio?.NextCueAt;

    /// <summary>What every Timer shows. Updated while presenting; not part of <see cref="State"/> (TMR-010).</summary>
    public TimerValues Timers { get; private set; }

    /// <summary>Some Timer's text, warning or state changed.</summary>
    public event Action<TimerValues>? TimersChanged;

    /// <summary>The delayed Actions waiting, soonest first (ACT-043). Not part of <see cref="State"/>.</summary>
    public IReadOnlyList<PendingAction> PendingActions => _actions.PendingActions;

    /// <summary>A delayed Action was scheduled, ran or was cancelled.</summary>
    public event Action<IReadOnlyList<PendingAction>>? PendingActionsChanged;

    /// <summary>When the soonest delayed Action is due, or null. The App wakes then and calls <see cref="RunDueActions"/>.</summary>
    public DateTimeOffset? NextActionDue => _actions.NextDue;

    private ServiceSequence Sequence => State.Sequence;

    /// <summary>
    /// Rebuilds the sequence after the Service or a Show changed and re-anchors by (item, slide). A current slide that
    /// is still there stays, with no events (LIVE-040). One that is gone stays current, marked removed (LIVE-041).
    /// A removed selection is cleared. The Library's Timers are read again (C5.1c decision 8): a Settings save comes here too.
    /// </summary>
    public void Refresh(Service service) => Run(() =>
    {
        var sequence = ServiceSequence.Build(service, _findShow);
        SetState(State with
        {
            Service = service,
            Sequence = sequence,
            Selected = State.Selected is { } s && sequence.Contains(s) ? s : null,
            CurrentRemoved = State.Current is { } c && !sequence.Contains(c),
        });
        _timers.Reconcile(_libraryTimers());
        NotifyTimers();
    });

    public void Next(CommandOrigin origin) => Run(origin, () => MoveTo(State.NextSlide, origin));

    public void Previous(CommandOrigin origin) => Run(origin, () => MoveTo(State.PreviousSlide, origin));

    public void NextItem(CommandOrigin origin) => Run(origin, () => MoveTo(
        State.NextItemId is { } item ? Sequence.FirstDisplayableOf(item) : null,
        origin));

    public void PreviousItem(CommandOrigin origin) => Run(origin, () => MoveTo(
        State.Current is { } c ? ItemStep(Sequence, c.ItemId, -1) : null,
        origin));

    public void GoToSlide(SlideTarget target, CommandOrigin origin) => Run(origin, () =>
    {
        if ((target.ItemId ?? State.Current?.ItemId) is not { } item) return;
        var slide = new SlideRef(item, target.SlideId);
        if (Sequence.Contains(slide)) MoveTo(slide, origin);
    });

    public void GoToItem(Id<ServiceItem> itemId, CommandOrigin origin) =>
        Run(origin, () => MoveTo(Sequence.FirstDisplayableOf(itemId), origin));

    public void ToggleScreen(ScreenState screen, CommandOrigin origin) =>
        Run(origin, () => Screen(State.Screen == screen ? ScreenState.Normal : screen));

    public void SetScreen(ScreenState screen, CommandOrigin origin) => Run(origin, () => Screen(screen));

    public void Select(Id<ServiceItem> itemId, Id<Slide>? slideId, CommandOrigin origin) => Run(() =>
    {
        if (State.IsPresenting) return;
        var slide = slideId is { } id ? new SlideRef(itemId, id) : Sequence.FirstDisplayableOf(itemId);
        if (slide is { } s && Sequence.Contains(s) && s != State.Selected) SetState(State with { Selected = s });
    });

    public void StartPresenting(ServiceMode mode, CommandOrigin origin) => Run(origin, () =>
    {
        if (State.IsPresenting) return;
        var start = State.Selected ?? Sequence.FirstDisplayable();

        ResetTimers(); // TMR-017
        SetState(State with { IsPresenting = true, Mode = mode, Selected = null, Current = start, Screen = ScreenState.Normal });
        Raise(Kind.ServiceStarted, null, null, origin); // after the first state, so its Actions can act (C5.2 decision 6)
        if (start is { } s) Entered(s, itemChanged: true, origin);
    });

    /// <summary>
    /// Switches the Mode while presenting (MODE-002): only the Mode changes, and the new state says so. The Output, the
    /// current slide, Timers, audio and Actions carry on. Does nothing when not presenting. Not on <see cref="ICommandApi"/>:
    /// the remote shows the Mode read-only (MODE-004).
    /// </summary>
    public void SetMode(ServiceMode mode, CommandOrigin origin) => Run(origin, () =>
    {
        if (!State.IsPresenting || State.Mode == mode) return;
        SetState(State with { Mode = mode });
    });

    public void StopPresenting(CommandOrigin origin) => Run(origin, () =>
    {
        if (!State.IsPresenting) return;
        _actions.CancelAll(); // ACT-004
        StopAudioNow();
        ResetTimers(); // TMR-017
        SetState(State with
        {
            IsPresenting = false,
            Mode = null,
            Selected = State.CurrentRemoved ? null : State.Current,
            Current = null,
            CurrentRemoved = false,
            Screen = ScreenState.Normal,
            ActionsPausedItemId = null,
        });
        Raise(Kind.PresentingStopped, null, null, origin);
    });

    public void StartAudio(CommandOrigin origin) => Run(origin, () =>
    {
        if (_audio is null || !State.IsPresenting || State.CurrentRemoved || State.Current is not { } current) return;
        if (AudioItem(current.ItemId) is not { } item || Sequence.FirstDisplayableOf(current.ItemId) != current) return; // AUD-021
        if (_audio.PlayingShow == item.Show!.Id) return; // AUD-016

        _audio.Play(current.ItemId, item.Show);
        NotifyAudio();
    });

    public void StopAudio(CommandOrigin origin) => Run(origin, StopAudioNow);

    public void RestartAudio(CommandOrigin origin) => Run(origin, () =>
    {
        if (_audio is null || !State.IsPresenting) return;
        var currentWithAudio = State.CurrentRemoved || State.Current is not { } c ? null : AudioItem(c.ItemId)?.ItemId;
        if ((_audio.PlayingItem ?? currentWithAudio ?? _audio.LastItem) is not { } itemId) return;
        if (AudioItem(itemId) is not { } item || Sequence.FirstDisplayableOf(itemId) is not { } first) return;

        MoveTo(first, origin);
        _audio.Play(itemId, item.Show!);
        NotifyAudio();
    });

    /// <summary>
    /// The poller saw the position reach the next Cue, or its once-a-second tick (C4.1 decision 5). Cues move slides only
    /// while their item is current (AUD-017); a Cue to a slide that is gone does nothing.
    /// </summary>
    public void ReportAudioPosition() => Run(() =>
    {
        if (_audio is null) return;
        if (_audio.CrossCues() is { } slideId && _audio.PlayingItem is { } itemId && State.Current?.ItemId == itemId)
        {
            var slide = new SlideRef(itemId, slideId);
            if (Sequence.Contains(slide)) MoveTo(slide, CommandOrigin.Automation);
        }

        NotifyAudio();
    });

    /// <summary>The player ended (reported on this thread by the App). Reaching the end raises AudioEnded (ACT-016).</summary>
    public void ReportAudioEnded(AudioEndReason reason) => Run(() =>
    {
        if (_audio is null) return;
        if (_audio.Ended(reason) is { } itemId) Raise(Kind.AudioEnded, itemId, null, CommandOrigin.Automation);
        NotifyAudio();
    });

    public void StartTimer(string name, CommandOrigin origin) => Run(origin, () =>
    {
        if (!State.IsPresenting) return;
        _timers.Start(name);
        NotifyTimers();
    });

    public void StopTimer(string name, CommandOrigin origin) => Run(origin, () =>
    {
        if (!State.IsPresenting) return;
        _timers.Stop(name);
        NotifyTimers();
    });

    /// <summary>
    /// The App's tick on each whole second (TMR-011). Updates the values and raises TimerExpired for each Timer that
    /// reached zero (TMR-007). Nothing while not presenting.
    /// </summary>
    public void TickTimers() => Run(() =>
    {
        if (!State.IsPresenting) return;
        var expired = _timers.Tick();
        NotifyTimers();
        foreach (var name in expired)
            Raise(new PresentationEvent(Kind.TimerExpired, null, null, CommandOrigin.Automation) { TimerName = name });
    });

    /// <summary>The App's wake at <see cref="NextActionDue"/>: runs the delayed Actions whose time has come (C5.2 decision 4).</summary>
    public void RunDueActions() => Run(() =>
    {
        if (State.IsPresenting) _actions.RunDue();
    });

    private void ResetTimers()
    {
        _timers.Reset();
        NotifyTimers();
    }

    /// <summary>Starts the Stopped Timers a slide shows, whatever the screen state (TMR-013, C5.1 decision 6).</summary>
    private void DisplayTimers(SlideRef slide)
    {
        var show = Sequence.Items.FirstOrDefault(i => i.ItemId == slide.ItemId)?.Show;
        if (show?.Slides.FirstOrDefault(s => s.Id == slide.SlideId) is not { } found) return;
        foreach (var name in TimerListEditing.NamesOn(found)) _timers.Display(name);
        NotifyTimers();
    }

    /// <summary>Raises <see cref="TimersChanged"/> if some value differs from the last ones raised.</summary>
    private void NotifyTimers()
    {
        var values = _timers.Values();
        if (values.SameAs(Timers)) return;
        Timers = values;
        Notify(TimersChanged, values);
    }

    private void StopAudioNow()
    {
        _audio?.FadeOut(); // AUD-022
        NotifyAudio();
    }

    /// <summary>An item whose Show has an Audio Track, or null.</summary>
    private SequenceItem? AudioItem(Id<ServiceItem> itemId) =>
        Sequence.Items.FirstOrDefault(i => i.ItemId == itemId && i.Show?.Audio is not null);

    /// <summary>Raises <see cref="AudioChanged"/> if the status differs from the last one raised.</summary>
    private void NotifyAudio()
    {
        if (_audio is null || _audio.Status is var status && status == _lastAudio) return;
        _lastAudio = status;
        Notify(AudioChanged, status);
    }

    /// <summary>A command from the API. Operator input empties the loop guard's window (ACT-040).</summary>
    private void Run(CommandOrigin origin, Action command) => Run(() =>
    {
        if (origin == CommandOrigin.Operator) _actions.OperatorInput();
        command();
    });

    private void Run(Action command)
    {
        if (_inline)
        {
            _inline = false; // a listener's command inside this one is queued again
            command();
            return;
        }

        _queue.Enqueue(command);
        if (_running) return; // queued behind the command that is running (ARCH 6.3)

        _running = true;
        try
        {
            while (_queue.TryDequeue(out var next)) next();
        }
        finally
        {
            _running = false;
            _queue.Clear();
        }
    }

    private void MoveTo(SlideRef? target, CommandOrigin origin)
    {
        if (!State.IsPresenting || target is not { } to || to == State.Current) return;

        var from = State.Current;
        var itemChanged = from?.ItemId != to.ItemId;
        _actions.Leaving(itemChanged); // before the steps: delays they start belong to where the move lands (ACT-004)
        if (from is { } f)
        {
            if (itemChanged && origin == CommandOrigin.Operator) StopAudioNow(); // ACT-005 step 1, DEC-020
            if (itemChanged) Raise(Kind.ItemChanged, to.ItemId, to.SlideId, origin);
            Raise(Kind.SlideEnded, f.ItemId, f.SlideId, origin);
            if (itemChanged) Raise(Kind.ShowEnded, f.ItemId, null, origin);
        }

        SetState(State with
        {
            Current = to,
            CurrentRemoved = false,
            ActionsPausedItemId = itemChanged ? null : State.ActionsPausedItemId, // ACT-040
        });
        if (itemChanged && to.ItemId == _audio?.PlayingItem) _audio.CrossCues(); // Cues passed while away aren't replayed (AUD-017)
        Entered(to, itemChanged, origin);
    }

    private void Entered(SlideRef slide, bool itemChanged, CommandOrigin origin)
    {
        DisplayTimers(slide);
        if (itemChanged) Raise(Kind.ShowStarted, slide.ItemId, null, origin);
        Raise(Kind.SlideDisplayed, slide.ItemId, slide.SlideId, origin);
    }

    private void Screen(ScreenState screen)
    {
        if (State.IsPresenting && State.Screen != screen) SetState(State with { Screen = screen });
    }

    /// <summary>Stores the state with its look-ahead filled in, then raises <see cref="StateChanged"/>.</summary>
    private void SetState(PresentationState state)
    {
        if (!state.CurrentRemoved) _anchor = state.Sequence;
        var seq = state.Sequence;
        var (next, nextItem) = !state.IsPresenting ? (null, null)
            : state.Current is { } c ? (Step(seq, c, +1), ItemStep(seq, c.ItemId, +1))
            : (seq.FirstDisplayable(), seq.FirstDisplayable());
        State = state with
        {
            PreviousSlide = state is { IsPresenting: true, Current: { } from } ? Step(seq, from, -1) : null,
            NextSlide = next,
            NextItemId = nextItem?.ItemId,
        };
        Notify(StateChanged, State);
    }

    /// <summary>
    /// The nearest displayable slide in a direction. From a removed slide: the first slide that followed it in the
    /// old order and is still there, or the nearest displayable beyond that (LIVE-041).
    /// </summary>
    private SlideRef? Step(ServiceSequence seq, SlideRef from, int step)
    {
        SlideRef? Beyond(SlideRef s) => step > 0 ? seq.NextDisplayable(s) : seq.PreviousDisplayable(s);

        if (seq.Contains(from)) return Beyond(from);

        var old = _anchor.All;
        var at = old.IndexOf(from);
        for (var n = at + step; at >= 0 && n >= 0 && n < old.Length; n += step)
        {
            if (seq.Find(old[n]) is { } survivor) return survivor.IsDisplayable ? old[n] : Beyond(old[n]);
        }

        return null;
    }

    /// <summary>
    /// The first displayable slide of the nearest item in a direction that has one. From a removed item: the first
    /// item that followed it in the old order and is still there, or beyond that (LIVE-041).
    /// </summary>
    private SlideRef? ItemStep(ServiceSequence seq, Id<ServiceItem> from, int step)
    {
        SlideRef? Beyond(Id<ServiceItem> item) =>
            step > 0 ? seq.NextItemWithDisplayable(item) : seq.PreviousItemWithDisplayable(item);

        if (IndexOf(seq, from) >= 0) return Beyond(from);

        var at = IndexOf(_anchor, from);
        for (var n = at + step; at >= 0 && n >= 0 && n < _anchor.Items.Length; n += step)
        {
            var item = _anchor.Items[n].ItemId;
            if (IndexOf(seq, item) >= 0) return seq.FirstDisplayableOf(item) ?? Beyond(item);
        }

        return null;
    }

    private static int IndexOf(ServiceSequence seq, Id<ServiceItem> item)
    {
        for (var n = 0; n < seq.Items.Length; n++)
        {
            if (seq.Items[n].ItemId == item) return n;
        }

        return -1;
    }

    private void Raise(PresentationEventKind kind, Id<ServiceItem>? item, Id<Slide>? slide, CommandOrigin origin) =>
        Raise(new PresentationEvent(kind, item, slide, origin));

    /// <summary>Tells the listeners, then runs the step's Actions (ACT-005).</summary>
    private void Raise(PresentationEvent e)
    {
        Notify(EventRaised, e);
        _actions.Fire(e);
    }

    PresentationState IActionHost.State => State;

    ICommandApi IActionHost.Commands => this;

    void IActionHost.Inline(Action call)
    {
        _inline = true;
        try
        {
            call();
        }
        finally
        {
            _inline = false;
        }
    }

    void IActionHost.Defer(Action run) => _queue.Enqueue(run);

    void IActionHost.PauseItem(Id<ServiceItem> itemId)
    {
        if (State.ActionsPausedItemId != itemId) SetState(State with { ActionsPausedItemId = itemId });
    }

    void IActionHost.PendingChanged() => Notify(PendingActionsChanged, _actions.PendingActions);

    private void Notify<T>(Action<T>? handlers, T value)
    {
        if (handlers is null) return;
        foreach (var handler in handlers.GetInvocationList().Cast<Action<T>>())
        {
            try
            {
                handler(value);
            }
            catch (Exception e)
            {
                _onListenerError(e);
            }
        }
    }
}
