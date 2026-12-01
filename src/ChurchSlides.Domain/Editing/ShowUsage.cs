using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Editing;

/// <summary>
/// The Services and Service Templates that refer to a catalog Show (CAT-007). Items holding their own copy are not
/// counted: they keep working when the Show is deleted.
/// </summary>
public sealed record ShowUsage(IReadOnlyList<Service> Services, IReadOnlyList<ServiceTemplate> ServiceTemplates)
{
    public bool IsEmpty => Services.Count == 0 && ServiceTemplates.Count == 0;

    public static ShowUsage ReferencesTo(Id<Show> showId, IEnumerable<Service> services, IEnumerable<ServiceTemplate> serviceTemplates)
    {
        bool Refers(IEnumerable<ServiceItem> items) => items.Any(i => i is ShowReferenceItem r && r.ShowId == showId);
        return new([.. services.Where(s => Refers(s.Items))], [.. serviceTemplates.Where(t => Refers(t.Items))]);
    }
}
