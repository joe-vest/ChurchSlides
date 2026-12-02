using System.Collections.Immutable;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Engine.Timers;

/// <summary>A Timer's state (TMR-003).</summary>
public enum TimerState { Stopped, Running, Expired }

/// <summary>What a Timer shows now: its text (TMR-009) and whether it takes the warning color (TMR-006).</summary>
public sealed record TimerDisplay(string Text, bool IsWarning, TimerState State);

/// <summary>
/// What every Timer of the Service shows at one moment, by name ignoring case. Immutable. A new set doesn't re-render
/// slides: surfaces redraw only the Timer slots (TMR-010).
/// </summary>
public sealed class TimerValues
{
    private readonly ImmutableDictionary<string, TimerDisplay> _displays;

    public TimerValues(IEnumerable<KeyValuePair<string, TimerDisplay>> displays)
    {
        var builder = ImmutableDictionary.CreateBuilder<string, TimerDisplay>(VariableNames.Comparer);
        foreach (var (name, display) in displays) builder[name] = display;
        _displays = builder.ToImmutable();
    }

    /// <summary>The named Timer's display, or null when the Service doesn't define it.</summary>
    public TimerDisplay? Find(string name) => _displays.GetValueOrDefault(name);

    public bool SameAs(TimerValues other) =>
        _displays.Count == other._displays.Count && _displays.All(d => other.Find(d.Key) == d.Value);
}
