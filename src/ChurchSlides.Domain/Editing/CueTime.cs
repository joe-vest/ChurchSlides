using System.Globalization;

namespace ChurchSlides.Domain.Editing;

/// <summary>Cue and trim times as the Audio tab shows and reads them: <c>m:ss.f</c> (C4.2 decision 6, AUD-011).</summary>
public static class CueTime
{
    /// <summary>Minutes, seconds and tenths, rounded: 83.46 s is "1:23.5".</summary>
    public static string Format(TimeSpan time)
    {
        var tenths = (long)Math.Round(Math.Max(0, time.TotalSeconds) * 10, MidpointRounding.AwayFromZero);
        return string.Create(CultureInfo.InvariantCulture, $"{tenths / 600}:{tenths % 600 / 10:00}.{tenths % 10}");
    }

    /// <summary>Reads <c>1:23.4</c>, <c>83.4</c> or <c>1:23</c>. Refuses blanks, signs, seconds of 60 or more after a colon, and anything else.</summary>
    public static bool TryParse(string? text, out TimeSpan time)
    {
        time = default;
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed)) return false;

        var colon = trimmed.IndexOf(':', StringComparison.Ordinal);
        var minutesText = colon >= 0 ? trimmed[..colon] : "0";
        var secondsText = colon >= 0 ? trimmed[(colon + 1)..] : trimmed;
        if (!int.TryParse(minutesText, NumberStyles.None, CultureInfo.InvariantCulture, out var minutes)) return false;
        if (!decimal.TryParse(secondsText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds)) return false;
        if (colon >= 0 && seconds >= 60) return false;

        time = new TimeSpan((long)((minutes * 60m + seconds) * TimeSpan.TicksPerSecond));
        return true;
    }
}
