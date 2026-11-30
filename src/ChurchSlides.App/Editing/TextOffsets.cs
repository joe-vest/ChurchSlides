using System.Windows.Documents;
using WpfInline = System.Windows.Documents.Inline;
using WpfParagraph = System.Windows.Documents.Paragraph;

namespace ChurchSlides.App.Editing;

/// <summary>
/// Positions in a <see cref="FlowDocument"/> as offsets in the model's plain text (paragraphs joined by <c>\n</c>,
/// tokens as their markup), the same offsets as <see cref="Domain.Text.RichTextEdit"/>. A LineBreak counts as one,
/// since it becomes a paragraph break in the model.
/// </summary>
public static class TextOffsets
{
    public static int Offset(FlowDocument doc, TextPointer target)
    {
        var offset = 0;
        var first = true;
        foreach (var paragraph in FlowConverter.AllParagraphs(doc.Blocks))
        {
            if (!first) offset++;
            first = false;
            if (target.CompareTo(paragraph.ContentEnd) > 0)
            {
                offset += Length(paragraph);
                continue;
            }
            foreach (var leaf in Leaves(paragraph.Inlines))
            {
                if (target.CompareTo(leaf.ElementEnd) >= 0)
                {
                    offset += LeafLength(leaf);
                    continue;
                }
                if (leaf is Run run && target.CompareTo(run.ContentStart) > 0)
                    offset += run.ContentStart.GetOffsetToPosition(target);
                return offset;
            }
            return offset;
        }
        return offset;
    }

    /// <summary>
    /// The position at an offset. At a boundary between inlines it is the end of the earlier one (where typing carries
    /// on its formatting). An offset inside a token gives the token's nearer edge.
    /// </summary>
    public static TextPointer PointerAt(FlowDocument doc, int offset)
    {
        TextPointer? last = null;
        foreach (var paragraph in FlowConverter.AllParagraphs(doc.Blocks))
        {
            last = paragraph.ContentEnd;
            var length = Length(paragraph);
            if (offset > length)
            {
                offset -= length + 1;
                continue;
            }
            if (offset <= 0) return paragraph.ContentStart;
            foreach (var leaf in Leaves(paragraph.Inlines))
            {
                var leafLength = LeafLength(leaf);
                if (offset <= leafLength)
                {
                    if (leaf is Run run && FlowConverter.TokenOf(run) is null)
                        return run.ContentStart.GetPositionAtOffset(offset);
                    return offset * 2 < leafLength ? leaf.ElementStart : leaf.ElementEnd;
                }
                offset -= leafLength;
            }
            return paragraph.ContentEnd;
        }
        return last ?? doc.ContentEnd;
    }

    /// <summary>Leaf inlines in order, Spans opened.</summary>
    public static IEnumerable<WpfInline> Leaves(InlineCollection inlines)
    {
        foreach (var inline in inlines)
        {
            if (inline is Span span)
            {
                foreach (var child in Leaves(span.Inlines)) yield return child;
            }
            else
            {
                yield return inline;
            }
        }
    }

    private static int Length(WpfParagraph paragraph) => Leaves(paragraph.Inlines).Sum(LeafLength);

    private static int LeafLength(WpfInline leaf) => leaf switch
    {
        Run run => run.Text.Length,
        LineBreak => 1,
        _ => 0,
    };
}
