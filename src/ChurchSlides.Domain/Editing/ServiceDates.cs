namespace ChurchSlides.Domain.Editing;

/// <summary>The dates New and Duplicate offer in the Services window (C2.5 decision 4). Today comes from <c>IClock</c>.</summary>
public static class ServiceDates
{
    /// <summary>The very next Sunday after today (a week ahead when today is a Sunday; owner, 2026-12-02).</summary>
    public static DateOnly ComingSunday(DateOnly today) => OnOrAfter(today.AddDays(1));

    /// <summary>The first Sunday after the later of <paramref name="date"/> and <paramref name="today"/>, for a duplicate.</summary>
    public static DateOnly SundayAfter(DateOnly date, DateOnly today) =>
        OnOrAfter((date > today ? date : today).AddDays(1));

    private static DateOnly OnOrAfter(DateOnly date) => date.AddDays(((int)DayOfWeek.Sunday - (int)date.DayOfWeek + 7) % 7);
}
