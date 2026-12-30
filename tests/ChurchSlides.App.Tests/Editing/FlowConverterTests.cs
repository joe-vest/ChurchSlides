using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using ChurchSlides.Rendering.Tests;
using static ChurchSlides.App.Tests.Editing.EditorSamples;
using WpfParagraph = System.Windows.Documents.Paragraph;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>RichText ⇄ FlowDocument (C2.3a, D-3), rewritten test-first from the C0.3 spike.</summary>
public class FlowConverterTests
{
    private static readonly TextDefaults Defaults = All[0].Defaults;

    private static void AssertRich(RichText expected, RichText actual) =>
        Assert.Equal(RichTextJson.Serialize(expected), RichTextJson.Serialize(actual));

    /// <summary>Through a RichTextBox, as the editor will hold it.</summary>
    private static RichText RoundTrip(RichText text, TextDefaults defaults)
    {
        var editor = new RichTextBox { Document = FlowConverter.ToDocument(text, defaults, PlainBox, CanvasHeight) };
        return FlowConverter.ToModel(editor.Document, CanvasHeight);
    }

    private static FlowDocument DocOf(params Block[] blocks)
    {
        var doc = FlowConverter.ToDocument(RichText.Empty, Defaults, PlainBox, CanvasHeight);
        doc.Blocks.Clear();
        doc.Blocks.AddRange(blocks);
        return doc;
    }

    [Fact]
    public void SLD_021_the_nine_samples_round_trip_unchanged() => Sta.Run(() =>
    {
        foreach (var sample in All)
            AssertRich(sample.Text, RoundTrip(sample.Text, sample.Defaults));
    });

    [Fact]
    public void SLD_021_five_hundred_random_documents_round_trip_unchanged() => Sta.Run(() =>
    {
        for (var seed = 1; seed <= 500; seed++)
        {
            var text = RandomDocument(seed);
            Assert.True(RichTextJson.Serialize(text) == RichTextJson.Serialize(RoundTrip(text, Defaults)), $"seed {seed}");
        }
    });

    [Fact]
    public void SLD_021_empty_round_trips_as_one_empty_paragraph_in_the_editor() => Sta.Run(() =>
    {
        var doc = FlowConverter.ToDocument(RichText.Empty, Defaults, PlainBox, CanvasHeight);
        Assert.Single(doc.Blocks);
        Assert.Same(RichText.Empty, FlowConverter.ToModel(doc, CanvasHeight));
    });

    [Fact]
    public void TPL_024_template_defaults_go_on_the_document_and_unset_stays_unset_on_runs() => Sta.Run(() =>
    {
        var defaults = new TextDefaults { FontFamily = "Georgia", FontSizeRelative = 0.08, ColorHex = "#FFD54F", Bold = true, HAlign = HorizontalAlign.Left };
        var text = new RichText { Paragraphs = [P(T("plain"), T(" italic", new RunFormat { Italic = true }))] };
        var doc = FlowConverter.ToDocument(text, defaults, PlainBox, CanvasHeight);

        Assert.Equal("Georgia", doc.FontFamily.Source);
        Assert.Equal(0.08 * CanvasHeight, doc.FontSize, 6);
        Assert.Equal(FontWeights.Bold, doc.FontWeight);
        Assert.Equal(TextAlignment.Left, doc.TextAlignment);
        var plain = (Run)((WpfParagraph)doc.Blocks.FirstBlock).Inlines.FirstInline;
        foreach (var property in new[] { TextElement.FontFamilyProperty, TextElement.FontSizeProperty, TextElement.ForegroundProperty, TextElement.FontWeightProperty, TextElement.FontStyleProperty })
            Assert.Equal(DependencyProperty.UnsetValue, plain.ReadLocalValue(property));

        AssertRich(text, FlowConverter.ToModel(doc, CanvasHeight));
    });

    [Fact]
    public void SLD_023_the_boxs_alignment_and_line_spacing_override_the_template() => Sta.Run(() =>
    {
        var box = PlainBox with { HAlign = HorizontalAlign.Right, LineSpacing = 1.5 };
        var doc = FlowConverter.ToDocument(new RichText { Paragraphs = [P(T("a"))] }, Defaults, box, CanvasHeight);

        Assert.Equal(TextAlignment.Right, doc.TextAlignment);
        Assert.Equal(LineStackingStrategy.BlockLineHeight, doc.LineStackingStrategy);
        Assert.Equal(Defaults.FontSizeRelative * CanvasHeight * new FontFamily(Defaults.FontFamily).LineSpacing * 1.5, doc.LineHeight, 6);
    });

    /// <summary>F24: a reading starts with a small verse number; its lines must not run together.</summary>
    [Fact]
    public void SLD_023_line_spacing_follows_the_largest_run_not_the_first_one() => Sta.Run(() =>
    {
        var text = new RichText { Paragraphs = [P(T("1", new RunFormat { FontSize = 0.02 }), T(" The LORD is my shepherd"))] };
        var doc = FlowConverter.ToDocument(text, Defaults, PlainBox with { LineSpacing = 1.2 }, CanvasHeight);

        Assert.Equal(Defaults.FontSizeRelative * CanvasHeight * new FontFamily(Defaults.FontFamily).LineSpacing * 1.2, doc.LineHeight, 6);
    });

    [Fact]
    public void SLD_027_tokens_are_shaded_runs_tagged_with_their_token() => Sta.Run(() =>
    {
        var token = Tok("{{preacher}}");
        var doc = FlowConverter.ToDocument(new RichText { Paragraphs = [P(token, Tok("{{preacher}}"))] }, Defaults, PlainBox, CanvasHeight);
        var runs = ((WpfParagraph)doc.Blocks.FirstBlock).Inlines.Cast<Run>().ToList();

        Assert.Equal(2, runs.Count);
        Assert.All(runs, r => Assert.Equal(token.Token, FlowConverter.TokenOf(r)));
        Assert.All(runs, r => Assert.NotNull(r.Background));
        Assert.NotSame(runs[0].Background, runs[1].Background); // so the control doesn't merge them
    });

    [Fact]
    public void SLD_021_bold_from_a_span_or_the_paragraph_reads_as_bold_on_the_run() => Sta.Run(() =>
    {
        var span = new Span(new Run("span")) { FontWeight = FontWeights.Bold };
        var paragraph = new WpfParagraph(new Run("para")) { FontStyle = FontStyles.Italic };
        var doc = DocOf(new WpfParagraph(span), paragraph);

        AssertRich(
            new RichText { Paragraphs = [P(T("span", new RunFormat { Bold = true })), P(T("para", new RunFormat { Italic = true }))] },
            FlowConverter.ToModel(doc, CanvasHeight));
    });

    [Fact]
    public void SLD_021b_a_line_break_from_shift_enter_is_a_newline_within_the_paragraph() => Sta.Run(() =>
    {
        var paragraph = new WpfParagraph();
        paragraph.Inlines.Add(new Run("first"));
        paragraph.Inlines.Add(new LineBreak());
        paragraph.Inlines.Add(new Run("second"));

        AssertRich(new RichText { Paragraphs = [P(T("first\nsecond"))] }, FlowConverter.ToModel(DocOf(paragraph), CanvasHeight));
    });

    [Fact]
    public void SLD_021b_a_line_break_round_trips_through_the_editor() => Sta.Run(() =>
    {
        var bold = new RunFormat { Bold = true };
        var text = new RichText
        {
            Paragraphs =
            [
                P(T("one\ntwo", bold), Tok("{{preacher}}"), T("\n\nthree")),
                new Domain.Text.Paragraph { Inlines = [T("item\nmore")], List = ListKind.Bullet, Indent = 1 },
            ],
        };
        var doc = FlowConverter.ToDocument(text, Defaults, PlainBox, CanvasHeight);

        Assert.Equal(4, FlowConverter.AllParagraphs(doc.Blocks).Sum(p => TextOffsets.Leaves(p.Inlines).OfType<LineBreak>().Count()));
        AssertRich(text, RoundTrip(text, Defaults));
    });

    [Fact]
    public void SLD_027_two_neighbouring_tokens_merged_by_the_control_stay_two_tokens() => Sta.Run(() =>
    {
        var bold = new RunFormat { Bold = true };
        var merged = new Run("{{preacher}}{{preacher}}") { Tag = Tok("{{preacher}}").Token, FontWeight = FontWeights.Bold };

        AssertRich(
            new RichText { Paragraphs = [P(Tok("{{preacher}}", bold), Tok("{{preacher}}", bold))] },
            FlowConverter.ToModel(DocOf(new WpfParagraph(merged)), CanvasHeight));
    });

    [Fact]
    public void SLD_027_a_token_whose_markup_was_broken_reads_as_text() => Sta.Run(() =>
    {
        var edited = new Run("{{preacher}") { Tag = Tok("{{preacher}}").Token };
        AssertRich(new RichText { Paragraphs = [P(T("{{preacher}"))] }, FlowConverter.ToModel(DocOf(new WpfParagraph(edited)), CanvasHeight));
    });

    [Fact]
    public void SLD_027_pasted_markup_in_a_plain_run_reads_as_a_token() => Sta.Run(() =>
    {
        var run = new Run("By {{show.authors}}");
        AssertRich(new RichText { Paragraphs = [P(T("By "), Tok("{{show.authors}}"))] }, FlowConverter.ToModel(DocOf(new WpfParagraph(run)), CanvasHeight));
    });
}
