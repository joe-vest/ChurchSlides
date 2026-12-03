using System.Collections.Immutable;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.Domain.Editing;

/// <summary>One row of Settings ▸ Timers (C5.1c decision 3). <see cref="UsedIn"/> lists the Catalog Shows whose slides show it.</summary>
public sealed record TimerRow(CountdownTimer Timer, ImmutableArray<Id<Show>> UsedIn)
{
    public string Name => Timer.Name;

    public bool IsUsed => !UsedIn.IsEmpty;
}

/// <summary>The outcome of adding a Timer. When refused, <see cref="Settings"/> is the unchanged input.</summary>
public sealed record TimerEditResult(LibrarySettings Settings, string? RefusedReason = null)
{
    public bool Succeeded => RefusedReason is null;
}

/// <summary>
/// The Library's Timers (TMR-001, C5.1c). Names match ignoring case and can't be changed after adding (C5.1c decision 5).
/// Every change returns new settings, or the same instance when nothing changes.
/// </summary>
public static class TimerListEditing
{
    public const string BadNameReason = "Timer names can only use letters, digits and underscores, with no spaces.";

    private static readonly TimeSpan DefaultDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeOnly DefaultTarget = new(10, 0);

    public static string DuplicateReason(string name) => $"There is already a Timer called \"{name}\".";

    /// <summary>The Library's Timers A–Z, each with the Shows that use it, in the order given.</summary>
    public static ImmutableArray<TimerRow> Rows(LibrarySettings settings, IEnumerable<Show> shows)
    {
        var showNames = shows.Select(s => (s.Id, Names: ServiceTokens.NamesIn(s, NameOf).ToHashSet(VariableNames.Comparer))).ToList();
        return
        [
            .. settings.Timers
                .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(t => new TimerRow(t, [.. showNames.Where(s => s.Names.Contains(t.Name)).Select(s => s.Id)])),
        ];
    }

    /// <summary>The Timer names one slide shows, one per name ignoring case.</summary>
    public static IEnumerable<string> NamesOn(Slide slide) => slide.TextBoxes
        .SelectMany(b => ServiceTokens.NamesIn(b.Content, NameOf))
        .Distinct(VariableNames.Comparer);

    public static CountdownTimer? Find(LibrarySettings settings, string name) =>
        settings.Timers.FirstOrDefault(t => VariableNames.Comparer.Equals(t.Name, name));

    /// <summary>A new Timer: a 5:00 countdown that holds at zero, turns red at 1:00 and starts when displayed (TMR-006, TMR-013).</summary>
    public static CountdownTimer NewTimer(string name) => new()
    {
        Name = name,
        Type = TimerType.CountdownDuration,
        Duration = DefaultDuration,
        EndBehavior = TimerEndBehavior.HoldAtZero,
        WarningThresholdSeconds = 60,
        WarningColorHex = "#FF0000",
        AutoStartOnDisplay = true,
    };

    public static TimerEditResult Add(LibrarySettings settings, string name)
    {
        name = name.Trim();
        if (!VariableNames.IsValid(name)) return new(settings, BadNameReason);
        if (Find(settings, name) is { } other) return new(settings, DuplicateReason(other.Name));
        return new(settings with { Timers = settings.Timers.Add(NewTimer(name)) });
    }

    /// <summary>Removes a Timer, used or not (C5.1c decision 4: the window asks first). The same instance when not defined.</summary>
    public static LibrarySettings Remove(LibrarySettings settings, string name) =>
        Find(settings, name) is { } timer ? settings with { Timers = settings.Timers.Remove(timer) } : settings;

    /// <summary>Changes the type. The other type's value is kept, and the new type gets a default if it never had one.</summary>
    public static LibrarySettings SetType(LibrarySettings settings, string name, TimerType type) => Change(settings, name, t => t with
    {
        Type = type,
        Duration = type == TimerType.CountdownDuration ? t.Duration ?? DefaultDuration : t.Duration,
        TargetClockTime = type == TimerType.CountdownToClockTime ? t.TargetClockTime ?? DefaultTarget : t.TargetClockTime,
    });

    public static LibrarySettings SetTarget(LibrarySettings settings, string name, TimeOnly target) =>
        Change(settings, name, t => t with { TargetClockTime = target });

    public static LibrarySettings SetDuration(LibrarySettings settings, string name, TimeSpan duration) =>
        Change(settings, name, t => t with { Duration = duration });

    public static LibrarySettings SetEndBehavior(LibrarySettings settings, string name, TimerEndBehavior behavior) =>
        Change(settings, name, t => t with { EndBehavior = behavior });

    /// <summary>The one warning threshold and color; a null color means no color change (TMR-006).</summary>
    public static LibrarySettings SetWarning(LibrarySettings settings, string name, int thresholdSeconds, string? colorHex) =>
        Change(settings, name, t => t with { WarningThresholdSeconds = Math.Max(0, thresholdSeconds), WarningColorHex = colorHex });

    public static LibrarySettings SetAutoStart(LibrarySettings settings, string name, bool autoStart) =>
        Change(settings, name, t => t with { AutoStartOnDisplay = autoStart });

    private static LibrarySettings Change(LibrarySettings settings, string name, Func<CountdownTimer, CountdownTimer> change)
    {
        if (Find(settings, name) is not { } timer) return settings;
        var changed = change(timer);
        return changed == timer ? settings : settings with { Timers = settings.Timers.Replace(timer, changed) };
    }

    private static string? NameOf(Token token) => (token as TimerToken)?.Name;
}
