using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Editing;

/// <summary>Creating Services from Service Templates and duplicating Services (SVC-003, SVC-030, SVC-035, VAR-004).</summary>
public static class ServiceCopying
{
    /// <summary>
    /// A new Service from a template (it has no state file, which means Rehearse mode). Service Item IDs are new, and Actions that name items
    /// (GoToItem, GoToSlide with an item) are retargeted to them. Variables keep their default values.
    /// The template itself is never touched (SVC-035).
    /// </summary>
    public static Service FromTemplate(ServiceTemplate template, string name, DateOnly date)
    {
        var ids = RegisterItems(template.Items);
        return new Service
        {
            Id = Id<Service>.New(),
            Name = name,
            Date = date,
            Items = [.. template.Items.Select(item => Remap(item, ids))],
            Variables = template.Variables,
            Timers = template.Timers,
            Actions = ids.Map(template.Actions),
            CreatedFromServiceTemplateId = template.Id,
        };
    }

    /// <summary>
    /// A copy of a Service with new Service Item IDs and retargeted Actions. The copy has no state file, so it starts in Rehearse
    /// mode and copying a Live Service can't produce a second CCLI log. Service-local Show copies keep their inner IDs.
    /// </summary>
    public static Service Duplicate(Service service, string name, DateOnly date)
    {
        var ids = RegisterItems(service.Items);
        return service with
        {
            Id = Id<Service>.New(),
            Name = name,
            Date = date,
            Items = [.. service.Items.Select(item => Remap(item, ids))],
            Actions = ids.Map(service.Actions),
        };
    }

    /// <summary>
    /// "Save as Service Template" (SVC-005, C3.3 decisions 2-4). A filled item that remembers its Placeholder becomes that
    /// Placeholder again, keeping its Actions and Template override; a Show Copy becomes a Show Reference to its catalog
    /// Show with its skip list; a Scripture Item becomes a stub (reference empty, Generated dropped). References and
    /// Placeholders stay. A Show Copy whose catalog Show no longer exists (or that has no origin) is left out and
    /// reported. Item Ids are new and Actions follow them. Timers and Actions are copied; every Variable keeps its name
    /// and loses its value (VAR-004). <paramref name="existingId"/> is the template being replaced, if any.
    /// </summary>
    public static ToTemplateResult ToTemplate(
        Service service, string name, Func<Id<Show>, Show?> findShow, Id<ServiceTemplate>? existingId = null)
    {
        var leftOut = new List<LeftOutItem>();
        var kept = new List<ServiceItem>();
        foreach (var item in service.Items)
        {
            var converted = ToTemplateItem(item, findShow);
            if (converted is not null) kept.Add(converted);
            else if (item is ShowCopyItem copy) leftOut.Add(new LeftOutItem(copy.LocalShow.Title, copy.OriginShowId is null ? LeftOutItem.NoOrigin : LeftOutItem.OriginDeleted));
        }

        var ids = RegisterItems(kept);
        return new ToTemplateResult(
            new ServiceTemplate
            {
                Id = existingId ?? Id<ServiceTemplate>.New(),
                Name = name,
                Items = [.. kept.Select(item => Remap(item, ids))],
                Variables = [.. service.Variables.Select(v => v with { Value = "" })],
                Timers = service.Timers,
                Actions = ids.Map(service.Actions),
            },
            leftOut);
    }

    /// <summary>The item as a template holds it, or null for a Show Copy with no catalog Show to point at.</summary>
    private static ServiceItem? ToTemplateItem(ServiceItem item, Func<Id<Show>, Show?> findShow) => item switch
    {
        ShowItem { FilledFrom: not null } filled => ShowItems.ClearToPlaceholder(filled),
        ShowCopyItem { OriginShowId: { } origin } copy when findShow(origin) is not null => new ShowReferenceItem
        {
            Id = copy.Id,
            TemplateOverrideId = copy.TemplateOverrideId,
            Actions = copy.Actions,
            ShowId = origin,
            SkippedSlideIds = copy.SkippedSlideIds,
        },
        ShowCopyItem => null,
        ScriptureItem scripture => scripture with { Scripture = scripture.Scripture with { Reference = "" }, Generated = null },
        _ => item,
    };

    private static IdRemapper RegisterItems(IEnumerable<ServiceItem> items)
    {
        var ids = new IdRemapper();
        foreach (var item in items) ids.RegisterItem(item.Id);
        return ids;
    }

    private static ServiceItem Remap(ServiceItem item, IdRemapper ids) =>
        item with { Id = ids.Map(item.Id), Actions = ids.Map(item.Actions) };
}

/// <summary>A Service Item that can't go into a Service Template, with the reason in words ("its catalog Show was deleted").</summary>
public sealed record LeftOutItem(string Name, string Reason)
{
    public const string OriginDeleted = "its catalog Show was deleted";
    public const string NoOrigin = "it has no catalog Show";

    public override string ToString() => $"{Name} ({Reason})";
}

public sealed record ToTemplateResult(ServiceTemplate Template, IReadOnlyList<LeftOutItem> LeftOut);
