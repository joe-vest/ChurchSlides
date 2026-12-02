using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;

namespace ChurchSlides.App.Services;

/// <summary>A warning color on offer in the Timers tab; a null <see cref="Hex"/> is "No color change" (TMR-006).</summary>
public sealed record WarningColorChoice(string Label, string? Hex)
{
    public override string ToString() => Label;
}

/// <summary>
/// A row of the Service editor's Timers tab (C5.1 decisions 9, 10): a Timer the Service defines, or a name the slides use
/// that it doesn't (with Define). Each setter is one change to the Service, made through the tab. A typed time that
/// doesn't parse turns its field red, stays as typed and changes nothing. The row stays the same object while its name
/// stays in the same place, so the focus survives a commit.
/// </summary>
public sealed class ServiceTimerRow : ObservableObject
{
    public static readonly IReadOnlyList<WarningColorChoice> StandardColors =
    [
        new("Red", "#FF0000"),
        new("Orange", "#FF8C00"),
        new("Yellow", "#FFD700"),
        new("No color change", null),
    ];

    private readonly Action<Func<Service, Service>> apply;
    private TimerRow row;
    private string usedIn;
    private string? badTarget;
    private string? badDuration;
    private string? badWarning;

    internal ServiceTimerRow(TimerRow row, string usedIn, Action<Func<Service, Service>> apply)
    {
        this.row = row;
        this.usedIn = usedIn;
        this.apply = apply;
    }

    public string Name => row.Name;

    public bool IsDefined => row.IsDefined;

    /// <summary>Used by a slide but not defined: the "not defined" mark and Define.</summary>
    public bool IsNotDefined => !row.IsDefined;

    /// <summary>Remove is offered only on a defined Timer no slide uses (decision 9).</summary>
    public bool CanRemove => row.IsDefined && !row.IsUsed;

    /// <summary>The titles of the items whose slides show it, or "Not used by any slide".</summary>
    public string UsedIn
    {
        get => usedIn;
        private set => SetProperty(ref usedIn, value);
    }

    public bool IsClock
    {
        get => row.Timer?.Type == TimerType.CountdownToClockTime;
        set
        {
            if (value) Set(s => ServiceTimers.SetType(s, Name, TimerType.CountdownToClockTime));
        }
    }

    public bool IsDuration
    {
        get => row.Timer?.Type == TimerType.CountdownDuration;
        set
        {
            if (value) Set(s => ServiceTimers.SetType(s, Name, TimerType.CountdownDuration));
        }
    }

    /// <summary>The clock time to count to: <c>10:30 AM</c>; typed as <c>10:30</c>, <c>10:30 AM</c> or <c>22:00</c> (decision 10).</summary>
    public string TargetText
    {
        get => badTarget ?? (row.Timer?.TargetClockTime is { } t ? t.ToString("h:mm tt", CultureInfo.InvariantCulture) : "");
        set => Typed(value, TimerFormat.ParseClockTime(value), ref badTarget, nameof(TargetText), nameof(IsTargetBad),
            target => s => ServiceTimers.SetTarget(s, Name, target));
    }

    public bool IsTargetBad => badTarget is not null;

    /// <summary>The duration: <c>5:00</c>; typed as <c>5:00</c>, <c>1:30:00</c> or a number of minutes (decision 10).</summary>
    public string DurationText
    {
        get => badDuration ?? (row.Timer?.Duration is { } d ? Clock((int)d.TotalSeconds) : "");
        set => Typed(value, TimerFormat.ParseDuration(value), ref badDuration, nameof(DurationText), nameof(IsDurationBad),
            duration => s => ServiceTimers.SetDuration(s, Name, duration));
    }

    public bool IsDurationBad => badDuration is not null;

    public bool HoldsAtZero
    {
        get => row.Timer?.EndBehavior == TimerEndBehavior.HoldAtZero;
        set
        {
            if (value) Set(s => ServiceTimers.SetEndBehavior(s, Name, TimerEndBehavior.HoldAtZero));
        }
    }

    public bool ContinuesNegative
    {
        get => row.Timer?.EndBehavior == TimerEndBehavior.ContinueNegative;
        set
        {
            if (value) Set(s => ServiceTimers.SetEndBehavior(s, Name, TimerEndBehavior.ContinueNegative));
        }
    }

    /// <summary>The warning threshold: <c>1:00</c>; typed as <c>1:00</c> or a number of seconds (decision 10).</summary>
    public string WarningText
    {
        get => badWarning ?? (row.Timer is { } t ? Clock(t.WarningThresholdSeconds) : "");
        set => Typed(value, TimerFormat.ParseSeconds(value), ref badWarning, nameof(WarningText), nameof(IsWarningBad),
            seconds => s => ServiceTimers.SetWarning(s, Name, seconds, row.Timer?.WarningColorHex));
    }

    public bool IsWarningBad => badWarning is not null;

    /// <summary>The standard colors, plus the Timer's own when it is another (from a file).</summary>
    public IReadOnlyList<WarningColorChoice> WarningColors =>
        row.Timer?.WarningColorHex is { } hex && !StandardColors.Any(c => SameColor(c.Hex, hex)) ? [.. StandardColors, new WarningColorChoice(hex, hex)] : StandardColors;

    public WarningColorChoice? WarningColor
    {
        get => row.Timer is null ? null : WarningColors.First(c => SameColor(c.Hex, row.Timer.WarningColorHex));
        set
        {
            if (value is not null && row.Timer is { } t) Set(s => ServiceTimers.SetWarning(s, Name, t.WarningThresholdSeconds, value.Hex));
        }
    }

    /// <summary>Start when displayed (TMR-013).</summary>
    public bool AutoStart
    {
        get => row.Timer?.AutoStartOnDisplay == true;
        set => Set(s => ServiceTimers.SetAutoStart(s, Name, value));
    }

    /// <summary>Until Actions (C5.2), display is the only way to start a Timer (decision 5).</summary>
    public bool CannotStart => row.IsDefined && !AutoStart;

    internal void Update(TimerRow updated, string updatedUsedIn)
    {
        row = updated;
        UsedIn = updatedUsedIn;
        foreach (var name in new[]
                 {
                     nameof(IsDefined), nameof(IsNotDefined), nameof(CanRemove), nameof(IsClock), nameof(IsDuration), nameof(TargetText),
                     nameof(DurationText), nameof(HoldsAtZero), nameof(ContinuesNegative), nameof(WarningText), nameof(WarningColors),
                     nameof(WarningColor), nameof(AutoStart), nameof(CannotStart),
                 })
        {
            OnPropertyChanged(name);
        }
    }

    /// <summary>A whole number of seconds as <c>m:ss</c> or <c>h:mm:ss</c>, a form the fields read back.</summary>
    internal static string Clock(int seconds) => seconds >= 3600
        ? string.Create(CultureInfo.InvariantCulture, $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}")
        : string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");

    private void Typed<T>(string? text, T? parsed, ref string? bad, string textProperty, string badProperty, Func<T, Func<Service, Service>> change)
        where T : struct
    {
        bad = parsed is null ? text ?? "" : null;
        if (parsed is { } value) Set(change(value));
        OnPropertyChanged(textProperty); // a good entry shows in its usual form, even when nothing changed
        OnPropertyChanged(badProperty);
    }

    private void Set(Func<Service, Service> change)
    {
        if (row.IsDefined) apply(change);
    }

    private static bool SameColor(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
