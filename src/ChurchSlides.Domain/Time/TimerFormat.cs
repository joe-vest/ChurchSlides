using System.Globalization;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Time;

/// <summary>How a Timer value is written on a slide (TMR-009) and how the Timers tab reads typed times (C5.1 decision 10).</summary>
public static class TimerFormat
{
    private const int MaxSeconds = 100 * 3600 - 1; // far past any service; keeps typed values in range

    /// <summary>
    /// Whole seconds with the leading zero parts dropped: <c>1:05:09</c>, <c>12:00</c>, <c>9:59</c>, <c>0:59</c>.
    /// Below a minute the minutes read 0 (TMR-009).
    /// A negative value keeps the same form after its minus sign (TMR-005).
    /// </summary>
    public static string Format(int seconds)
    {
        var sign = seconds < 0 ? "-" : "";
        var s = Math.Abs((long)seconds);
        var text = s >= 3600 ? string.Create(CultureInfo.InvariantCulture, $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}")
            : s >= 60 ? string.Create(CultureInfo.InvariantCulture, $"{s / 60}:{s % 60:00}")
            : string.Create(CultureInfo.InvariantCulture, $"0:{s:00}");
        return sign + text;
    }

    /// <summary>
    /// The width a Timer's slot reserves, as zeros (C5.1 decision 3): the form of a duration Timer's duration, or
    /// <c>00:00</c> for a clock Timer. A longer value grows past it.
    /// </summary>
    public static string Reserve(CountdownTimer timer)
    {
        if (timer.Type == TimerType.CountdownToClockTime) return "00:00";
        var longest = Format((int)Math.Clamp((timer.Duration ?? TimeSpan.Zero).TotalSeconds, 0, MaxSeconds));
        return string.Concat(longest.Select(c => char.IsAsciiDigit(c) ? '0' : c));
    }

    /// <summary><c>5:00</c>, <c>1:30:00</c>, or a plain number of minutes. Null for anything else, zero included.</summary>
    public static TimeSpan? ParseDuration(string? text) =>
        Parts(text) switch
        {
            [var minutes] => Duration(minutes * 60L),
            [var minutes, var seconds] when seconds < 60 => Duration(minutes * 60L + seconds),
            [var hours, var minutes, var seconds] when minutes < 60 && seconds < 60 => Duration(hours * 3600L + minutes * 60L + seconds),
            _ => null,
        };

    /// <summary>A warning threshold: <c>1:00</c> or a number of seconds. Zero is allowed. Null for anything else.</summary>
    public static int? ParseSeconds(string? text)
    {
        long? total = Parts(text) switch
        {
            [var seconds] => seconds,
            [var minutes, var seconds] when seconds < 60 => minutes * 60L + seconds,
            _ => null,
        };
        return total <= MaxSeconds ? (int?)total : null;
    }

    /// <summary>A target time of day: <c>10:30</c>, <c>10:30 AM</c> or <c>22:00</c>. Null for anything else.</summary>
    public static TimeOnly? ParseClockTime(string? text) =>
        TimeOnly.TryParseExact(
            text?.Trim(), ["H:mm", "h:mm tt", "h:mmtt"], CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var time)
            ? time
            : null;

    private static TimeSpan? Duration(long seconds) => seconds is > 0 and <= MaxSeconds ? TimeSpan.FromSeconds(seconds) : null;

    /// <summary>The colon-separated whole numbers, or empty when any part isn't one.</summary>
    private static int[] Parts(string? text)
    {
        var parts = (text ?? "").Trim().Split(':');
        var numbers = new int[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i])) return [];
        }

        return numbers;
    }
}
