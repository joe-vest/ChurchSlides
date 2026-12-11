using System.Text;
using System.Text.RegularExpressions;
using Markdig.Extensions.Yaml;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace ChurchSlides.HelpBuild;

/// <summary>
/// The mechanical writing rules (C11.1 decision 15; USER-DOCS-PLAN 5.3, 9.6). Errors: the headings a topic's type
/// needs, a summary of one sentence under 25 words, words to avoid, British spellings, em dashes, and bold phrases that aren't a
/// label in <c>UI-LABELS.md</c> (glossary terms and screen names are listed there too) or in <c>bold-allow.txt</c>.
/// Warnings: sentences over 25 words, tasks over 12 steps, no see-also. A skeleton topic (owner, 2026-12-10) isn't
/// checked for headings or warned about: it is still to be written.
/// </summary>
internal static partial class WritingChecks
{
    /// <summary>The body of a topic that's still to be written (headings may follow, as screen pages keep their anchors).</summary>
    public const string SkeletonLine = "This page is being written.";

    private const int MaxSummaryWords = 24;
    private const int MaxSentenceWords = 25;
    private const int MaxSteps = 12;
    private const char EmDash = '\u2014';

    private static readonly Dictionary<string, string[]> RequiredHeadings = new(StringComparer.Ordinal)
    {
        ["task"] = ["Steps", "Result"],
        ["concept"] = ["What this means for you"],
        ["troubleshooting"] = ["What you see", "Why it happens", "Fix"],
    };

    [GeneratedRegex(@"\b(?:items?|projects?|playlists?|simply|just|easily)\b", RegexOptions.IgnoreCase)]
    private static partial Regex WordToAvoid();

    [GeneratedRegex(@"\b(?:colour\w*|licences?|cancell(?:ed|ing)|organis(?:e|ed|es|ing|ations?)|favourite\w*|behaviour\w*|centre[sd]?|catalogue[sd]?|grey|honour\w*|labell(?:ed|ing)|programmes?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex BritishSpelling();

    [GeneratedRegex(@"[.!?](?:\s+|$)")]
    private static partial Regex SentenceEnd();

    /// <summary>
    /// The phrases a <b>bold</b> may be: every <c>- label</c> line of <c>../user-work/UI-LABELS.md</c> and every line of
    /// <c>bold-allow.txt</c> (<c>#</c> starts a comment).
    /// </summary>
    public static IReadOnlySet<string> ReadLabels(string sourceDir, List<string> errors)
    {
        var labels = new HashSet<string>(StringComparer.Ordinal);
        var folder = KitFiles.KitFolder(sourceDir);
        var uiLabels = Path.Combine(folder, KitFiles.UiLabelsFile);
        if (!File.Exists(uiLabels))
            errors.Add($"../{KitFiles.FolderName}/{KitFiles.UiLabelsFile}: missing. {KitFiles.RegenerateHint}");
        else
            labels.UnionWith(File.ReadLines(uiLabels).Where(l => l.StartsWith("- ", StringComparison.Ordinal)).Select(l => l[2..].Trim()));
        var allow = Path.Combine(folder, KitFiles.BoldAllowFile);
        if (File.Exists(allow))
            labels.UnionWith(File.ReadLines(allow).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#')));
        return labels;
    }

    public static bool IsSkeleton(Topic topic) =>
        topic.Document.Where(b => b is not HeadingBlock and not YamlFrontMatterBlock)
            .All(b => b is ParagraphBlock p && Prose.Of(p.Inline).All.Trim() == SkeletonLine);

    public static void Check(Topic topic, IReadOnlySet<string> labels, List<string> errors, List<string> warnings)
    {
        var file = topic.SourceFile;
        CheckWords(topic.Title, $"{file}:{topic.TitleLine}", errors);
        CheckWords(topic.Summary, $"{file}:{topic.SummaryLine}", errors);
        CheckSummary(topic, errors);
        CheckDashes(topic.Title, $"{file}:{topic.TitleLine}", errors);
        CheckDashes(topic.Summary, $"{file}:{topic.SummaryLine}", errors);
        CheckDashes(string.Join(' ', topic.Index), $"{file}:{topic.IndexLine}", errors);

        foreach (var block in topic.Document.Descendants<LeafBlock>().Where(b => b.Inline is not null))
        {
            var where = $"{file}:{block.Line + 1}";
            var prose = Prose.Of(block.Inline);
            CheckWords(prose.Unbolded, where, errors);
            CheckDashes(prose.All, where, errors);
            foreach (var part in prose.Bold.SelectMany(b => b.Split('▸', StringSplitOptions.TrimEntries)).Where(p => !labels.Contains(p)))
                errors.Add($"{where}: **{part}** is not a label in {KitFiles.UiLabelsFile}, a glossary term, a screen name or in {KitFiles.BoldAllowFile}");
        }

        if (topic.Type == "home" || IsSkeleton(topic))
            return;

        var headings = topic.Document.OfType<HeadingBlock>().Select(h => Prose.Of(h.Inline).All.Trim()).ToList();
        foreach (var heading in RequiredHeadings.GetValueOrDefault(topic.Type, []).Where(h => !headings.Contains(h)))
            errors.Add($"{file}:1: a {topic.Type} topic needs the heading '{heading}'");

        foreach (var paragraph in topic.Document.Descendants<ParagraphBlock>())
            foreach (var sentence in SentenceEnd().Split(Prose.Of(paragraph.Inline).All))
            {
                var words = WordCount(sentence);
                if (words > MaxSentenceWords)
                    warnings.Add($"{file}:{paragraph.Line + 1}: a sentence of {words} words (aim for under {MaxSentenceWords})");
            }

        if (Steps(topic.Document) is { Count: > MaxSteps } steps)
            warnings.Add($"{file}:{steps.Line + 1}: {steps.Count} steps (split a task over {MaxSteps} steps)");
        if (topic.SeeAlso.Count == 0)
            warnings.Add($"{file}:1: no see-also");
    }

    private static void CheckWords(string text, string where, List<string> errors)
    {
        foreach (Match m in WordToAvoid().Matches(text))
            errors.Add($"{where}: '{m.Value}' is a word to avoid");
        foreach (Match m in BritishSpelling().Matches(text))
            errors.Add($"{where}: '{m.Value}' is a British spelling (use US spelling; a label is quoted in bold as shown)");
    }

    /// <summary>No em dash anywhere a reader sees it (C11.2 decision 14): an en dash or two sentences instead.</summary>
    private static void CheckDashes(string text, string where, List<string> errors)
    {
        if (text.Contains(EmDash, StringComparison.Ordinal))
            errors.Add($"{where}: an em dash (use an en dash or two sentences)");
    }

    private static void CheckSummary(Topic topic, List<string> errors)
    {
        var where = $"{topic.SourceFile}:{topic.SummaryLine}";
        var summary = topic.Summary.Trim();
        if (SentenceEnd().Matches(summary).Count != 1 || !SentenceEnd().IsMatch(summary[^1..]))
            errors.Add($"{where}: the summary must be one sentence, ending with a full stop or question mark");
        var words = WordCount(summary);
        if (words > MaxSummaryWords)
            errors.Add($"{where}: the summary has {words} words (keep it under {MaxSummaryWords + 1})");
    }

    private static int WordCount(string text) =>
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Count(w => w.Any(char.IsLetterOrDigit));

    /// <summary>The first list after the Steps heading.</summary>
    private static ListBlock? Steps(MarkdownDocument document)
    {
        var afterSteps = false;
        foreach (var block in document)
        {
            if (block is HeadingBlock heading)
                afterSteps = Prose.Of(heading.Inline).All.Trim() == "Steps";
            else if (afterSteps && block is ListBlock list)
                return list;
        }
        return null;
    }

    /// <summary>The text a reader sees in a block: all of it, the part outside <b>bold</b>, and each bold phrase. Code and HTML tags are left out.</summary>
    private sealed record Prose(string All, string Unbolded, IReadOnlyList<string> Bold)
    {
        public static Prose Of(ContainerInline? inline)
        {
            var all = new StringBuilder();
            var unbolded = new StringBuilder();
            var bold = new List<string>();
            Walk(inline, all, unbolded, bold);
            return new Prose(all.ToString(), unbolded.ToString(), bold);
        }

        private static void Walk(ContainerInline? container, StringBuilder all, StringBuilder? unbolded, List<string> bold)
        {
            for (var inline = container?.FirstChild; inline is not null; inline = inline.NextSibling)
            {
                switch (inline)
                {
                    case LiteralInline literal:
                        all.Append(literal.Content);
                        unbolded?.Append(literal.Content);
                        break;
                    case HtmlEntityInline entity:
                        all.Append(entity.Transcoded);
                        unbolded?.Append(entity.Transcoded);
                        break;
                    case LineBreakInline or CodeInline:
                        all.Append(' ');
                        unbolded?.Append(' ');
                        break;
                    case EmphasisInline { DelimiterCount: 2 } strong:
                        var text = new StringBuilder();
                        Walk(strong, text, null, bold);
                        bold.Add(text.ToString().Trim());
                        all.Append(text);
                        unbolded?.Append(' ');
                        break;
                    case AutolinkInline:
                        break;
                    case ContainerInline nested: // links, single emphasis
                        Walk(nested, all, unbolded, bold);
                        break;
                }
            }
        }
    }
}
