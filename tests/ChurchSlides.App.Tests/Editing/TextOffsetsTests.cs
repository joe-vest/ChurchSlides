using System.Windows.Documents;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Text;
using ChurchSlides.Rendering.Tests;
using static ChurchSlides.App.Tests.Editing.EditorSamples;
using WpfParagraph = System.Windows.Documents.Paragraph;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>Editor positions in the same offsets as RichTextEdit (C2.3a).</summary>
public class TextOffsetsTests
{
    private static FlowDocument Doc(RichText text) =>
        FlowConverter.ToDocument(text, All[0].Defaults, PlainBox, CanvasHeight);

    [Fact]
    public void SLD_021_every_offset_outside_a_token_maps_to_a_pointer_and_back() => Sta.Run(() =>
    {
        foreach (var sample in All.Append(new EditorSample("random", RandomDocument(7), All[0].Defaults)))
        {
            var doc = Doc(sample.Text);
            var inside = TokenInteriors(sample.Text);
            for (var offset = 0; offset <= RichTextEdit.Length(sample.Text); offset++)
            {
                if (inside.Contains(offset)) continue;
                Assert.True(offset == TextOffsets.Offset(doc, TextOffsets.PointerAt(doc, offset)), $"{sample.Name}: {offset}");
            }
        }
    });

    [Fact]
    public void SLD_027_an_offset_inside_a_token_gives_its_nearer_edge() => Sta.Run(() =>
    {
        var text = new RichText { Paragraphs = [P(T("x"), Tok("{{preacher}}"), T("y"))] }; // token at 1..13
        var doc = Doc(text);
        Assert.Equal(1, TextOffsets.Offset(doc, TextOffsets.PointerAt(doc, 3)));
        Assert.Equal(13, TextOffsets.Offset(doc, TextOffsets.PointerAt(doc, 10)));
    });

    [Fact]
    public void SLD_021_offsets_count_through_spans_and_line_breaks() => Sta.Run(() =>
    {
        var paragraph = new WpfParagraph();
        paragraph.Inlines.Add(new Span(new Run("ab")));
        paragraph.Inlines.Add(new LineBreak());
        var last = new Run("cd");
        paragraph.Inlines.Add(last);
        var doc = new FlowDocument(paragraph);

        Assert.Equal(4, TextOffsets.Offset(doc, last.ContentStart.GetPositionAtOffset(1)));
        Assert.Equal(4, TextOffsets.Offset(doc, TextOffsets.PointerAt(doc, 4)));
        Assert.Equal(1, TextOffsets.Offset(doc, TextOffsets.PointerAt(doc, 1)));
    });

    [Fact]
    public void SLD_021_a_boundary_between_runs_is_the_end_of_the_earlier_run() => Sta.Run(() =>
    {
        var doc = Doc(new RichText { Paragraphs = [P(T("ab", new RunFormat { Bold = true }), T("cd"))] });
        var pointer = TextOffsets.PointerAt(doc, 2);
        Assert.Equal("b", pointer.GetTextInRun(LogicalDirection.Backward)[^1..]);
        Assert.Equal(TextPointerContext.ElementEnd, pointer.GetPointerContext(LogicalDirection.Forward));
    });

    private static HashSet<int> TokenInteriors(RichText text)
    {
        var inside = new HashSet<int>();
        var position = 0;
        foreach (var paragraph in text.Paragraphs)
        {
            foreach (var inline in paragraph.Inlines)
            {
                var length = inline is TokenRun t ? t.Token.ToMarkup().Length : ((TextRun)inline).Text.Length;
                if (inline is TokenRun)
                {
                    for (var i = position + 1; i < position + length; i++) inside.Add(i);
                }
                position += length;
            }
            position++;
        }
        return inside;
    }
}
