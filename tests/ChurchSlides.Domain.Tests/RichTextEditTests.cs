using ChurchSlides.Domain.Text;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>Model edits by plain-text offset (C2.3a): the editor's paste, copy and token insertion go through these.</summary>
public class RichTextEditTests
{
    private static readonly RunFormat Bold = new() { Bold = true };
    private static readonly RunFormat Red = new() { ColorHex = "#FF0000" };
    private static readonly Token Preacher = new VariableToken { Name = "preacher" };

    private static Paragraph P(params Inline[] inlines) => new() { Inlines = [.. inlines] };
    private static RichText Doc(params Paragraph[] paragraphs) => new() { Paragraphs = [.. paragraphs] };

    // ---- Normalize ----

    [Fact]
    public void SLD_021_normalize_merges_neighbouring_runs_with_equal_formatting()
    {
        var text = Doc(P(Run("Amazing ", Bold), Run("grace", Bold), Run(" how")));
        AssertRich(Doc(P(Run("Amazing grace", Bold), Run(" how"))), RichTextEdit.Normalize(text));
    }

    [Fact]
    public void SLD_021_normalize_keeps_runs_with_different_formatting_apart()
    {
        var text = Doc(P(Run("a", Bold), Run("b", Red), Run("c")));
        AssertRich(text, RichTextEdit.Normalize(text));
    }

    [Fact]
    public void SLD_021_normalize_drops_empty_runs_and_merges_across_them()
    {
        var text = Doc(P(Run("a"), Run("", Bold), Run("b")));
        AssertRich(Doc(P(Run("ab"))), RichTextEdit.Normalize(text));
    }

    [Fact]
    public void SLD_021_normalize_treats_a_format_with_nothing_set_as_no_format()
    {
        var text = Doc(P(Run("a", RunFormat.None), Run("b")));
        AssertRich(Doc(P(Run("ab"))), RichTextEdit.Normalize(text));
    }

    [Fact]
    public void SLD_027_normalize_turns_markup_in_a_text_run_into_a_token_with_the_runs_format()
    {
        var text = Doc(P(Run("Preacher: {{preacher}}!", Bold)));
        AssertRich(Doc(P(Run("Preacher: ", Bold), Tok(Preacher, Bold), Run("!", Bold))), RichTextEdit.Normalize(text));
    }

    [Fact]
    public void SLD_027_normalize_keeps_neighbouring_tokens_with_equal_formatting_apart()
    {
        var text = Doc(P(Tok(Preacher), Tok(Preacher)));
        AssertRich(text, RichTextEdit.Normalize(text));
    }

    [Fact]
    public void SLD_021_normalize_makes_a_lone_empty_paragraph_empty_but_keeps_empty_paragraphs_among_others()
    {
        Assert.Same(RichText.Empty, RichTextEdit.Normalize(Doc(P(Run("")))));
        Assert.Same(RichText.Empty, RichTextEdit.Normalize(Doc(P())));
        var withGap = Doc(P(Run("a")), P(), P(Run("b")));
        AssertRich(withGap, RichTextEdit.Normalize(withGap));
    }

    // ---- Length and Slice ----

    [Fact]
    public void SLD_021_length_counts_paragraph_breaks_and_token_markup()
    {
        Assert.Equal(0, RichTextEdit.Length(RichText.Empty));
        Assert.Equal("ab\n{{preacher}}".Length, RichTextEdit.Length(Doc(P(Run("ab")), P(Tok(Preacher)))));
    }

    [Fact]
    public void SLD_021_slice_inside_a_run_keeps_its_format()
    {
        var text = Doc(P(Run("Amazing grace", Bold)));
        AssertRich(Doc(P(Run("zing", Bold))), RichTextEdit.Slice(text, 3, 7));
    }

    [Fact]
    public void SLD_021_slice_across_paragraphs_keeps_the_break()
    {
        var text = Doc(P(Run("ab")), P(Run("cd", Red)));
        AssertRich(Doc(P(Run("b")), P(Run("c", Red))), RichTextEdit.Slice(text, 1, 4));
    }

    [Fact]
    public void SLD_021_slice_of_just_a_paragraph_break_is_two_empty_paragraphs()
    {
        var text = Doc(P(Run("ab")), P(Run("cd")));
        AssertRich(Doc(P(), P()), RichTextEdit.Slice(text, 2, 3));
    }

    [Fact]
    public void SLD_027_slice_through_a_token_takes_it_whole()
    {
        var text = Doc(P(Run("x"), Tok(Preacher, Bold), Run("y")));
        AssertRich(Doc(P(Tok(Preacher, Bold))), RichTextEdit.Slice(text, 3, 5));
        AssertRich(Doc(P(Run("x"), Tok(Preacher, Bold))), RichTextEdit.Slice(text, 0, 2));
    }

    [Fact]
    public void SLD_021_slice_of_empty_is_one_empty_paragraph()
    {
        AssertRich(Doc(P()), RichTextEdit.Slice(RichText.Empty, 0, 0));
    }

    // ---- ExpandToTokens ----

    [Fact]
    public void VAR_006_expand_to_tokens_widens_a_range_that_touches_a_token_to_the_whole_token()
    {
        var text = Doc(P(Run("x"), Tok(Preacher), Run("y"))); // token at 1..13
        Assert.Equal((1, 13), RichTextEdit.ExpandToTokens(text, 3, 5));
        Assert.Equal((0, 13), RichTextEdit.ExpandToTokens(text, 0, 2));
        Assert.Equal((0, 1), RichTextEdit.ExpandToTokens(text, 0, 1));
    }

    [Fact]
    public void SLD_027_expand_to_tokens_moves_a_caret_inside_a_token_to_the_nearer_edge()
    {
        var text = Doc(P(Run("x"), Tok(Preacher), Run("y"))); // token at 1..13
        Assert.Equal((1, 1), RichTextEdit.ExpandToTokens(text, 3, 3));
        Assert.Equal((13, 13), RichTextEdit.ExpandToTokens(text, 10, 10));
    }

    // ---- Splice ----

    [Fact]
    public void SLD_021_splice_inserts_two_paragraphs_into_the_middle_of_a_formatted_run()
    {
        var text = Doc(P(Run("Amazing grace", Bold)));
        var fragment = Doc(P(Run("X")), P(Run("Y", Red)));
        AssertRich(
            Doc(P(Run("Amaz", Bold), Run("X")), P(Run("Y", Red), Run("ing grace", Bold))),
            RichTextEdit.Splice(text, 4, 4, fragment));
    }

    [Fact]
    public void SLD_021_splice_replaces_a_range_across_paragraphs()
    {
        var text = Doc(P(Run("ab")), P(Run("cd")));
        AssertRich(Doc(P(Run("aZd"))), RichTextEdit.Splice(text, 1, 4, Doc(P(Run("Z")))));
    }

    [Fact]
    public void SLD_021_splice_with_an_empty_fragment_deletes_and_normalizes()
    {
        var text = Doc(P(Run("a", Bold), Run("b")), P(Run("c", Bold)));
        AssertRich(Doc(P(Run("ac", Bold))), RichTextEdit.Splice(text, 1, 3, RichText.Empty));
        Assert.Same(RichText.Empty, RichTextEdit.Splice(text, 0, RichTextEdit.Length(text), RichText.Empty));
    }

    [Fact]
    public void SLD_027_splice_inside_a_token_never_duplicates_or_cuts_it()
    {
        var text = Doc(P(Run("x"), Tok(Preacher), Run("y")));
        AssertRich(Doc(P(Run("x!"), Tok(Preacher), Run("y"))), RichTextEdit.Splice(text, 3, 3, Doc(P(Run("!")))));
        AssertRich(Doc(P(Run("x!y"))), RichTextEdit.Splice(text, 3, 5, Doc(P(Run("!")))));
    }

    [Fact]
    public void SLD_021_splice_into_empty_gives_the_fragment()
    {
        var fragment = Doc(P(Run("a", Bold)), P(Tok(Preacher)));
        AssertRich(fragment, RichTextEdit.Splice(RichText.Empty, 0, 0, fragment));
    }

    // ---- Format ----

    private static RunFormat? MakeBold(RunFormat? f) => (f ?? RunFormat.None) with { Bold = true };

    [Fact]
    public void SLD_021_format_splits_runs_at_the_range_edges_and_changes_only_inside()
    {
        // "Amazing " 0-8, "grace" 8-13 (italic), " how sweet" 13-23. Bold 4..16.
        var italic = new RunFormat { Italic = true };
        var text = Doc(P(Run("Amazing "), Run("grace", italic), Run(" how sweet")));
        AssertRich(
            Doc(P(Run("Amaz"), Run("ing ", Bold), Run("grace", new RunFormat { Bold = true, Italic = true }), Run(" ho", Bold), Run("w sweet"))),
            RichTextEdit.Format(text, 4, 16, MakeBold));
    }

    [Fact]
    public void SLD_021_format_across_paragraphs_changes_each_part()
    {
        var text = Doc(P(Run("first line")), P(Run("second")));
        AssertRich(
            Doc(P(Run("first "), Run("line", Bold)), P(Run("sec", Bold), Run("ond"))),
            RichTextEdit.Format(text, 6, 14, MakeBold));
    }

    [Fact]
    public void VAR_006_format_touching_part_of_a_token_formats_the_whole_token()
    {
        // "Preacher: " 0-10, token 10-22. Recolor 12..16.
        var text = Doc(P(Run("Preacher: "), Tok(Preacher)));
        AssertRich(
            Doc(P(Run("Preacher: "), Tok(Preacher, Red))),
            RichTextEdit.Format(text, 12, 16, f => (f ?? RunFormat.None) with { ColorHex = "#FF0000" }));
    }

    [Fact]
    public void TPL_025_format_to_nothing_clears_and_merges_with_the_neighbours()
    {
        var text = Doc(P(Run("a"), Run("b", Bold), Tok(Preacher, Red), Run("c")));
        AssertRich(Doc(P(Run("ab"), Tok(Preacher), Run("c"))), RichTextEdit.Format(text, 0, 14, _ => null));
    }

    [Fact]
    public void SLD_021_format_of_an_empty_range_changes_nothing()
    {
        var text = Doc(P(Run("abc")));
        AssertRich(text, RichTextEdit.Format(text, 1, 1, MakeBold));
    }

    // ---- KeepBoldItalic ----

    [Fact]
    public void TPL_024_keep_bold_italic_drops_font_size_and_color_and_keeps_unset_as_unset()
    {
        var full = new RunFormat { FontFamily = "Calibri", FontSize = 0.042, ColorHex = "#000000", Bold = true };
        var text = Doc(
            P(Run("a", full), Tok(Preacher, new RunFormat { Italic = false, ColorHex = "#FFFFFF" })),
            P(Run("b", new RunFormat { FontSize = 0.05 }), Run("c")));
        AssertRich(
            Doc(P(Run("a", Bold), Tok(Preacher, new RunFormat { Italic = false })), P(Run("bc"))),
            RichTextEdit.KeepBoldItalic(text));
    }

    // ---- FromPlainText ----

    [Theory]
    [InlineData("a\r\nb\nc\rd")]
    [InlineData("a\nb\nc\nd")]
    public void SLD_021_from_plain_text_makes_a_paragraph_per_line_whatever_the_line_endings(string plain)
    {
        AssertRich(Doc(P(Run("a")), P(Run("b")), P(Run("c")), P(Run("d"))), RichTextEdit.FromPlainText(plain));
    }

    [Fact]
    public void SLD_027_from_plain_text_reads_markup_as_tokens_and_keeps_empty_lines()
    {
        AssertRich(
            Doc(P(Run("Preacher: "), Tok(Preacher)), P(), P(Run("{{not a token}}"))),
            RichTextEdit.FromPlainText("Preacher: {{preacher}}\n\n{{not a token}}"));
    }

    [Fact]
    public void SLD_021_from_plain_text_of_nothing_is_empty()
    {
        Assert.Same(RichText.Empty, RichTextEdit.FromPlainText(""));
    }
}
