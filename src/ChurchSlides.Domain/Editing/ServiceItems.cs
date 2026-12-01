using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Editing;

/// <summary>
/// The Service editor's item list operations (SVC-002, C2.5 decision 7). Each returns the changed Service. Actions that
/// name a removed item are left for the pre-service check (C6.2), as for slides in C2.4.
/// </summary>
public static class ServiceItems
{
    /// <summary>Inserts at <paramref name="index"/> (0 to the item count): the selected item's index + 1 puts it after that item.</summary>
    public static Service Insert(Service service, int index, ServiceItem item)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, service.Items.Length);
        return service with { Items = service.Items.Insert(index, item) };
    }

    /// <summary>Removes the item. An Id not in the Service gives the same Service back.</summary>
    public static Service Remove(Service service, Id<ServiceItem> itemId)
    {
        var index = IndexOf(service, itemId);
        return index < 0 ? service : service with { Items = service.Items.RemoveAt(index) };
    }

    /// <summary>Moves the item so it ends up at <paramref name="to"/>. A target past either end gives the same Service back.</summary>
    public static Service Move(Service service, int from, int to)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(from);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(from, service.Items.Length);
        if (to < 0 || to >= service.Items.Length || to == from) return service;
        var item = service.Items[from];
        return service with { Items = service.Items.RemoveAt(from).Insert(to, item) };
    }

    /// <summary>Puts <paramref name="item"/> in place of the item with the same Id (skips, fork, revert, reset).</summary>
    public static Service Replace(Service service, ServiceItem item)
    {
        var index = IndexOf(service, item.Id);
        if (index < 0) throw new ArgumentException("That item isn't in this Service.", nameof(item));
        return service with { Items = service.Items.SetItem(index, item) };
    }

    /// <summary>A new Placeholder (SVC-002). The label is trimmed and required.</summary>
    public static PlaceholderItem NewPlaceholder(PlaceholderSpec spec) =>
        new() { Id = Id<ServiceItem>.New(), Placeholder = Clean(spec) };

    /// <summary>Changes a Placeholder's label and filters, keeping its Id, Actions and Template override.</summary>
    public static PlaceholderItem EditPlaceholder(PlaceholderItem item, PlaceholderSpec spec) =>
        item with { Placeholder = Clean(spec) };

    private static PlaceholderSpec Clean(PlaceholderSpec spec)
    {
        var label = spec.Label.Trim();
        if (label.Length == 0) throw new ArgumentException("A Placeholder needs a label.", nameof(spec));
        return spec with { Label = label };
    }

    private static int IndexOf(Service service, Id<ServiceItem> itemId)
    {
        for (var i = 0; i < service.Items.Length; i++)
        {
            if (service.Items[i].Id == itemId) return i;
        }
        return -1;
    }
}
