using System.Collections.Immutable;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Domain.Text;

/// <summary>
/// Edits on <see cref="RichText"/> by offset in its plain text (paragraphs joined by <c>\n</c>, tokens as their
/// markup, the same as <see cref="RichText.ToPlainText"/>). The editor's copy, paste and token insertion go through
/// these, so the control's own clipboard handling can't mangle tokens or formatting (C2.3, D-3).
/// </summary>
public static class RichTextEdit
{
    /// <summary>
    /// The model's normal form: token markup in text runs read as tokens, empty runs dropped, neighbouring text runs
    /// with equal formatting merged, a format with nothing set stored as none, indent clamped to 0..4 with a list
    /// paragraph at 1 or more (SLD-024), and a lone empty plain paragraph as <see cref="RichText.Empty"/>. Tokens are
    /// never merged.
    /// </summary>
    public static RichText Normalize(RichText text)
    {
        var paragraphs = text.Paragraphs.Select(p => p with
        {
            Inlines = NormalizeInlines(p.Inlines),
            Indent = p.ClampedIndent(),
        }).ToImmutableArray();
        return paragraphs is [{ Inlines.Length: 0, List: null, Indent: 0 }] or [] ? RichText.Empty : new RichText { Paragraphs = paragraphs };
    }

    public static int Length(RichText text)
    {
        var paragraphs = ParagraphsOf(text);
        return paragraphs.Sum(ParagraphLength) + paragraphs.Length - 1;
    }

    /// <summary>The part of the text between two offsets, as a fragment. A token partly inside is taken whole.</summary>
    public static RichText Slice(RichText text, int start, int end)
    {
        (start, end) = Clamp(text, start, end);
        var paragraphs = ImmutableArray.CreateBuilder<Paragraph>();
        var position = 0;
        foreach (var paragraph in ParagraphsOf(text))
        {
            var length = ParagraphLength(paragraph);
            if (position <= end && position + length >= start)
            {
                var inlines = ImmutableArray.CreateBuilder<Inline>();
                var at = position;
                foreach (var inline in paragraph.Inlines)
                {
                    var inlineLength = InlineLength(inline);
                    var from = Math.Max(start, at) - at;
                    var to = Math.Min(end, at + inlineLength) - at;
                    if (to > from)
                        inlines.Add(inline is TextRun run ? run with { Text = run.Text[from..to] } : inline);
                    at += inlineLength;
                }
                paragraphs.Add(paragraph with { Inlines = inlines.ToImmutable() });
            }
            position += length + 1;
        }
        return new RichText { Paragraphs = paragraphs.ToImmutable() };
    }

    /// <summary>
    /// A range widened so no token is cut (VAR-006: formatting a range that touches a token formats the whole token).
    /// A caret (empty range) inside a token moves to the token's nearer edge.
    /// </summary>
    public static (int Start, int End) ExpandToTokens(RichText text, int start, int end)
    {
        (start, end) = Clamp(text, start, end);
        var caret = start == end;
        foreach (var (tokenStart, tokenEnd) in TokenSpans(text))
        {
            if (caret)
            {
                if (start > tokenStart && start < tokenEnd)
                    return start - tokenStart <= tokenEnd - start ? (tokenStart, tokenStart) : (tokenEnd, tokenEnd);
                continue;
            }
            if (start > tokenStart && start < tokenEnd) start = tokenStart;
            if (end > tokenStart && end < tokenEnd) end = tokenEnd;
        }
        return (start, end);
    }

    /// <summary>
    /// Replaces the text between two offsets (widened to whole tokens) with a fragment, and normalizes. The first line
    /// keeps the target paragraph's list and indent; the fragment's other lines keep theirs, except that plain lines
    /// (no list, no indent) take the target's, so splitting a list paragraph or pasting plain lines into one carries
    /// the list on (SLD-024).
    /// </summary>
    public static RichText Splice(RichText text, int start, int end, RichText fragment)
    {
        (start, end) = ExpandToTokens(text, start, end);
        var target = ParagraphsOf(text)[ParagraphRange(text, start, start).First];
        fragment = fragment with
        {
            Paragraphs = [.. ParagraphsOf(fragment).Select(p => p is { List: null, Indent: 0 } ? p with { List = target.List, Indent = target.Indent } : p)],
        };
        var joined = Concat(Concat(Slice(text, 0, start), fragment), Slice(text, end, Length(text)));
        return Normalize(joined);
    }

    /// <summary>
    /// Changes the format of everything between two offsets (widened to whole tokens, VAR-006), splitting runs at the
    /// edges, and normalizes. The editor's toolbar formats through this (C2.3b).
    /// </summary>
    public static RichText Format(RichText text, int start, int end, Func<RunFormat?, RunFormat?> change)
    {
        (start, end) = ExpandToTokens(text, start, end);
        if (start == end) return text;
        var middle = Slice(text, start, end);
        middle = middle with
        {
            Paragraphs = [.. middle.Paragraphs.Select(p => p with { Inlines = [.. p.Inlines.Select(i => i with { Format = change(i.Format) })] })],
        };
        return Normalize(Concat(Concat(Slice(text, 0, start), middle), Slice(text, end, Length(text))));
    }

    /// <summary>
    /// Only bold, italic and underline kept on every run (S3-1, owner 2026-11-29; C3.1L decision 10): font, size and
    /// color come from the Template (TPL-024). Lists and indent stay.
    /// </summary>
    public static RichText KeepEmphasis(RichText text) => Normalize(text with
    {
        Paragraphs = [.. text.Paragraphs.Select(p => p with
        {
            Inlines = [.. p.Inlines.Select(i => i with
            {
                Format = i.Format is { } f ? new RunFormat { Bold = f.Bold, Italic = f.Italic, Underline = f.Underline } : null,
            })],
        })],
    });

    /// <summary>
    /// The first and last paragraph (by index) a range touches. A selection that ends at the very start of a paragraph
    /// doesn't touch it. Offsets as in <see cref="Slice"/>; an empty text has one paragraph.
    /// </summary>
    public static (int First, int Last) ParagraphRange(RichText text, int start, int end)
    {
        (start, end) = Clamp(text, start, end);
        var paragraphs = ParagraphsOf(text);
        int first = -1, last = 0, position = 0;
        for (var i = 0; i < paragraphs.Length; i++)
        {
            var length = ParagraphLength(paragraphs[i]);
            if (first < 0 && start <= position + length) first = i;
            if (end >= position && (end > position || end == start)) last = i;
            position += length + 1;
        }
        return (first, Math.Max(first, last));
    }

    /// <summary>
    /// Makes every paragraph the range touches a list of one kind, or no list (null), keeping the indent. A paragraph
    /// at indent 0 joining a list moves to 1 (SLD-024).
    /// </summary>
    public static RichText SetList(RichText text, int start, int end, ListKind? kind) =>
        ChangeParagraphs(text, start, end, p => p with { List = kind });

    /// <summary>Indents every paragraph the range touches by a number of levels, within 0..4 and never below 1 for a list (SLD-024).</summary>
    public static RichText ChangeIndent(RichText text, int start, int end, int delta) =>
        ChangeParagraphs(text, start, end, p => p with { Indent = p.Indent + delta });

    /// <summary>Changes the touched paragraphs; <see cref="Normalize"/> then clamps their indent.</summary>
    private static RichText ChangeParagraphs(RichText text, int start, int end, Func<Paragraph, Paragraph> change)
    {
        var (first, last) = ParagraphRange(text, start, end);
        var paragraphs = ParagraphsOf(text);
        return Normalize(new RichText { Paragraphs = [.. paragraphs.Select((p, i) => i >= first && i <= last ? change(p) : p)] });
    }

    /// <summary>A paragraph per line (any line ending), with <c>{{...}}</c> markup read as tokens.</summary>
    public static RichText FromPlainText(string text)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        return Normalize(new RichText { Paragraphs = [.. lines.Select(line => new Paragraph { Inlines = TokenMarkup.Parse(line) })] });
    }

    private static ImmutableArray<Inline> NormalizeInlines(ImmutableArray<Inline> inlines)
    {
        var merged = new List<Inline>();
        foreach (var inline in inlines.SelectMany(Expand))
        {
            if (inline is TextRun run && merged.Count > 0 && merged[^1] is TextRun last && last.Format == run.Format)
                merged[^1] = last with { Text = last.Text + run.Text };
            else
                merged.Add(inline);
        }
        return [.. merged];

        static IEnumerable<Inline> Expand(Inline inline)
        {
            var format = inline.Format == RunFormat.None ? null : inline.Format;
            return inline is TextRun run
                ? TokenMarkup.Parse(run.Text).Select(i => i with { Format = format })
                : [inline with { Format = format }];
        }
    }

    /// <summary>The second fragment carries on the first one's last paragraph, which keeps its list and indent.</summary>
    private static RichText Concat(RichText a, RichText b)
    {
        var first = ParagraphsOf(a);
        var second = ParagraphsOf(b);
        var joined = first[^1] with { Inlines = [.. first[^1].Inlines, .. second[0].Inlines] };
        return new RichText { Paragraphs = [.. first[..^1], joined, .. second[1..]] };
    }

    private static IEnumerable<(int Start, int End)> TokenSpans(RichText text)
    {
        var position = 0;
        foreach (var paragraph in ParagraphsOf(text))
        {
            foreach (var inline in paragraph.Inlines)
            {
                var length = InlineLength(inline);
                if (inline is TokenRun) yield return (position, position + length);
                position += length;
            }
            position++;
        }
    }

    private static (int Start, int End) Clamp(RichText text, int start, int end)
    {
        var length = Length(text);
        start = Math.Clamp(start, 0, length);
        return (start, Math.Clamp(end, start, length));
    }

    /// <summary>Empty has no paragraphs; for offsets it is one empty paragraph.</summary>
    private static ImmutableArray<Paragraph> ParagraphsOf(RichText text) =>
        text.Paragraphs.IsDefaultOrEmpty ? [new Paragraph()] : text.Paragraphs;

    private static int ParagraphLength(Paragraph paragraph) => paragraph.Inlines.Sum(InlineLength);

    private static int InlineLength(Inline inline) => inline switch
    {
        TextRun run => run.Text.Length,
        TokenRun token => token.Token.ToMarkup().Length,
        _ => 0,
    };
}
