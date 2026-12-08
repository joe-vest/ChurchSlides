using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Ccli;

/// <summary>What a Service's CCLI usage log holds (CCLI-002, CCLI-011, CCLI-012, CCLI-014).</summary>
public static class UsageLogRules
{
    /// <summary>
    /// Every Show the Service holds, in Service order: a Show Reference whose Show is found, or a Show Copy (its own
    /// metadata), of every Kind (CCLI-011). Placeholders, Scripture and missing Shows are left out. Displayed or not
    /// doesn't matter (DEC-011). A Show Copy counts for the Show it was forked from, when it has one.
    /// </summary>
    public static IEnumerable<(Show Show, Id<Show> CatalogId)> Logged(Service service, Func<Id<Show>, Show?> findShow)
    {
        foreach (var item in service.Items)
        {
            switch (item)
            {
                case ShowReferenceItem reference when findShow(reference.ShowId) is { } show:
                    yield return (show, show.Id);
                    break;
                case ShowCopyItem copy:
                    yield return (copy.LocalShow, copy.OriginShowId ?? copy.LocalShow.Id);
                    break;
            }
        }
    }

    /// <summary>Not public domain and with a CCLI number (CCLI-002).</summary>
    private static bool IsReportable(Show show) =>
        show.Metadata is { IsPublicDomain: false, CcliSongNumber: { } number } && !string.IsNullOrWhiteSpace(number);

    /// <summary>The log for the Service as it is now, dated with the Service's date (CCLI-012).</summary>
    public static ServiceUsageLog Build(Service service, Func<Id<Show>, Show?> findShow, DateTimeOffset loggedAt) => new()
    {
        ServiceId = service.Id,
        ServiceName = service.Name,
        ServiceDate = service.Date,
        LoggedAt = loggedAt,
        Entries =
        [
            .. Logged(service, findShow).Select(x => new UsageLogEntry
            {
                ShowId = x.CatalogId,
                Title = x.Show.Title,
                Authors = x.Show.Metadata?.Authors,
                Copyright = x.Show.Metadata?.Copyright,
                CcliSongNumber = string.IsNullOrWhiteSpace(x.Show.Metadata?.CcliSongNumber) ? null : x.Show.Metadata.CcliSongNumber.Trim(),
                Reportable = IsReportable(x.Show),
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
