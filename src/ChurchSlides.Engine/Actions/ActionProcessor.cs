using System.Collections.Immutable;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Time;
using Kind = ChurchSlides.Engine.PresentationEventKind;

namespace ChurchSlides.Engine.Actions;

/// <summary>What the <see cref="ActionProcessor"/> needs from its session.</summary>
internal interface IActionHost
{
    PresentationState State { get; }

    /// <summary>The session's own command API. Calls made through <see cref="Inline"/> run at once.</summary>
    ICommandApi Commands { get; }

    /// <summary>Runs one <see cref="Commands"/> call at once, inside the running command, instead of queuing it.</summary>
    void Inline(Action call);

    /// <summary>Runs after the running command finishes (the session's queue, ARCH 6.3).</summary>
    void Defer(Action run);

    /// <summary>Stops the item's Actions until the current item changes (ACT-040): a new state.</summary>
    void PauseItem(Id<ServiceItem> itemId);

    void PendingChanged();
}

/// <summary>
/// Runs Actions inside a <see cref="PresentationSession"/> (ARCH 6.3, C5.2 decisions 1-8), which calls it inside its
/// command queue. At each event it runs the Actions of the Service, the Service Item, the Show and the Slide, in that
/// order (ACT-006). Zero-delay commands that don't move run at once, inside the step; a move waits until the running
/// command has finished, and the rest of its Action waits with it. Delayed Actions wait on the clock until
/// <see cref="RunDue"/> (decision 4) and are cancelled per ACT-004. Missing targets do nothing (ACT-041), and a throwing
/// command goes to the error handler while the rest go on (SAFE-006).
/// </summary>
internal sealed class ActionProcessor(IActionHost host, IClock clock, Action<Exception> onError)
{
    private readonly List<Pending> _pending = []; // soonest first, in the order they were scheduled when due together
    private readonly LoopGuard _guard = new();
    private int _firing;
    private int _generation; // moves on when everything is cancelled, so deferred commands of the old run do nothing

    /// <summary>What cancels a delayed Action (ACT-004): the next slide change, the next item change, or only Stop presenting.</summary>
    private enum Scope { Slide, Item, Service }

    /// <summary>Owner is the item an Action belongs to, null for the Service's own Actions.</summary>
    private sealed record Pending(ImmutableArray<Command> Commands, Id<ServiceItem>? Owner, Scope Scope, DateTimeOffset DueAt, string Description);

    public IReadOnlyList<PendingAction> PendingActions { get; private set; } = [];

    public DateTimeOffset? NextDue => _pending.Count > 0 ? _pending[0].DueAt : null;

    /// <summary>Runs or schedules the Actions one event triggers (ACT-010..016).</summary>
    public void Fire(PresentationEvent e)
    {
        var state = host.State;
        if (!state.IsPresenting) return;

        // TimerExpired runs on the current slide (ACT-015), AudioEnded only while its item is current (decision 7).
        var (itemId, slideId) = e.Kind == Kind.TimerExpired ? (state.Current?.ItemId, state.Current?.SlideId) : (e.ItemId, e.SlideId);
        if (e.Kind == Kind.AudioEnded && itemId != state.Current?.ItemId) return;

        _firing++;
        try
        {
            Start(state.Service.Actions, ActionLevel.Service, null, e);
            if (itemId is not { } id || id == state.ActionsPausedItemId) return;

            if (state.Service.Items.FirstOrDefault(i => i.Id == id) is { } item) Start(item.Actions, ActionLevel.ServiceItem, id, e);
            if (state.Sequence.Items.FirstOrDefault(i => i.ItemId == id)?.Show is not { } show) return;

            Start(show.Actions, ActionLevel.Show, id, e);
            if (show.Slides.FirstOrDefault(s => s.Id == slideId) is { } slide) Start(slide.Actions, ActionLevel.Slide, id, e);
        }
        finally
        {
            _firing--;
        }
    }

    /// <summary>Runs the delayed Actions whose time has come, soonest first.</summary>
    public void RunDue()
    {
        while (_pending.Count > 0 && _pending[0].DueAt <= clock.Now)
        {
            var due = _pending[0];
            _pending.RemoveAt(0);
            Changed();
            RunCommands(due.Commands, due.Owner, 0, _generation);
        }
    }

    /// <summary>
    /// A move is about to leave the current slide (and item): cancels the delays it ends (ACT-004). Called before the
    /// move's first step, so delays that start during the move belong to where it lands (decision 5).
    /// </summary>
    public void Leaving(bool itemChanged) =>
        Cancel(p => p.Scope == Scope.Slide || (itemChanged && p.Scope == Scope.Item));

    /// <summary>Stop presenting: every delay, and every move still waiting on the queue (ACT-004).</summary>
    public void CancelAll()
    {
        _generation++;
        _guard.Clear();
        Cancel(_ => true);
    }

    /// <summary>Any operator command empties the loop guard's window (ACT-040).</summary>
    public void OperatorInput() => _guard.Clear();

    private void Start(ImmutableArray<TriggeredAction> actions, ActionLevel level, Id<ServiceItem>? owner, PresentationEvent e)
    {
        foreach (var action in actions)
        {
            if (action.Commands.IsEmpty || !ActionRules.IsAllowed(action.Trigger, level) || !Matches(action.Trigger, e)) continue;

            var commands = owner is { } item ? [.. action.Commands.Select(c => WithinItem(c, item))] : action.Commands;
            if (action.Delay <= TimeSpan.Zero)
            {
                RunCommands(commands, owner, 0, _generation);
                continue;
            }

            var scope = level == ActionLevel.Service ? Scope.Service
                : action.Trigger is ShowStarted or ShowEnded or AudioEnded ? Scope.Item
                : Scope.Slide;
            var pending = new Pending(commands, owner, scope, clock.Now + action.Delay, Describe(commands[0], host.State));
            _pending.Insert(_pending.FindLastIndex(p => p.DueAt <= pending.DueAt) + 1, pending);
            Changed();
        }
    }

    private void RunCommands(ImmutableArray<Command> commands, Id<ServiceItem>? owner, int from, int generation)
    {
        for (var n = from; n < commands.Length; n++)
        {
            if (generation != _generation || (owner is { } o && o == host.State.ActionsPausedItemId)) return;

            var command = commands[n];
            if (!IsMove(command))
            {
                Execute(command);
                continue;
            }

            if (_firing > 0)
            {
                var rest = n; // a move never starts inside a step (ARCH 6.3)
                host.Defer(() => RunCommands(commands, owner, rest, generation));
                return;
            }

            if (!Move(command)) return;
        }
    }

    /// <summary>Makes the move unless the guard trips (ACT-040, decision 8); then pauses the current item and returns false.</summary>
    private bool Move(Command command)
    {
        var now = clock.Now;
        if (_guard.IsFull(now))
        {
            if (host.State.Current is { } current)
            {
                Cancel(p => p.Owner == current.ItemId);
                host.PauseItem(current.ItemId);
            }

            return false;
        }

        var before = host.State.Current;
        Execute(command);
        if (host.State.Current != before) _guard.Count(now);
        return true;
    }

    private void Execute(Command command)
    {
        try
        {
            host.Inline(() => Call(host.Commands, command));
        }
        catch (Exception e)
        {
            onError(e);
        }
    }

    private void Cancel(Predicate<Pending> match)
    {
        if (_pending.RemoveAll(match) > 0) Changed();
    }

    private void Changed()
    {
        PendingActions = [.. _pending.Select(p => new PendingAction(p.Description, p.DueAt))];
        host.PendingChanged();
    }

    private static bool Matches(ActionTrigger trigger, PresentationEvent e) => trigger switch
    {
        ServiceStarted => e.Kind == Kind.ServiceStarted,
        ShowStarted => e.Kind == Kind.ShowStarted,
        ShowEnded => e.Kind == Kind.ShowEnded,
        SlideDisplayed => e.Kind == Kind.SlideDisplayed,
        SlideEnded => e.Kind == Kind.SlideEnded,
        AudioEnded => e.Kind == Kind.AudioEnded,
        TimerExpired t => e.Kind == Kind.TimerExpired && VariableNames.Comparer.Equals(t.TimerName, e.TimerName),
        _ => false,
    };

    /// <summary>"Within this Show" means the item the Action belongs to (decision 3).</summary>
    private static Command WithinItem(Command command, Id<ServiceItem> item) =>
        command is GoToSlide { Target.ItemId: null } go ? go with { Target = go.Target with { ItemId = item } } : command;

    private static bool IsMove(Command command) => command is NextSlide or PreviousSlide or NextItem or PreviousItem or GoToSlide or GoToItem;

    private static void Call(ICommandApi api, Command command)
    {
        const CommandOrigin automation = CommandOrigin.Automation;
        switch (command)
        {
            case NextSlide: api.Next(automation); break;
            case PreviousSlide: api.Previous(automation); break;
            case NextItem: api.NextItem(automation); break;
            case PreviousItem: api.PreviousItem(automation); break;
            case GoToSlide go: api.GoToSlide(go.Target, automation); break;
            case GoToItem go: api.GoToItem(go.ItemId, automation); break;
            case StartAudio: api.StartAudio(automation); break;
            case StopAudio: api.StopAudio(automation); break;
            case Clear: api.SetScreen(ScreenState.Clear, automation); break;
            case Black: api.SetScreen(ScreenState.Black, automation); break;
            case Logo: api.SetScreen(ScreenState.Logo, automation); break;
            case Normal: api.SetScreen(ScreenState.Normal, automation); break;
            case StartTimer timer: api.StartTimer(timer.TimerName, automation); break;
            case StopTimer timer: api.StopTimer(timer.TimerName, automation); break;
        }
    }

    /// <summary>"Next slide", "Go to Show 4. Welcome", "Go to slide 2. Chorus", "Start Timer ServiceStart" (decision 9).</summary>
    private static string Describe(Command command, PresentationState state)
    {
        var name = ActionText.Name(command);
        switch (command)
        {
            case GoToItem go when IndexOf(state, go.ItemId) is var n and >= 0:
                return $"{name} {n + 1}. {ItemTitle(state, n)}";
            case GoToSlide go when (go.Target.ItemId ?? state.Current?.ItemId) is { } itemId
                                   && state.Sequence.Items.FirstOrDefault(i => i.ItemId == itemId)?.Show is { } show
                                   && SlideIndex(show, go.Target.SlideId) is var s and >= 0:
                return $"{name} {s + 1}. " + (show.Slides[s].Label is { Length: > 0 } label ? label : $"Slide {s + 1}");
            case StartTimer timer:
                return $"{name} {timer.TimerName}";
            case StopTimer timer:
                return $"{name} {timer.TimerName}";
            default:
                return name;
        }
    }

    private static int IndexOf(PresentationState state, Id<ServiceItem> itemId)
    {
        for (var n = 0; n < state.Sequence.Items.Length; n++)
        {
            if (state.Sequence.Items[n].ItemId == itemId) return n;
        }

        return -1;
    }

    private static int SlideIndex(Show show, Id<Slide> slideId)
    {
        for (var n = 0; n < show.Slides.Length; n++)
        {
            if (show.Slides[n].Id == slideId) return n;
        }

        return -1;
    }

    private static string ItemTitle(PresentationState state, int n) => state.Sequence.Items[n].Show?.Title ?? state.Service.Items[n] switch
    {
        PlaceholderItem p => p.Placeholder.Label,
        ScriptureItem s => s.Scripture.Reference,
        _ => "",
    };
}
