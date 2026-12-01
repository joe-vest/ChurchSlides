using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>Lists, indent and underline in the text model (C3.1La: SLD-024, SLD-021a, TPL-025).</summary>
public class ListAndUnderlineTests
{
    private static readonly RunFormat Underlined = new() { Underline = true };

    private static Paragraph P(string text, ListKind? list = null, int indent = 0) =>
        new() { Inlines = text.Length == 0 ? [] : [Run(text)], List = list, Indent = indent };

    private static RichText Doc(params Paragraph[] paragraphs) => new() { Paragraphs = [.. paragraphs] };

    // ---- SetList, ChangeIndent, ParagraphRange (SLD-024) ----

    [Fact]
    public void SLD_024_set_list_over_a_range_touching_three_paragraphs_sets_all_three_and_lifts_indent_0_to_1()
    {
        var text = Doc(P("one"), P("two"), P("three"), P("four"));

        // From inside "one" to inside "three".
        var listed = RichTextEdit.SetList(text, 1, "one\ntwo\nth".Length, ListKind.Bullet);

        AssertRich(Doc(P("one", ListKind.Bullet, 1), P("two", ListKind.Bullet, 1), P("three", ListKind.Bullet, 1), P("four")), listed);
    }

    [Fact]
    public void SLD_024_turning_a_list_off_keeps_the_indent()
    {
        var text = Doc(P("one", ListKind.Number, 2), P("two", ListKind.Number, 1));

        AssertRich(Doc(P("one", indent: 2), P("two", indent: 1)), RichTextEdit.SetList(text, 0, 5, null));
    }

    [Fact]
    public void SLD_024_set_list_keeps_a_deeper_indent()
    {
        var listed = RichTextEdit.SetList(Doc(P("one", indent: 3)), 0, 0, ListKind.Number);
        AssertRich(Doc(P("one", ListKind.Number, 3)), listed);
    }

    [Fact]
    public void SLD_024_a_caret_touches_only_its_own_paragraph()
    {
        var text = Doc(P("one"), P("two"));
        Assert.Equal((1, 1), RichTextEdit.ParagraphRange(text, 5, 5));
        Assert.Equal((0, 1), RichTextEdit.ParagraphRange(text, 2, 5));
    }

    [Fact]
    public void SLD_024_a_selection_ending_at_the_very_start_of_a_paragraph_does_not_touch_it()
    {
        var text = Doc(P("one"), P("two"));
        Assert.Equal((0, 0), RichTextEdit.ParagraphRange(text, 0, 4));
    }

    [Fact]
    public void SLD_024_change_indent_clamps_at_0_and_4()
    {
        var text = Doc(P("a", indent: 0), P("b", indent: 4));

        AssertRich(Doc(P("a", indent: 1), P("b", indent: 4)), RichTextEdit.ChangeIndent(text, 0, 3, +1));
        AssertRich(Doc(P("a", indent: 0), P("b", indent: 3)), RichTextEdit.ChangeIndent(text, 0, 3, -1));
    }

    [Fact]
    public void SLD_024_change_indent_never_drops_a_list_paragraph_below_1()
    {
        var text = Doc(P("a", ListKind.Bullet, 1), P("b", ListKind.Number, 2));
        AssertRich(Doc(P("a", ListKind.Bullet, 1), P("b", ListKind.Number, 1)), RichTextEdit.ChangeIndent(text, 0, 3, -1));
    }

    [Fact]
    public void SLD_024_change_indent_on_an_empty_text_gives_one_indented_paragraph()
    {
        AssertRich(Doc(P("", indent: 1)), RichTextEdit.ChangeIndent(RichText.Empty, 0, 0, +1));
    }

    // ---- Slice, Splice, Normalize keep paragraph properties (SLD-024) ----

    [Fact]
    public void SLD_024_slice_keeps_list_and_indent()
    {
        var text = Doc(P("one", ListKind.Number, 1), P("two", ListKind.Bullet, 2));
        AssertRich(Doc(P("ne", ListKind.Number, 1), P("tw", ListKind.Bullet, 2)), RichTextEdit.Slice(text, 1, 6));
    }

    [Fact]
    public void SLD_024_splice_of_a_list_fragment_keeps_the_targets_list_on_the_first_line_and_the_fragments_on_the_rest()
    {
        var target = Doc(P("abcd", ListKind.Number, 1));
        var fragment = Doc(P("X", ListKind.Bullet, 2), P("Y", ListKind.Bullet, 3));

        var spliced = RichTextEdit.Splice(target, 2, 2, fragment);

        AssertRich(Doc(P("abX", ListKind.Number, 1), P("Ycd", ListKind.Bullet, 3)), spliced);
    }

    [Fact]
    public void SLD_024_splitting_a_list_paragraph_gives_the_new_paragraph_the_same_list_and_indent()
    {
        var text = Doc(P("abcd", ListKind.Bullet, 2));

        var split = RichTextEdit.Splice(text, 2, 2, RichTextEdit.FromPlainText("\n"));

        AssertRich(Doc(P("ab", ListKind.Bullet, 2), P("cd", ListKind.Bullet, 2)), split);
    }

    [Fact]
    public void SLD_024_plain_lines_pasted_into_a_list_paragraph_join_the_list()
    {
        var text = Doc(P("ab", ListKind.Number, 1));

        var pasted = RichTextEdit.Splice(text, 2, 2, RichTextEdit.FromPlainText("\nc\nd"));

        AssertRich(Doc(P("ab", ListKind.Number, 1), P("c", ListKind.Number, 1), P("d", ListKind.Number, 1)), pasted);
    }

    [Fact]
    public void SLD_024_joining_two_paragraphs_keeps_the_first_ones_properties()
    {
        var text = Doc(P("ab", ListKind.Number, 1), P("cd", ListKind.Bullet, 2));
        AssertRich(Doc(P("abcd", ListKind.Number, 1)), RichTextEdit.Splice(text, 2, 3, RichText.Empty));
    }

    [Fact]
    public void SLD_024_normalize_clamps_indent_and_lifts_a_list_paragraph_to_1()
    {
        var text = Doc(P("a", indent: 9), P("b", ListKind.Bullet, 0), P("c", indent: -2));
        AssertRich(Doc(P("a", indent: 4), P("b", ListKind.Bullet, 1), P("c")), RichTextEdit.Normalize(text));
    }

    [Fact]
    public void SLD_024_normalize_keeps_a_lone_empty_list_paragraph()
    {
        var text = Doc(P("", ListKind.Bullet, 1));
        AssertRich(text, RichTextEdit.Normalize(text));
    }

    [Fact]
    public void SLD_024_format_keeps_list_and_indent()
    {
        var text = Doc(P("one", ListKind.Number, 1), P("two", ListKind.Bullet, 2));
        var bold = RichTextEdit.Format(text, 0, 7, _ => new RunFormat { Bold = true });
        Assert.Equal(new ListKind?[] { ListKind.Number, ListKind.Bullet }, bold.Paragraphs.Select(p => p.List).ToArray());
        Assert.Equal(new[] { 1, 2 }, bold.Paragraphs.Select(p => p.Indent).ToArray());
    }

    // ---- Underline (SLD-021a) and Clear formatting (TPL-025) ----

    [Fact]
    public void SLD_021a_format_sets_underline_on_a_range()
    {
        var text = Doc(P("rejoice always"));
        var underlined = RichTextEdit.Format(text, 0, 7, f => (f ?? RunFormat.None) with { Underline = true });
        AssertRich(new RichText { Paragraphs = [new Paragraph { Inlines = [Run("rejoice", Underlined), Run(" always")] }] }, underlined);
    }

    [Fact]
    public void TPL_025_clear_formatting_removes_underline_and_keeps_list_and_indent()
    {
        var text = new RichText { Paragraphs = [new Paragraph { Inlines = [Run("a", Underlined)], List = ListKind.Number, Indent = 2 }] };
        AssertRich(Doc(P("a", ListKind.Number, 2)), text.WithoutFormatting());
    }

    [Fact]
    public void SLD_021a_keep_emphasis_keeps_bold_italic_and_underline_and_drops_the_rest()
    {
        var format = new RunFormat { Bold = true, Italic = true, Underline = true, ColorHex = "#FF0000", FontSize = 0.1, FontFamily = "Arial" };
        var text = new RichText { Paragraphs = [new Paragraph { Inlines = [Run("a", format)], List = ListKind.Bullet, Indent = 1 }] };

        var kept = RichTextEdit.KeepEmphasis(text);

        var run = Assert.Single(Assert.Single(kept.Paragraphs).Inlines);
        Assert.Equal(new RunFormat { Bold = true, Italic = true, Underline = true }, run.Format);
        Assert.Equal(ListKind.Bullet, kept.Paragraphs[0].List);
    }

    // ---- ListNumbering (SLD-024, decisions 3 and 4) ----

    /// <summary>The markers joined by spaces, "-" for a paragraph without one.</summary>
    private static string Markers(params Paragraph[] paragraphs) => string.Join(" ", ListNumbering.Markers([.. paragraphs]).Select(m => m ?? "-"));

    [Fact]
    public void SLD_024_numbers_count_1_2_3()
    {
        Assert.Equal("1. 2. 3.", Markers(P("a", ListKind.Number, 1), P("b", ListKind.Number, 1), P("c", ListKind.Number, 1)));
    }

    [Fact]
    public void SLD_024_numbers_give_the_count_for_the_editors_start_index_and_0_elsewhere()
    {
        Assert.Equal([1, 0, 2, 0], (IEnumerable<int>)ListNumbering.Numbers([
            P("a", ListKind.Number, 1), P("x", ListKind.Bullet, 2), P("b", ListKind.Number, 1), P("plain")]));
    }

    [Fact]
    public void SLD_024_deeper_bullets_between_numbers_do_not_break_the_count()
    {
        Assert.Equal("1. ◦ ◦ 2.", Markers(
            P("a", ListKind.Number, 1), P("x", ListKind.Bullet, 2), P("y", ListKind.Bullet, 2), P("b", ListKind.Number, 1)));
    }

    [Fact]
    public void SLD_024_a_deeper_plain_paragraph_does_not_break_the_count()
    {
        Assert.Equal("1. - 2.", Markers(P("a", ListKind.Number, 1), P("note", indent: 2), P("b", ListKind.Number, 1)));
    }

    [Fact]
    public void SLD_024_a_shallower_or_plain_paragraph_restarts_the_count()
    {
        Assert.Equal("1. - 1.", Markers(P("a", ListKind.Number, 1), P("plain"), P("b", ListKind.Number, 1)));
        Assert.Equal("1. a. b. 2. a.", Markers(
            P("a", ListKind.Number, 1), P("x", ListKind.Number, 2), P("y", ListKind.Number, 2), P("b", ListKind.Number, 1), P("z", ListKind.Number, 2)));
        Assert.Equal("1. • 1.", Markers(P("a", ListKind.Number, 1), P("b", ListKind.Bullet, 1), P("c", ListKind.Number, 1)));
    }

    [Fact]
    public void SLD_024_level_3_numbers_are_lower_roman_and_level_4_decimal()
    {
        var level3 = Enumerable.Range(0, 4).Select(_ => P("x", ListKind.Number, 3)).ToArray();
        Assert.Equal("i. ii. iii. iv.", Markers(level3));
        Assert.Equal("1. 2.", Markers(P("x", ListKind.Number, 4), P("y", ListKind.Number, 4)));
    }

    [Fact]
    public void SLD_024_level_2_letters_go_on_past_z()
    {
        var markers = Markers([.. Enumerable.Range(0, 28).Select(_ => P("x", ListKind.Number, 2))]);
        Assert.StartsWith("a. b. c.", markers);
        Assert.EndsWith("y. z. aa. ab.", markers);
    }

    [Fact]
    public void SLD_024_bullets_per_level()
    {
        Assert.Equal("• ◦ ▪ ▪ -", Markers(
            P("a", ListKind.Bullet, 1), P("b", ListKind.Bullet, 2), P("c", ListKind.Bullet, 3), P("d", ListKind.Bullet, 4), P("e", indent: 1)));
    }

    // ---- Serialization (SLD-024, decision 2) ----

    [Fact]
    public void SLD_024_lists_indent_and_underline_round_trip_and_are_written_only_when_set()
    {
        var text = new RichText
        {
            Paragraphs =
            [
                new Paragraph { Inlines = [Run("Point", Underlined)], List = ListKind.Number, Indent = 1 },
                new Paragraph { Inlines = [Run("sub")], List = ListKind.Bullet, Indent = 2 },
                new Paragraph { Inlines = [Run("plain")] },
            ],
        };

        var json = RichTextJson.Serialize(text);
        AssertRich(text, RichTextJson.Deserialize(json)!);
        Assert.Contains("\"list\":\"Number\"", json);
        Assert.Contains("\"indent\":2", json);
        Assert.Contains("\"underline\":true", json);
        Assert.Equal("{\"inlines\":[{\"$type\":\"text\",\"text\":\"plain\"}]}", System.Text.Json.Nodes.JsonNode.Parse(json)!["paragraphs"]![2]!.ToJsonString());
    }

    [Fact]
    public void SLD_024_a_show_with_lists_round_trips_through_a_show_file()
    {
        var content = new RichText { Paragraphs = [new Paragraph { Inlines = [Run("a")], List = ListKind.Number, Indent = 1 }] };
        var show = ShowOf([SlideOf(1, Box(content))]);

        var json = VersionedFile.Serialize(show);
        var loaded = VersionedFile.Deserialize<Show>(json);

        Assert.Equal(LoadStatus.Ok, loaded.Status);
        Assert.Equal(json, VersionedFile.Serialize(loaded.Value!));
    }

    // ---- SlideResolver (SLD-024, SLD-021a, decision 5) ----

    private static RenderTextBox ResolveBox(RichText content)
    {
        var template = Tpl(1, bodyColor: "#EEEEEE", copyrightBox: false);
        var slide = SlideOf(1, Box(content));
        return SlideResolver.Resolve(slide, Ctx(ShowOf([slide], defaultTemplate: template.Id), Set([template]))).TextBoxes[0];
    }

    [Fact]
    public void SLD_024_the_resolver_gives_markers_indents_and_an_indent_step_from_the_box_defaults()
    {
        var box = ResolveBox(new RichText
        {
            Paragraphs =
            [
                new Paragraph { Inlines = [Run("Rejoice")], List = ListKind.Number, Indent = 1 },
                new Paragraph { Inlines = [Run("always")], List = ListKind.Bullet, Indent = 2 },
                new Paragraph { Inlines = [Run("plain")] },
            ],
        });

        Assert.Equal(new string?[] { "1.", "◦", null }, box.Paragraphs.Select(p => p.Marker).ToArray());
        Assert.Equal(new[] { 1, 2, 0 }, box.Paragraphs.Select(p => p.Indent).ToArray());
        Assert.Equal(1.5 * 0.08, box.IndentStep, 9);
    }

    [Fact]
    public void SLD_024_the_marker_takes_the_box_defaults_not_an_inline_red_run()
    {
        var red = new RunFormat { ColorHex = "#FF0000", FontSize = 0.2, Bold = true };
        var box = ResolveBox(new RichText { Paragraphs = [new Paragraph { Inlines = [Run("Rejoice", red)], List = ListKind.Bullet, Indent = 1 }] });

        Assert.Equal(new RunStyle { FontFamily = "Georgia", FontSize = 0.08, ColorHex = "#EEEEEE", Bold = false, Italic = false }, box.MarkerStyle);
    }

    [Fact]
    public void SLD_021a_underline_reaches_the_run_style_and_defaults_to_off()
    {
        var box = ResolveBox(new RichText { Paragraphs = [new Paragraph { Inlines = [Run("a", Underlined), Run("b")] }] });

        Assert.True(box.Paragraphs[0].Runs[0].Style.Underline);
        Assert.False(box.Paragraphs[0].Runs[1].Style.Underline);
    }
}
