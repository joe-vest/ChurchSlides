using System.Collections.Immutable;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.Domain.Editing;

/// <summary>
/// One row of a Service's Timers tab (C5.1 decision 9). <see cref="Timer"/> is null for a name the slides use that the
/// Service doesn't define. <see cref="UsedIn"/> lists the items whose slides use it, in Service order.
/// </summary>
public sealed record TimerRow(string Name, CountdownTimer? Timer, ImmutableArray<Id<ServiceItem>> UsedIn)
{
    public bool IsDefined => Timer is not null;

    public bool IsUsed => !UsedIn.IsEmpty;
}

/// <summary>The outcome of adding a Timer. When refused, <see cref="Service"/> is the unchanged input.</summary>
public sealed record TimerEditResult(Service Service, string? RefusedReason = null)
{
    public bool Succeeded => RefusedReason is null;
}

/// <summary>
/// The Timers a Service defines (TMR-001). Names match ignoring case and can't be changed after adding. Every change
/// returns a new Service, or the same instance when nothing changes.
/// </summary>
public static class ServiceTimers
{
    public const string BadNameReason = "Timer names can only use letters, digits and underscores, with no spaces.";

    private static readonly TimeSpan DefaultDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeOnly DefaultTarget = new(10, 0);

    public static string DuplicateReason(string name) => $"There is already a Timer called \"{name}\".";

    /// <summary>The Service's Timers in its order, then the names slides use that it doesn't define, in order of first use.</summary>
    public static ImmutableArray<TimerRow> Rows(Service service, Func<Id<Show>, Show?> findShow)
    {
        var (names, used) = ServiceTokens.Usage(service, findShow, NameOf);
        ImmutableArray<Id<ServiceItem>> UsedIn(string name) => used.TryGetValue(name, out var items) ? [.. items] : [];

        return
        [
            .. service.Timers.Select(t => new TimerRow(t.Name, t, UsedIn(t.Name))),
            .. names.Where(n => Find(service, n) is null).Select(n => new TimerRow(n, null, UsedIn(n))),
        ];
    }

    /// <summary>The Timer names one slide shows, one per name ignoring case.</summary>
    public static IEnumerable<string> NamesOn(Slide slide) => slide.TextBoxes
        .SelectMany(b => ServiceTokens.NamesIn(b.Content, NameOf))
        .Distinct(VariableNames.Comparer);

    public static CountdownTimer? Find(Service service, string name) =>
        service.Timers.FirstOrDefault(t => VariableNames.Comparer.Equals(t.Name, name));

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

    public static TimerEditResult Add(Service service, string name)
    {
        name = name.Trim();
        if (!VariableNames.IsValid(name)) return new(service, BadNameReason);
        if (Find(service, name) is { } other) return new(service, DuplicateReason(other.Name));
        return new(service with { Timers = service.Timers.Add(NewTimer(name)) });
    }

    /// <summary>Defines a name the slides use; the same instance when it is defined already or isn't a valid name.</summary>
    public static Service Define(Service service, string name) => Add(service, name).Service;

    /// <summary>Removes a Timer no slide uses; the same instance when it is used or not defined.</summary>
    public static Service Remove(Service service, string name, Func<Id<Show>, Show?> findShow)
    {
        if (Find(service, name) is not { } timer) return service;
        return ServiceTokens.Usage(service, findShow, NameOf).UsedIn.ContainsKey(name)
            ? service
            : service with { Timers = service.Timers.Remove(timer) };
    }

    /// <summary>Changes the type. The other type's value is kept, and the new type gets a default if it never had one.</summary>
    public static Service SetType(Service service, string name, TimerType type) => Change(service, name, t => t with
    {
        Type = type,
        Duration = type == TimerType.CountdownDuration ? t.Duration ?? DefaultDuration : t.Duration,
        TargetClockTime = type == TimerType.CountdownToClockTime ? t.TargetClockTime ?? DefaultTarget : t.TargetClockTime,
    });

    public static Service SetTarget(Service service, string name, TimeOnly target) =>
        Change(service, name, t => t with { TargetClockTime = target });

    public static Service SetDuration(Service service, string name, TimeSpan duration) =>
        Change(service, name, t => t with { Duration = duration });

    public static Service SetEndBehavior(Service service, string name, TimerEndBehavior behavior) =>
        Change(service, name, t => t with { EndBehavior = behavior });

    /// <summary>The one warning threshold and color; a null color means no color change (TMR-006).</summary>
    public static Service SetWarning(Service service, string name, int thresholdSeconds, string? colorHex) =>
        Change(service, name, t => t with { WarningThresholdSeconds = Math.Max(0, thresholdSeconds), WarningColorHex = colorHex });

    public static Service SetAutoStart(Service service, string name, bool autoStart) =>
        Change(service, name, t => t with { AutoStartOnDisplay = autoStart });

    private static Service Change(Service service, string name, Func<CountdownTimer, CountdownTimer> change)
    {
        if (Find(service, name) is not { } timer) return service;
        var changed = change(timer);
        return changed == timer ? service : service with { Timers = service.Timers.Replace(timer, changed) };
    }

    private static string? NameOf(Token token) => (token as TimerToken)?.Name;
}
