using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Editing;

/// <summary>
/// One Action in the Actions tab (C5.2 decision 10): When (with the Timer for Timer expired), Wait in seconds, and
/// Then, its ordered commands. A wait that isn't seconds turns the field red, stays as typed and changes nothing.
/// </summary>
public sealed class ActionRowViewModel : ObservableObject
{
    private readonly ActionListViewModel list;
    private IReadOnlyList<CommandRowViewModel> commands = [];
    private IReadOnlyList<string> timerNames = [];
    private string? badDelay;
    private TriggeredAction? shown;

    internal ActionRowViewModel(ActionListViewModel list, int index)
    {
        this.list = list;
        Index = index;
    }

    public int Index { get; }

    public int Number => Index + 1;

    internal TriggeredAction Action => list.Current[Index];

    internal ActionListViewModel List => list;

    public IReadOnlyList<EditorChoice<ActionTrigger>> Triggers => list.TriggerChoices;

    /// <summary>When. Picking another kind keeps the wait and the commands; Timer expired gets the first Timer.</summary>
    public EditorChoice<ActionTrigger>? Trigger
    {
        get => Triggers.FirstOrDefault(c => ActionRules.SameKind(c.Value, Action.Trigger));
        set
        {
            if (value is null || ActionRules.SameKind(value.Value, Action.Trigger)) return;
            var trigger = value.Value is TimerExpired timer ? timer with { TimerName = list.FirstTimer } : value.Value;
            Apply(ActionEditing.SetTrigger(list.Current, Index, trigger));
        }
    }

    /// <summary>Timer expired: the Timer picker shows (TMR-012).</summary>
    public bool IsTimerTrigger => Action.Trigger is TimerExpired;

    /// <summary>The Library's Timers, and this trigger's own name when the Library has no such Timer.</summary>
    public IReadOnlyList<string> TimerNames
    {
        get => timerNames;
        private set => SetProperty(ref timerNames, value);
    }

    public string? TimerName
    {
        get => (Action.Trigger as TimerExpired)?.TimerName;
        set
        {
            if (value is not null) Apply(ActionEditing.SetTimerName(list.Current, Index, value));
        }
    }

    /// <summary>Wait, in seconds: <c>8</c>, <c>2.5</c>; 0 is at once (decision 4).</summary>
    public string DelayText
    {
        get => badDelay ?? ActionEditing.FormatDelay(Action.Delay);
        set
        {
            var delay = ActionEditing.ParseDelay(value);
            badDelay = delay is null ? value ?? "" : null;
            if (delay is { } d) Apply(ActionEditing.SetDelay(list.Current, Index, d));
            OnPropertyChanged(nameof(DelayText)); // a good entry shows in its usual form, even when nothing changed
            OnPropertyChanged(nameof(IsDelayBad));
            OnPropertyChanged(nameof(DelayToolTip));
        }
    }

    public bool IsDelayBad => badDelay is not null;

    /// <summary>What to type, on the red field.</summary>
    public string? DelayToolTip => IsDelayBad ? ActionEditing.BadDelayReason : null;

    /// <summary>Then: the commands in the order they run.</summary>
    public IReadOnlyList<CommandRowViewModel> Commands
    {
        get => commands;
        private set => SetProperty(ref commands, value);
    }

    public bool CanMoveUp => Index > 0;

    public bool CanMoveDown => Index < list.Current.Length - 1;

    /// <summary>Add command: Next slide at the end.</summary>
    public void AddCommand() => Apply(ActionEditing.AddCommand(list.Current, Index, new NextSlide()));

    public void Remove() => Apply(ActionEditing.Remove(list.Current, Index));

    public void MoveUp() => Apply(ActionEditing.Move(list.Current, Index, Index - 1));

    public void MoveDown() => Apply(ActionEditing.Move(list.Current, Index, Index + 1));

    internal void Apply(ImmutableArray<TriggeredAction> changed) => list.Apply(changed);

    internal void Update()
    {
        var action = Action;
        if (!ReferenceEquals(action, shown)) badDelay = null; // another Action here now (moved, removed, undone)
        shown = action;
        var names = list.Targets.TimerNames;
        TimerNames = action.Trigger is TimerExpired { TimerName: var name } && !names.Contains(name) ? [.. names, name] : names;
        if (commands.Count != action.Commands.Length) Commands = [.. action.Commands.Select((_, i) => new CommandRowViewModel(this, i))];
        foreach (var command in commands) command.Update();
        foreach (var property in new[]
                 {
                     nameof(Trigger), nameof(IsTimerTrigger), nameof(TimerName), nameof(DelayText), nameof(IsDelayBad), nameof(DelayToolTip), nameof(CanMoveUp), nameof(CanMoveDown),
                 })
        {
            OnPropertyChanged(property);
        }
    }
}
