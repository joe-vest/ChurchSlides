namespace ChurchSlides.Domain.Editing;

/// <summary>The dates New and Duplicate offer in the Services window (C2.5 decision 4). Today comes from <c>IClock</c>.</summary>
public static class ServiceDates
{
    /// <summary>The next Sunday, or today when today is a Sunday.</summary>
    public static DateOnly ComingSunday(DateOnly today) =>
        today.AddDays(((int)DayOfWeek.Sunday - (int)today.DayOfWeek + 7) % 7);

    /// <summary>The first Sunday after the later of <paramref name="date"/> and <paramref name="today"/>, for a duplicate.</summary>
    public static DateOnly SundayAfter(DateOnly date, DateOnly today) =>
        ComingSunday((date > today ? date : today).AddDays(1));
}
