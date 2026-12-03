using System.Collections.Immutable;
using System.Globalization;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Editing;

/// <summary>
/// The Action editor's rules (C5.2b, decisions 10-12): one list of Actions at one level, changed one step at a time.
/// Every change returns a new list, or the same instance when nothing changes (an index out of range, the same value).
/// </summary>
public static class ActionEditing
{
    /// <summary>The longest wait an Action may have: a day.</summary>
    public static readonly TimeSpan MaxDelay = TimeSpan.FromDays(1);

    /// <summary>What Auto-advance… asks first (decision 12).</summary>
    public const double DefaultAutoAdvanceSeconds = 8;

    public const string BadDelayReason = "Type the wait in seconds, for example 8 or 2.5 (0 for at once).";

    public const string BadAutoAdvanceReason = "Type the wait in seconds, more than 0, for example 8 or 2.5.";

    /// <summary>
    /// A new Action (decision 10): the first trigger allowed at the level and one command, Next slide. A Timer trigger
    /// gets <paramref name="timerName"/>.
    /// </summary>
    public static ImmutableArray<TriggeredAction> Add(ImmutableArray<TriggeredAction> actions, ActionLevel level, string timerName = "") =>
        actions.Add(new TriggeredAction { Trigger = Named(ActionRules.TriggersFor(level)[0], timerName), Commands = [new NextSlide()] });

    public static ImmutableArray<TriggeredAction> Remove(ImmutableArray<TriggeredAction> actions, int index) =>
        InRange(actions, index) ? actions.RemoveAt(index) : actions;

    /// <summary>Moves an Action within the list: the run order within a level (ACT-006).</summary>
    public static ImmutableArray<TriggeredAction> Move(ImmutableArray<TriggeredAction> actions, int from, int to) => MoveIn(actions, from, to);

    /// <summary>
    /// Changes the trigger, keeping the wait and the commands. A trigger of the same kind (and Timer name) changes
    /// nothing. The caller offers only <see cref="ActionRules.TriggersFor"/>; others are refused by Storage.
    /// </summary>
    public static ImmutableArray<TriggeredAction> SetTrigger(ImmutableArray<TriggeredAction> actions, int index, ActionTrigger trigger) =>
        Change(actions, index, a => a with { Trigger = trigger });

    /// <summary>The Timer of a Timer expired trigger; other triggers have none and stay as they are.</summary>
    public static ImmutableArray<TriggeredAction> SetTimerName(ImmutableArray<TriggeredAction> actions, int index, string name) =>
        Change(actions, index, a => a.Trigger is TimerExpired timer ? a with { Trigger = timer with { TimerName = name } } : a);

    /// <summary>The wait before the commands run (ACT-004); 0 is at once. Outside 0 … <see cref="MaxDelay"/> changes nothing.</summary>
    public static ImmutableArray<TriggeredAction> SetDelay(ImmutableArray<TriggeredAction> actions, int index, TimeSpan delay) =>
        IsValidDelay(delay) ? Change(actions, index, a => a with { Delay = delay }) : actions;

    /// <summary>Adds a command at the end of an Action's commands.</summary>
    public static ImmutableArray<TriggeredAction> AddCommand(ImmutableArray<TriggeredAction> actions, int index, Command command) =>
        Change(actions, index, a => a with { Commands = a.Commands.Add(command) });

    public static ImmutableArray<TriggeredAction> RemoveCommand(ImmutableArray<TriggeredAction> actions, int index, int command) =>
        Change(actions, index, a => InRange(a.Commands, command) ? a with { Commands = a.Commands.RemoveAt(command) } : a);

    /// <summary>Moves a command within its Action: commands run in list order (ACT-001).</summary>
    public static ImmutableArray<TriggeredAction> MoveCommand(ImmutableArray<TriggeredAction> actions, int index, int from, int to) =>
        Change(actions, index, a => a with { Commands = MoveIn(a.Commands, from, to) });

    /// <summary>Replaces one command: another kind, or the same kind with another target or Timer.</summary>
    public static ImmutableArray<TriggeredAction> SetCommand(ImmutableArray<TriggeredAction> actions, int index, int command, Command value) =>
        Change(actions, index, a => InRange(a.Commands, command) ? a with { Commands = a.Commands.SetItem(command, value) } : a);

    // ---- Auto-advance (decision 12) ----

    /// <summary>The Action the shortcut makes: Slide displayed, a wait, Next slide.</summary>
    public static bool IsAutoAdvance(TriggeredAction action) =>
        action is { Trigger: SlideDisplayed, Commands: [NextSlide] } && action.Delay > TimeSpan.Zero;

    /// <summary>The slide's auto-advance wait in seconds, or null when it has none.</summary>
    public static double? AutoAdvanceSeconds(Slide slide) =>
        slide.Actions.FirstOrDefault(IsAutoAdvance) is { } action ? action.Delay.TotalSeconds : null;

    /// <summary>The slide has Actions other than its auto-advance: marked "⚡" in the slide list.</summary>
    public static bool HasOtherActions(Slide slide) => slide.Actions.Any(a => !IsAutoAdvance(a));

    /// <summary>
    /// Auto-advance…: adds Slide displayed, wait <paramref name="seconds"/>, Next slide, or changes the wait of the one
    /// the slide already has. A wait that isn't above 0 or is over <see cref="MaxDelay"/> changes nothing.
    /// </summary>
    public static Slide AutoAdvance(Slide slide, double seconds)
    {
        if (!(seconds > 0 && seconds <= MaxDelay.TotalSeconds)) return slide; // NaN too
        var delay = TimeSpan.FromSeconds(seconds);

        var index = slide.Actions.ToList().FindIndex(IsAutoAdvance);
        var actions = index >= 0
            ? SetDelay(slide.Actions, index, delay)
            : slide.Actions.Add(new TriggeredAction { Trigger = new SlideDisplayed(), Delay = delay, Commands = [new NextSlide()] });
        return actions == slide.Actions ? slide : slide with { Actions = actions };
    }

    /// <summary>No auto-advance: removes the shortcut's Action, leaving the others.</summary>
    public static Slide RemoveAutoAdvance(Slide slide) =>
        slide.Actions.Any(IsAutoAdvance) ? slide with { Actions = [.. slide.Actions.Where(a => !IsAutoAdvance(a))] } : slide;

    // ---- Waits typed in seconds (decision 4) ----

    /// <summary>A wait typed in seconds: <c>8</c>, <c>2.5</c>, <c>0</c>, with an optional trailing "s". Null when it isn't one.</summary>
    public static TimeSpan? ParseDelay(string? text)
    {
        var trimmed = (text ?? "").Trim();
        if (trimmed.EndsWith('s')) trimmed = trimmed[..^1].TrimEnd();
        if (!double.TryParse(trimmed, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds)
            && !double.TryParse(trimmed, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, out seconds))
            return null;
        if (seconds > MaxDelay.TotalSeconds) return null;
        var delay = TimeSpan.FromMilliseconds(Math.Round(seconds * 1000));
        return IsValidDelay(delay) ? delay : null;
    }

    /// <summary>A wait as the field shows it: <c>8</c>, <c>2.5</c>.</summary>
    public static string FormatDelay(TimeSpan delay) => delay.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);

    private static bool IsValidDelay(TimeSpan delay) => delay >= TimeSpan.Zero && delay <= MaxDelay;

    private static ActionTrigger Named(ActionTrigger trigger, string timerName) =>
        trigger is TimerExpired timer ? timer with { TimerName = timerName } : trigger;

    private static ImmutableArray<TriggeredAction> Change(ImmutableArray<TriggeredAction> actions, int index, Func<TriggeredAction, TriggeredAction> change)
    {
        if (!InRange(actions, index)) return actions;
        var before = actions[index];
        var after = change(before);
        return SameAction(before, after) ? actions : actions.SetItem(index, after);
    }

    /// <summary>Records compare arrays by reference, so the commands are compared item by item.</summary>
    private static bool SameAction(TriggeredAction a, TriggeredAction b) =>
        a.Trigger == b.Trigger && a.Delay == b.Delay && a.Commands.SequenceEqual(b.Commands);

    private static ImmutableArray<T> MoveIn<T>(ImmutableArray<T> list, int from, int to)
    {
        if (!InRange(list, from) || !InRange(list, to) || from == to) return list;
        var item = list[from];
        return list.RemoveAt(from).Insert(to, item);
    }

    private static bool InRange<T>(ImmutableArray<T> list, int index) => index >= 0 && index < list.Length;
}
