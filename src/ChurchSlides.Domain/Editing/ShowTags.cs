using System.Collections.Immutable;
using System.Globalization;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Editing;

/// <summary>
/// A Show's tags (CAT-008, C10.2 decision 8): tidied when added, spelled as a tag already in use, kept sorted.
/// </summary>
public static class ShowTags
{
    /// <summary>Two tags are the same tag when they differ only in case or accents.</summary>
    public static StringComparer Comparer { get; } =
        StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);

    /// <summary>Trimmed, with inner runs of white space as one space; "" when nothing is left.</summary>
    public static string Tidy(string? typed) =>
        string.Join(' ', (typed ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>
    /// Adds what was typed; commas separate several tags. Each tag is tidied, takes the spelling of a tag in use, and is
    /// skipped when empty or already on the Show. Returns the same Show when nothing is added.
    /// </summary>
    public static Show Add(Show show, string typed, IEnumerable<string> inUse)
    {
        var known = inUse.ToList();
        var tags = show.Tags;
        foreach (var part in typed.Split(','))
        {
            var tag = Tidy(part);
            if (tag.Length == 0 || tags.Contains(tag, Comparer)) continue;
            tags = tags.Add(known.FirstOrDefault(k => Comparer.Equals(k, tag)) ?? tag);
        }

        return tags == show.Tags ? show : show with { Tags = Sorted(tags) };
    }

    /// <summary>Removes the tag (ignoring case and accents). Returns the same Show when it isn't there.</summary>
    public static Show Remove(Show show, string tag)
    {
        var tags = show.Tags.RemoveAll(t => Comparer.Equals(t, tag));
        return tags.Length == show.Tags.Length ? show : show with { Tags = tags };
    }

    private static ImmutableArray<string> Sorted(IEnumerable<string> tags) => [.. tags.Order(Comparer)];
}
