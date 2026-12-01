using System.Collections.Immutable;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.Domain.Editing;

/// <summary>
/// One row of a Service's Variables form (VAR-007, C3.2 decision 4). <see cref="Value"/> is null when the Service
/// doesn't define the Variable. <see cref="UsedIn"/> lists the items whose slides use it, in Service order; empty for a
/// Variable defined on the Service that no slide uses.
/// </summary>
public sealed record VariableRow(
    string Name,
    VariableKind Kind,
    ImmutableArray<string> Choices,
    string? Value,
    ImmutableArray<Id<ServiceItem>> UsedIn)
{
    public bool IsUsed => !UsedIn.IsEmpty;

    /// <summary>Not filled: undefined or empty, so it renders empty (VAR-005).</summary>
    public bool IsFilled => !string.IsNullOrEmpty(Value);
}

/// <summary>
/// The Service's Variables form (VAR-007), with kinds and choices from the Library list (VAR-009). Values stay on the
/// Service (DEC-009, VAR-008). Names match ignoring case (VAR-001).
/// </summary>
public static class ServiceVariables
{
    /// <summary>
    /// Every Variable used by a token in any slide of the Service, in the order first used, then the Service's own
    /// Variables that no slide uses. A row's name is the Library list's spelling, else the Service's, else the first used.
    /// </summary>
    public static ImmutableArray<VariableRow> Rows(Service service, Func<Id<Show>, Show?> findShow, LibrarySettings settings)
    {
        var used = new Dictionary<string, List<Id<ServiceItem>>>(VariableNames.Comparer);
        var order = new List<string>(); // first spellings, in order of first use
        foreach (var item in service.Items)
        {
            if (ShowOf(item, findShow) is not { } show) continue;
            foreach (var name in NamesIn(show)) // one per name, so an item is listed once
            {
                if (!used.TryGetValue(name, out var items))
                {
                    used.Add(name, items = []);
                    order.Add(name);
                }
                items.Add(item.Id);
            }
        }

        var rows = ImmutableArray.CreateBuilder<VariableRow>();
        foreach (var name in order)
            rows.Add(RowOf(name, [.. used[name]]));
        foreach (var variable in service.Variables.Where(v => !used.ContainsKey(v.Name)))
            rows.Add(RowOf(variable.Name, []));
        return rows.ToImmutable();

        VariableRow RowOf(string firstSpelling, ImmutableArray<Id<ServiceItem>> usedIn)
        {
            var definition = Find(settings, firstSpelling);
            var variable = service.Variables.FirstOrDefault(v => VariableNames.Comparer.Equals(v.Name, firstSpelling));
            var name = definition?.Name ?? variable?.Name ?? firstSpelling;
            return new(name, definition?.Kind ?? VariableKind.Text, definition?.Choices ?? [], variable?.Value, usedIn);
        }
    }

    /// <summary>
    /// Sets a value (C3.2 decision 7): defines an undefined Variable, keeps a cleared one with an empty value, and
    /// leaves the Service alone (the same instance) when nothing changes, including an empty value on an undefined name.
    /// Line breaks are stored as <c>\n</c> (VAR-010), so files are the same on every machine.
    /// </summary>
    public static Service SetValue(Service service, string name, string value)
    {
        value = value.ReplaceLineEndings("\n");
        var existing = service.Variables.FirstOrDefault(v => VariableNames.Comparer.Equals(v.Name, name));
        if (existing is null)
            return value.Length == 0 ? service : service with { Variables = service.Variables.Add(new Variable { Name = name, Value = value }) };
        return existing.Value == value ? service : service with { Variables = service.Variables.Replace(existing, existing with { Value = value }) };
    }

    /// <summary>Removes a Variable no slide uses (C3.2 decision 7); the same instance when it is used or not defined.</summary>
    public static Service Remove(Service service, string name, Func<Id<Show>, Show?> findShow)
    {
        var existing = service.Variables.FirstOrDefault(v => VariableNames.Comparer.Equals(v.Name, name));
        if (existing is null) return service;
        var isUsed = service.Items.Any(i => ShowOf(i, findShow) is { } show && NamesIn(show).Contains(name, VariableNames.Comparer));
        return isUsed ? service : service with { Variables = service.Variables.Remove(existing) };
    }

    /// <summary>The Variable names a Show's slides use, in order of first use, one per name ignoring case.</summary>
    public static IEnumerable<string> NamesIn(Show show) => show.Slides
        .SelectMany(s => s.TextBoxes)
        .SelectMany(b => NamesIn(b.Content))
        .Distinct(VariableNames.Comparer);

    /// <summary>The Variable names one text uses, in order of first use, one per name ignoring case.</summary>
    public static IEnumerable<string> NamesIn(RichText text) => (text.Paragraphs.IsDefault ? [] : text.Paragraphs)
        .SelectMany(p => p.Inlines)
        .OfType<TokenRun>()
        .Select(t => t.Token)
        .OfType<VariableToken>()
        .Select(v => v.Name)
        .Distinct(VariableNames.Comparer);

    /// <summary>
    /// The names the Show editor's Insert ▸ Variable menu offers (C3.2 decision 10): the Library list's and those used on
    /// slides in Shows and Services, alphabetical, one per name ignoring case (the Library spelling first).
    /// </summary>
    public static ImmutableArray<string> InsertNames(LibrarySettings settings, IEnumerable<Show> shows, IEnumerable<Service> services)
    {
        var serviceShows = services.SelectMany(s => s.Items).Select(i => ShowOf(i, _ => null)).OfType<Show>();
        return [.. settings.Variables.Select(d => d.Name)
            .Concat(shows.Concat(serviceShows).SelectMany(NamesIn))
            .Distinct(VariableNames.Comparer)
            .Order(StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>The Library list's entry for a name, ignoring case; null when it isn't on the list (it is then Text).</summary>
    public static VariableDefinition? Find(LibrarySettings settings, string name) =>
        settings.Variables.FirstOrDefault(d => VariableNames.Comparer.Equals(d.Name, name));

    /// <summary>The Show an item plays: a catalog Show, a Show Copy, or generated Scripture; null otherwise.</summary>
    private static Show? ShowOf(ServiceItem item, Func<Id<Show>, Show?> findShow) => item switch
    {
        ShowReferenceItem r => findShow(r.ShowId),
        ShowCopyItem c => c.LocalShow,
        ScriptureItem s => s.Generated,
        _ => null,
    };
}
