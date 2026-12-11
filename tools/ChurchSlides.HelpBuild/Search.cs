using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace ChurchSlides.HelpBuild;

/// <summary>
/// The word list for the offline search box (C11.1 decision 13; USER-DOCS-PLAN 6.5). <c>search-data.js</c> is a script,
/// not JSON, because <c>fetch</c> doesn't work on <c>file://</c>. Each word maps to the topics it's in and the weight of
/// the best field it's in there: title, then index entries (<c>index-see.yml</c> words included), summary, body.
/// <c>search.js</c> adds up the weights of the typed words, matching word beginnings.
/// </summary>
internal static partial class Search
{
    public const string ScriptFile = "search.js";
    public const string DataFile = "search-data.js";
    public const string DataPrefix = "window.HELP_SEARCH = ";
    public const int TitleWeight = 8;
    public const int IndexWeight = 4;
    public const int SummaryWeight = 2;
    public const int BodyWeight = 1;

    // Words too common to help find a topic.
    private static readonly HashSet<string> Common = new(StringComparer.Ordinal)
    {
        "a", "an", "and", "are", "as", "at", "be", "by", "for", "from", "if", "in", "is", "it", "its", "of", "on", "or",
        "that", "the", "then", "this", "to", "with", "you", "your",
    };

    [GeneratedRegex(@"[^\p{L}\p{Nd}]+")]
    private static partial Regex NotWord();

    /// <summary>Lower case with accents dropped. <c>search.js</c> does the same to what's typed.</summary>
    public static string Normalize(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var kept = decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return string.Concat(kept).Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }

    public static IEnumerable<string> Words(string text) =>
        NotWord().Split(Normalize(text)).Where(w => w.Length > 1 && !Common.Contains(w));

    /// <summary>The contents of <c>search-data.js</c>.</summary>
    public static string Data(IReadOnlyList<Topic> topics, IReadOnlyList<YamlEntry> see)
    {
        var words = new SortedDictionary<string, SortedDictionary<int, int>>(StringComparer.Ordinal);
        void Add(string text, int topic, int weight)
        {
            foreach (var word in Words(text))
            {
                if (!words.TryGetValue(word, out var hits))
                    words[word] = hits = [];
                hits[topic] = Math.Max(hits.GetValueOrDefault(topic), weight);
            }
        }

        for (var i = 0; i < topics.Count; i++)
        {
            var topic = topics[i];
            Add(topic.Title, i, TitleWeight);
            foreach (var entry in topic.Index)
                Add(entry, i, IndexWeight);
            var terms = topic.Index.Select(IndexPage.Term).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in see.Where(e => (e.List ?? [e.Value!]).Any(terms.Contains)))
                Add(entry.Key, i, IndexWeight); // a reader's word finds the topics of the term it sees
            Add(topic.Summary, i, SummaryWeight);
            Add(string.Join(" ", topic.Document.Descendants<LiteralInline>().Select(l => l.Content.ToString())), i, BodyWeight);
        }

        var data = new
        {
            topics = topics.Select(t => new[] { t.Path, t.Title, t.Summary }),
            words = words.ToDictionary(w => w.Key, w => w.Value.Select(h => new[] { h.Key, h.Value })),
        };
        return DataPrefix + JsonSerializer.Serialize(data) + ";\n";
    }
}
