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
    /// with equal formatting merged, a format with nothing set stored as none, and a lone empty paragraph as
    /// <see cref="RichText.Empty"/>. Tokens are never merged.
    /// </summary>
    public static RichText Normalize(RichText text)
    {
        var paragraphs = text.Paragraphs.Select(p => new Paragraph { Inlines = NormalizeInlines(p.Inlines) }).ToImmutableArray();
        return paragraphs is [{ Inlines.Length: 0 }] or [] ? RichText.Empty : new RichText { Paragraphs = paragraphs };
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
                paragraphs.Add(new Paragraph { Inlines = inlines.ToImmutable() });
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

    /// <summary>Replaces the text between two offsets (widened to whole tokens) with a fragment, and normalizes.</summary>
    public static RichText Splice(RichText text, int start, int end, RichText fragment)
    {
        (start, end) = ExpandToTokens(text, start, end);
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

    /// <summary>Only bold and italic kept on every run (S3-1, owner 2026-11-29): font, size and color come from the Template (TPL-024).</summary>
    public static RichText KeepBoldItalic(RichText text) => Normalize(text with
    {
        Paragraphs = [.. text.Paragraphs.Select(p => p with
        {
            Inlines = [.. p.Inlines.Select(i => i with
            {
                Format = i.Format is { } f ? new RunFormat { Bold = f.Bold, Italic = f.Italic } : null,
            })],
        })],
    });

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

    /// <summary>The second fragment carries on the first one's last paragraph.</summary>
    private static RichText Concat(RichText a, RichText b)
    {
        var first = ParagraphsOf(a);
        var second = ParagraphsOf(b);
        var joined = new Paragraph { Inlines = [.. first[^1].Inlines, .. second[0].Inlines] };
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
