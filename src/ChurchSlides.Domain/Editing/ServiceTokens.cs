using System.Collections.Immutable;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.Domain.Editing;

/// <summary>The walk over the tokens on a Service's slides that the Variables form and the Timers tab share.</summary>
internal static class ServiceTokens
{
    /// <summary>The names one text's tokens of a kind use, in order of first use, one per name ignoring case.</summary>
    public static IEnumerable<string> NamesIn(RichText text, Func<Token, string?> nameOf) => (text.Paragraphs.IsDefault ? [] : text.Paragraphs)
        .SelectMany(p => p.Inlines)
        .OfType<TokenRun>()
        .Select(t => nameOf(t.Token))
        .OfType<string>()
        .Distinct(VariableNames.Comparer);

    /// <summary>The names a Show's slides use, in order of first use, one per name ignoring case.</summary>
    public static IEnumerable<string> NamesIn(Show show, Func<Token, string?> nameOf) => show.Slides
        .SelectMany(s => s.TextBoxes)
        .SelectMany(b => NamesIn(b.Content, nameOf))
        .Distinct(VariableNames.Comparer);

    /// <summary>
    /// Every name used on any slide of the Service, in the order first used (with its first spelling), and the items
    /// that use each, in Service order.
    /// </summary>
    public static (ImmutableArray<string> Names, Dictionary<string, List<Id<ServiceItem>>> UsedIn) Usage(
        Service service, Func<Id<Show>, Show?> findShow, Func<Token, string?> nameOf)
    {
        var used = new Dictionary<string, List<Id<ServiceItem>>>(VariableNames.Comparer);
        var order = ImmutableArray.CreateBuilder<string>();
        foreach (var item in service.Items)
        {
            if (ShowOf(item, findShow) is not { } show) continue;
            foreach (var name in NamesIn(show, nameOf)) // one per name, so an item is listed once
            {
                if (!used.TryGetValue(name, out var items))
                {
                    used.Add(name, items = []);
                    order.Add(name);
                }
                items.Add(item.Id);
            }
        }

        return (order.ToImmutable(), used);
    }

    /// <summary>The Show an item plays: a catalog Show, a Show Copy, or generated Scripture; null otherwise.</summary>
    public static Show? ShowOf(ServiceItem item, Func<Id<Show>, Show?> findShow) => item switch
    {
        ShowReferenceItem r => findShow(r.ShowId),
        ShowCopyItem c => c.LocalShow,
        ScriptureItem s => s.Generated,
        _ => null,
    };
}
