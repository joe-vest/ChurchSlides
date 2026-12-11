using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;

namespace ChurchSlides.App.Settings;

/// <summary>A warning color on offer in the Timers tab; a null <see cref="Hex"/> is "No color change" (TMR-006).</summary>
public sealed record WarningColorChoice(string Label, string? Hex)
{
    public override string ToString() => Label;
}

/// <summary>
/// A row of Settings ▸ Timers (C5.1c decision 3, C5.1 decision 10): one of the Library's Timers. Each setter is one
/// change to the form's Timer list, saved with Save. A typed time that doesn't parse turns its field red, stays as typed
/// and changes nothing. The row stays the same object while its name stays in the same place, so the focus survives a
/// commit.
/// </summary>
public sealed class SettingsTimerRow : ObservableObject
{
    public static readonly IReadOnlyList<WarningColorChoice> StandardColors =
    [
        new("Red", "#FF0000"),
        new("Orange", "#FF8C00"),
        new("Yellow", "#FFD700"),
        new("No color change", null),
    ];

    private readonly Action<Func<LibrarySettings, LibrarySettings>> apply;
    private TimerRow row;
    private string usedIn;
    private string? badTarget;
    private string? badDuration;
    private string? badWarning;

    internal SettingsTimerRow(TimerRow row, string usedIn, Action<Func<LibrarySettings, LibrarySettings>> apply)
    {
        this.row = row;
        this.usedIn = usedIn;
        this.apply = apply;
    }

    public string Name => row.Name;

    /// <summary>The titles of the Shows whose slides show it, or "Not used by any Show".</summary>
    public string UsedIn
    {
        get => usedIn;
        private set => SetProperty(ref usedIn, value);
    }

    public bool IsClock
    {
        get => row.Timer.Type == TimerType.CountdownToClockTime;
        set
        {
            if (value) Set(s => TimerListEditing.SetType(s, Name, TimerType.CountdownToClockTime));
        }
    }

    public bool IsDuration
    {
        get => row.Timer.Type == TimerType.CountdownDuration;
        set
        {
            if (value) Set(s => TimerListEditing.SetType(s, Name, TimerType.CountdownDuration));
        }
    }

    /// <summary>The clock time to count to: <c>10:30 AM</c>; typed as <c>10:30</c>, <c>10:30 AM</c> or <c>22:00</c> (decision 10).</summary>
    public string TargetText
    {
        get => badTarget ?? (row.Timer.TargetClockTime is { } t ? t.ToString("h:mm tt", CultureInfo.InvariantCulture) : "");
        set => Typed(value, TimerFormat.ParseClockTime(value), ref badTarget, nameof(TargetText), nameof(IsTargetBad),
            target => s => TimerListEditing.SetTarget(s, Name, target));
    }

    public bool IsTargetBad => badTarget is not null;

    /// <summary>The duration: <c>5:00</c>; typed as <c>5:00</c>, <c>1:30:00</c> or a number of minutes (decision 10).</summary>
    public string DurationText
    {
        get => badDuration ?? (row.Timer.Duration is { } d ? Clock((int)d.TotalSeconds) : "");
        set => Typed(value, TimerFormat.ParseDuration(value), ref badDuration, nameof(DurationText), nameof(IsDurationBad),
            duration => s => TimerListEditing.SetDuration(s, Name, duration));
    }

    public bool IsDurationBad => badDuration is not null;

    public bool HoldsAtZero
    {
        get => row.Timer.EndBehavior == TimerEndBehavior.HoldAtZero;
        set
        {
            if (value) Set(s => TimerListEditing.SetEndBehavior(s, Name, TimerEndBehavior.HoldAtZero));
        }
    }

    public bool ContinuesNegative
    {
        get => row.Timer.EndBehavior == TimerEndBehavior.ContinueNegative;
        set
        {
            if (value) Set(s => TimerListEditing.SetEndBehavior(s, Name, TimerEndBehavior.ContinueNegative));
        }
    }

    /// <summary>The warning threshold: <c>1:00</c>; typed as <c>1:00</c> or a number of seconds (decision 10).</summary>
    public string WarningText
    {
        get => badWarning ?? Clock(row.Timer.WarningThresholdSeconds);
        set => Typed(value, TimerFormat.ParseSeconds(value), ref badWarning, nameof(WarningText), nameof(IsWarningBad),
            seconds => s => TimerListEditing.SetWarning(s, Name, seconds, row.Timer.WarningColorHex));
    }

    public bool IsWarningBad => badWarning is not null;

    /// <summary>The standard colors, plus the Timer's own when it is another (from a file).</summary>
    public IReadOnlyList<WarningColorChoice> WarningColors =>
        row.Timer.WarningColorHex is { } hex && !StandardColors.Any(c => SameColor(c.Hex, hex)) ? [.. StandardColors, new WarningColorChoice(hex, hex)] : StandardColors;

    public WarningColorChoice? WarningColor
    {
        get => WarningColors.First(c => SameColor(c.Hex, row.Timer.WarningColorHex));
        set
        {
            if (value is not null) Set(s => TimerListEditing.SetWarning(s, Name, row.Timer.WarningThresholdSeconds, value.Hex));
        }
    }

    /// <summary>Start when displayed (TMR-013).</summary>
    public bool AutoStart
    {
        get => row.Timer.AutoStartOnDisplay;
        set => Set(s => TimerListEditing.SetAutoStart(s, Name, value));
    }

    /// <summary>The gray hint under a Timer that isn't started by display (TMR-012, C11.2 decision 10).</summary>
    public const string NeedsActionHint = "Starts only with a Start Timer Action.";

    /// <summary>Not started by display: only a Start Timer Action starts it (TMR-012, TMR-013).</summary>
    public bool NeedsAction => !AutoStart;

    internal void Update(TimerRow updated, string updatedUsedIn)
    {
        row = updated;
        UsedIn = updatedUsedIn;
        foreach (var name in new[]
                 {
                     nameof(IsClock), nameof(IsDuration), nameof(TargetText),
                     nameof(DurationText), nameof(HoldsAtZero), nameof(ContinuesNegative), nameof(WarningText), nameof(WarningColors),
                     nameof(WarningColor), nameof(AutoStart), nameof(NeedsAction),
                 })
        {
            OnPropertyChanged(name);
        }
    }

    /// <summary>A whole number of seconds as <c>m:ss</c> or <c>h:mm:ss</c>, a form the fields read back.</summary>
    internal static string Clock(int seconds) => seconds >= 3600
        ? string.Create(CultureInfo.InvariantCulture, $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}")
        : string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");

    private void Typed<T>(string? text, T? parsed, ref string? bad, string textProperty, string badProperty, Func<T, Func<LibrarySettings, LibrarySettings>> change)
        where T : struct
    {
        bad = parsed is null ? text ?? "" : null;
        if (parsed is { } value) Set(change(value));
        OnPropertyChanged(textProperty); // a good entry shows in its usual form, even when nothing changed
        OnPropertyChanged(badProperty);
    }

    private void Set(Func<LibrarySettings, LibrarySettings> change) => apply(change);

    private static bool SameColor(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
