using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Ccli;

/// <summary>A Show's use, from the usage logs (CAT-009).</summary>
/// <param name="LastUsed">The latest Service date the Show was in.</param>
/// <param name="TimesUsed">Services dated in the 12 months before today, or later.</param>
public sealed record ShowUseFigures(DateOnly LastUsed, int TimesUsed);

/// <summary>
/// The Catalog's Last used and Times used figures (CAT-009, ARCH 6.6). Every entry counts, reportable or not; one count
/// per Service however often the Show is in it. Logs only exist for Live (MODE-003) and outlive their Services (CCLI-015).
/// </summary>
public static class UsageStatistics
{
    /// <param name="today">From <c>IClock</c>; the window starts a year before it and has no end.</param>
    public static IReadOnlyDictionary<Id<Show>, ShowUseFigures> Figures(IEnumerable<ServiceUsageLog> logs, DateOnly today)
    {
        var windowStart = today.AddYears(-1);
        return logs
            .SelectMany(log => log.Entries.Select(entry => (entry.ShowId, log.ServiceId, log.ServiceDate)))
            .Distinct()
            .GroupBy(use => use.ShowId)
            .ToDictionary(
                group => group.Key,
                group => new ShowUseFigures(
                    group.Max(use => use.ServiceDate),
                    group.Where(use => use.ServiceDate >= windowStart).Select(use => use.ServiceId).Distinct().Count()));
    }
}
