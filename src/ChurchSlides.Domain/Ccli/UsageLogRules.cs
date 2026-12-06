using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Ccli;

/// <summary>What a Service's CCLI usage log holds (CCLI-002, CCLI-011, CCLI-012, CCLI-014).</summary>
public static class UsageLogRules
{
    /// <summary>
    /// Reportable Shows in Service order: a Show Reference whose Show is found, or a Show Copy (its own metadata), that
    /// isn't public domain and has a CCLI number (CCLI-002). Placeholders, Scripture and missing Shows are left out.
    /// Displayed or not doesn't matter (DEC-011).
    /// </summary>
    public static IEnumerable<Show> Reportable(Service service, Func<Id<Show>, Show?> findShow) =>
        service.Items
            .Select(item => item switch
            {
                ShowReferenceItem reference => findShow(reference.ShowId),
                ShowCopyItem copy => copy.LocalShow,
                _ => null,
            })
            .OfType<Show>()
            .Where(show => show.Metadata is { IsPublicDomain: false, CcliSongNumber: { } number } && !string.IsNullOrWhiteSpace(number));

    /// <summary>The log for the Service as it is now, dated with the Service's date (CCLI-012).</summary>
    public static ServiceUsageLog Build(Service service, Func<Id<Show>, Show?> findShow, DateTimeOffset loggedAt) => new()
    {
        ServiceId = service.Id,
        ServiceName = service.Name,
        ServiceDate = service.Date,
        LoggedAt = loggedAt,
        Entries =
        [
            .. Reportable(service, findShow).Select(show => new UsageLogEntry
            {
                ShowId = show.Id,
                Title = show.Title,
                Authors = show.Metadata!.Authors,
                Copyright = show.Metadata.Copyright,
                CcliSongNumber = show.Metadata.CcliSongNumber!.Trim(),
            }),
        ],
    };

    /// <summary>The same Service, name, date and entries; the logged-at time is ignored.</summary>
    public static bool SameContent(ServiceUsageLog a, ServiceUsageLog b) =>
        a.ServiceId == b.ServiceId
        && a.ServiceName == b.ServiceName
        && a.ServiceDate == b.ServiceDate
        && a.Entries.SequenceEqual(b.Entries);
}
