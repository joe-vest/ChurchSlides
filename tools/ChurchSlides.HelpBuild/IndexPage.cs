using System.Text;
using System.Text.RegularExpressions;
using static ChurchSlides.HelpBuild.PageShell;

namespace ChurchSlides.HelpBuild;

/// <summary>
/// The A–Z index (USER-DOCS-PLAN 6.3): every topic's <c>index</c> entries, two levels (<c>Term: subterm</c>), plus the
/// <i>see</i> entries of <c>index-see.yml</c> that send a reader's own word to the app's.
/// </summary>
internal static class IndexPage
{
    private sealed class Entry
    {
        public List<Topic> Topics { get; } = [];
        public SortedDictionary<string, List<Topic>> Subterms { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<string> See { get; } = [];
    }

    /// <summary>The index body. A <i>see</i> entry whose target has no entries is an error (decision 5).</summary>
    public static string Build(IEnumerable<Topic> topics, IReadOnlyList<YamlEntry> see, string seeFile, List<string> errors)
    {
        var entries = new SortedDictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        Entry At(string term) => entries.TryGetValue(term, out var e) ? e : entries[term] = new Entry();

        foreach (var topic in topics)
            foreach (var item in topic.Index)
            {
                var colon = item.IndexOf(':', StringComparison.Ordinal);
                if (colon < 0)
                {
                    At(item).Topics.Add(topic);
                    continue;
                }
                var subterms = At(item[..colon].Trim()).Subterms;
                var sub = item[(colon + 1)..].Trim();
                if (!subterms.TryGetValue(sub, out var list))
                    subterms[sub] = list = [];
                list.Add(topic);
            }

        var indexed = entries.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in see)
            foreach (var target in entry.List ?? [entry.Value!])
            {
                if (!indexed.Contains(target))
                    errors.Add($"{seeFile}:{entry.Line}: '{entry.Key}' sees '{target}', which has no index entries");
                else
                    At(entry.Key).See.Add(target);
            }

        var groups = entries.GroupBy(e => char.IsLetter(e.Key[0]) ? char.ToUpperInvariant(e.Key[0]) : '#').ToList();
        var html = new StringBuilder("<p class=\"letters\">");
        html.AppendJoin(" ", groups.Select(g => $"<a href=\"#{LetterId(g.Key)}\">{g.Key}</a>"));
        html.Append("</p>\n");
        foreach (var group in groups)
        {
            html.Append($"<h2 id=\"{LetterId(group.Key)}\">{group.Key}</h2>\n<ul class=\"index\">\n");
            foreach (var (term, entry) in group)
            {
                html.Append($"<li id=\"{TermId(term)}\">{Encode(term)}{Links(entry.Topics)}");
                foreach (var target in entry.See)
                    html.Append($" <em>see</em> <a href=\"#{TermId(target)}\">{Encode(target)}</a>");
                if (entry.Subterms.Count > 0)
                {
                    html.Append("\n<ul>\n");
                    foreach (var (sub, list) in entry.Subterms)
                        html.Append($"<li>{Encode(sub)}{Links(list)}</li>\n");
                    html.Append("</ul>");
                }
                html.Append("</li>\n");
            }
            html.Append("</ul>\n");
        }
        return html.ToString();
    }

    /// <summary>The top-level term of an index entry: "Placeholder" for "Placeholder: filling".</summary>
    public static string Term(string entry)
    {
        var colon = entry.IndexOf(':', StringComparison.Ordinal);
        return colon < 0 ? entry : entry[..colon].Trim();
    }

    private static string Links(List<Topic> topics) =>
        topics.Count == 0 ? "" : ": " + string.Join(", ", topics.Distinct().Select(t => $"<a href=\"{Href(t, "")}\">{Encode(t.Title)}</a>"));

    private static string LetterId(char letter) => letter == '#' ? "other" : "letter-" + char.ToLowerInvariant(letter);

    private static string TermId(string term) =>
        "term-" + Regex.Replace(term.ToLowerInvariant(), @"[^\p{L}\p{Nd}]+", "-").Trim('-');
}
