using System.Collections.Immutable;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Editing;

/// <summary>Keeping each Show Reference's copy of its Show's title current (SVC-026).</summary>
public static class ShowTitles
{
    /// <summary>
    /// Sets the title of every reference whose Show is found; a reference whose Show is missing keeps the title it had.
    /// Returns the same array when nothing changed.
    /// </summary>
    public static ImmutableArray<ServiceItem> Refresh(ImmutableArray<ServiceItem> items, Func<Id<Show>, Show?> findShow)
    {
        ImmutableArray<ServiceItem>.Builder? changed = null;
        for (var i = 0; i < items.Length; i++)
        {
            if (items[i] is not ShowReferenceItem reference || findShow(reference.ShowId) is not { } show || reference.ShowTitle == show.Title)
                continue;

            changed ??= items.ToBuilder();
            changed[i] = reference with { ShowTitle = show.Title };
        }

        return changed?.ToImmutable() ?? items;
    }
}
