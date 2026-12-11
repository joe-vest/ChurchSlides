using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using ChurchSlides.Rendering.Tests;
using static ChurchSlides.App.Tests.Editing.EditorSamples;
using WpfParagraph = System.Windows.Documents.Paragraph;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>Lists, indent and underline in the editor (C3.1Lb): converter, commands, keys and paste (SLD-024, SLD-021a).</summary>
public class ListEditorTests
{
    private static readonly TextDefaults Defaults = All[0].Defaults;

    /// <summary>One indent level in the converter tests' document: 1.5 × the default size (decision 5).</summary>
    private static readonly double Step = 1.5 * Defaults.FontSizeRelative * CanvasHeight;

    private static readonly RunFormat Underlined = new() { Underline = true };

    private static RichText Doc(params Domain.Text.Paragraph[] paragraphs) => new() { Paragraphs = [.. paragraphs] };

    private static void AssertRich(RichText expected, RichText actual) =>
        Assert.Equal(RichTextJson.Serialize(RichTextEdit.Normalize(expected)), RichTextJson.Serialize(actual));

    private static FlowDocument DocOf(params Block[] blocks)
    {
        var doc = FlowConverter.ToDocument(RichText.Empty, Defaults, PlainBox, CanvasHeight);
        doc.Blocks.Clear();
        doc.Blocks.AddRange(blocks);
        return doc;
    }

    private static List ListOf(TextMarkerStyle marker, params object[] items)
    {
        var list = new List { MarkerStyle = marker };
        foreach (var item in items)
            list.ListItems.Add(item as ListItem ?? new ListItem(new WpfParagraph(new Run((string)item))));
        return list;
    }

    private static void WithEditor(RichText text, Action<EditorHost, SlideTextEditor> act) => Sta.Run(() =>
    {
        using var host = new EditorHost();
        act(host, host.Load(text));
    });

    // ---- Converter (decisions 2, 3, 5) ----

    [Fact]
    public void SLD_024_the_outline_round_trips_unchanged() => Sta.Run(() =>
    {
        var editor = new RichTextBox { Document = FlowConverter.ToDocument(OutlineSample, Defaults, PlainBox, CanvasHeight) };
        AssertRich(OutlineSample, FlowConverter.ToModel(editor.Document, CanvasHeight));
    });

    [Fact]
    public void SLD_024_list_paragraphs_of_one_kind_and_level_become_one_wpf_list() => Sta.Run(() =>
    {
        var blocks = FlowConverter.ToDocument(OutlineSample, Defaults, PlainBox, CanvasHeight).Blocks.ToList();

        var shapes = blocks.Select(b => b switch
        {
            List l => $"{l.MarkerStyle}@{l.StartIndex}x{l.ListItems.Count} m{l.Margin.Left / Step:0.##} p{l.Padding.Left / Step:0.##}",
            WpfParagraph p => $"P m{p.Margin.Left / Step:0.##}",
            _ => b.GetType().Name,
        });
        Assert.Equal(
            ["Decimal@1x1 m0 p1", "Circle@1x2 m1 p1", "Decimal@2x1 m0 p1", "LowerLatin@1x1 m1 p1", "LowerRoman@1x1 m2 p1", "P m2", "Decimal@3x1 m0 p1", "P m0"],
            shapes);
    });

    [Fact]
    public void SLD_024_bullets_by_level_are_disc_circle_square_square() => Sta.Run(() =>
    {
        var text = Doc(L(ListKind.Bullet, 1, T("a")), L(ListKind.Bullet, 2, T("b")), L(ListKind.Bullet, 3, T("c")), L(ListKind.Bullet, 4, T("d")));
        var markers = FlowConverter.ToDocument(text, Defaults, PlainBox, CanvasHeight).Blocks.Cast<List>().Select(l => l.MarkerStyle);
        Assert.Equal([TextMarkerStyle.Disc, TextMarkerStyle.Circle, TextMarkerStyle.Square, TextMarkerStyle.Square], markers);
    });

    [Fact]
    public void SLD_024_a_nested_word_style_list_reads_as_levels_1_and_2() => Sta.Run(() =>
    {
        var first = new ListItem(new WpfParagraph(new Run("point one")));
        first.Blocks.Add(ListOf(TextMarkerStyle.Circle, "sub a", "sub b"));
        var doc = DocOf(ListOf(TextMarkerStyle.Decimal, first, "point two"), new WpfParagraph(new Run("after")));

        AssertRich(
            Doc(L(ListKind.Number, 1, T("point one")), L(ListKind.Bullet, 2, T("sub a")), L(ListKind.Bullet, 2, T("sub b")),
                L(ListKind.Number, 1, T("point two")), P(T("after"))),
            FlowConverter.ToModel(doc, CanvasHeight));
    });

    [Fact]
    public void SLD_024_a_list_margin_and_a_paragraph_margin_read_as_indent_levels() => Sta.Run(() =>
    {
        var list = ListOf(TextMarkerStyle.Square, "deep");
        list.Margin = new Thickness(2 * Step, 0, 0, 0);
        var noMarker = ListOf(TextMarkerStyle.None, "no marker");
        var doc = DocOf(list, new WpfParagraph(new Run("note")) { Margin = new Thickness(Step, 0, 0, 0) }, noMarker);

        AssertRich(Doc(L(ListKind.Bullet, 3, T("deep")), Indented(1, T("note")), Indented(1, T("no marker"))), FlowConverter.ToModel(doc, CanvasHeight));
    });

    [Fact]
    public void SLD_024_sections_still_flatten_to_their_paragraphs() => Sta.Run(() =>
    {
        var doc = DocOf(new Section(new WpfParagraph(new Run("one"))), ListOf(TextMarkerStyle.Disc, "two"));
        AssertRich(Doc(P(T("one")), L(ListKind.Bullet, 1, T("two"))), FlowConverter.ToModel(doc, CanvasHeight));
    });

    [Fact]
    public void SLD_021a_underline_round_trips_and_a_spans_underline_is_read() => Sta.Run(() =>
    {
        var text = Doc(P(T("an "), T("underlined", Underlined), T(" and "), T("not", new RunFormat { Underline = false })));
        var editor = new RichTextBox { Document = FlowConverter.ToDocument(text, Defaults, PlainBox, CanvasHeight) };
        AssertRich(text, FlowConverter.ToModel(editor.Document, CanvasHeight));

        var span = new Span(new Run("span")) { TextDecorations = TextDecorations.Underline };
        AssertRich(Doc(P(T("span", Underlined))), FlowConverter.ToModel(DocOf(new WpfParagraph(span)), CanvasHeight));
    });

    // ---- Toolbar commands (decision 8) ----

    [Fact]
    public void SLD_024_bullets_over_a_selection_of_two_paragraphs_and_again_turns_them_off_keeping_the_indent() =>
        WithEditor(Doc(P(T("one")), P(T("two")), P(T("three"))), (_, editor) =>
        {
            editor.Select(1, 6);
            editor.ToggleList(ListKind.Bullet);
            AssertRich(Doc(L(ListKind.Bullet, 1, T("one")), L(ListKind.Bullet, 1, T("two")), P(T("three"))), editor.Model);
            Assert.Equal((1, 6), editor.Caret);
            Assert.Equal(ListKind.Bullet, editor.SelectionFormat.List);

            editor.ToggleList(ListKind.Bullet);
            AssertRich(Doc(Indented(1, T("one")), Indented(1, T("two")), P(T("three"))), editor.Model);
        });

    [Fact]
    public void SLD_024_numbering_over_bullets_and_plain_makes_them_all_numbered() =>
        WithEditor(Doc(L(ListKind.Bullet, 1, T("one")), P(T("two"))), (_, editor) =>
        {
            editor.Select(0, 7);
            Assert.Null(editor.SelectionFormat.List); // mixed
            editor.ToggleList(ListKind.Number);
            AssertRich(Doc(L(ListKind.Number, 1, T("one")), L(ListKind.Number, 1, T("two"))), editor.Model);
        });

    [Fact]
    public void SLD_024_increase_and_decrease_indent_act_on_the_touched_paragraphs() =>
        WithEditor(Doc(L(ListKind.Number, 1, T("one")), P(T("two"))), (_, editor) =>
        {
            editor.Select(0, 5);
            editor.ChangeIndent(1);
            AssertRich(Doc(L(ListKind.Number, 2, T("one")), Indented(1, T("two"))), editor.Model);
            editor.ChangeIndent(-1);
            editor.ChangeIndent(-1);
            AssertRich(Doc(L(ListKind.Number, 1, T("one")), P(T("two"))), editor.Model);
        });

    [Fact]
    public void SLD_024_the_controls_list_commands_go_through_the_model() =>
        WithEditor(Doc(P(T("one"))), (_, editor) =>
        {
            editor.Select(1, 1);
            EditingCommands.ToggleNumbering.Execute(null, editor);
            EditingCommands.IncreaseIndentation.Execute(null, editor);
            AssertRich(Doc(L(ListKind.Number, 2, T("one"))), editor.Model);
            EditingCommands.DecreaseIndentation.Execute(null, editor);
            EditingCommands.ToggleBullets.Execute(null, editor);
            AssertRich(Doc(L(ListKind.Bullet, 1, T("one"))), editor.Model);
        });

    [Fact]
    public void SLD_021a_ctrl_u_toggles_underline_on_a_range() =>
        WithEditor(Doc(P(T("amazing grace"))), (_, editor) =>
        {
            editor.Select(0, 7);
            EditingCommands.ToggleUnderline.Execute(null, editor);
            AssertRich(Doc(P(T("amazing", Underlined), T(" grace"))), editor.Model);
            Assert.Equal(true, editor.SelectionFormat.Underline);

            editor.ToggleUnderline();
            AssertRich(Doc(P(T("amazing", new RunFormat { Underline = false }), T(" grace"))), editor.Model);
            Assert.Equal(false, editor.SelectionFormat.Underline);
        });

    [Fact]
    public void SLD_021a_underline_at_a_caret_applies_to_the_next_typed_text() =>
        WithEditor(Doc(P(T("ab"))), (host, editor) =>
        {
            editor.Select(2, 2);
            editor.ToggleUnderline();
            host.Type("cd");
            AssertRich(Doc(P(T("ab"), T("cd", Underlined))), editor.Model);
        });

    [Fact]
    public void TPL_025_clear_formatting_removes_underline_and_keeps_the_list() =>
        WithEditor(Doc(L(ListKind.Bullet, 2, T("word", Underlined))), (_, editor) =>
        {
            editor.Select(0, 4);
            editor.ClearFormatting();
            AssertRich(Doc(L(ListKind.Bullet, 2, T("word"))), editor.Model);
        });

    // ---- Keys (decision 9) ----

    [Fact]
    public void SLD_024_tab_and_shift_tab_change_the_indent_of_the_touched_paragraphs() =>
        WithEditor(Doc(L(ListKind.Bullet, 1, T("one")), L(ListKind.Bullet, 1, T("two"))), (_, editor) =>
        {
            editor.Select(5, 5);
            Assert.True(editor.HandleKey(Key.Tab, ModifierKeys.None));
            AssertRich(Doc(L(ListKind.Bullet, 1, T("one")), L(ListKind.Bullet, 2, T("two"))), editor.Model);
            Assert.Equal((5, 5), editor.Caret);

            Assert.True(editor.HandleKey(Key.Tab, ModifierKeys.Shift));
            AssertRich(Doc(L(ListKind.Bullet, 1, T("one")), L(ListKind.Bullet, 1, T("two"))), editor.Model);
        });

    [Fact]
    public void SLD_024_a_tab_key_press_reaches_the_editor_and_inserts_nothing() =>
        WithEditor(Doc(P(T("one"))), (_, editor) =>
        {
            editor.Select(3, 3);
            // Handled here, so the control never sees the key and types no tab character. Through HandleKey, as the
            // other key tests: a raised key event depends on the keyboard state, which parallel test windows change (C11.2e).
            Assert.True(editor.HandleKey(Key.Tab, ModifierKeys.None));
            EditorHost.Run();
            AssertRich(Doc(Indented(1, T("one"))), editor.Model);
        });

    [Fact]
    public void SLD_024_enter_on_an_empty_list_paragraph_ends_the_list() =>
        WithEditor(Doc(L(ListKind.Number, 2, T("one")), L(ListKind.Number, 2)), (_, editor) =>
        {
            editor.Select(4, 4);
            Assert.True(editor.HandleKey(Key.Enter, ModifierKeys.None));
            AssertRich(Doc(L(ListKind.Number, 2, T("one")), Indented(2)), editor.Model);
            Assert.Equal((4, 4), editor.Caret);
        });

    [Fact]
    public void SLD_024_enter_in_a_list_paragraph_with_text_is_left_to_the_control_which_carries_the_list_on() =>
        WithEditor(Doc(L(ListKind.Number, 1, T("onetwo"))), (_, editor) =>
        {
            editor.Select(3, 3);
            Assert.False(editor.HandleKey(Key.Enter, ModifierKeys.None));
            editor.CaretPosition = editor.CaretPosition.InsertParagraphBreak(); // what the control does with an Enter it is left (the command needs focus, which parallel tests take)
            EditorHost.Run();
            AssertRich(Doc(L(ListKind.Number, 1, T("one")), L(ListKind.Number, 1, T("two"))), editor.Model);
        });

    [Fact]
    public void SLD_024_backspace_at_the_start_of_a_list_paragraph_removes_its_marker_first() =>
        WithEditor(Doc(P(T("one")), L(ListKind.Bullet, 2, T("two"))), (_, editor) =>
        {
            editor.Select(5, 5);
            Assert.False(editor.HandleKey(Key.Back, ModifierKeys.None)); // not at the start
            editor.Select(4, 4);
            Assert.True(editor.HandleKey(Key.Back, ModifierKeys.None));
            AssertRich(Doc(P(T("one")), Indented(2, T("two"))), editor.Model);
            Assert.False(editor.HandleKey(Key.Back, ModifierKeys.None)); // no marker left: the control joins the lines
        });

    [Fact]
    public void SLD_021b_shift_enter_makes_a_line_break_not_a_paragraph() =>
        WithEditor(Doc(L(ListKind.Bullet, 1, T("onetwo"))), (_, editor) =>
        {
            editor.Select(3, 3);
            Assert.False(editor.HandleKey(Key.Enter, ModifierKeys.Shift));
            editor.CaretPosition = editor.CaretPosition.InsertLineBreak(); // what the control does with Shift+Enter
            EditorHost.Run();
            AssertRich(Doc(L(ListKind.Bullet, 1, T("one\ntwo"))), editor.Model);
        });

    [Fact]
    public void SLD_021b_enter_still_makes_a_paragraph() =>
        WithEditor(Doc(P(T("onetwo"))), (_, editor) =>
        {
            editor.Select(3, 3);
            Assert.False(editor.HandleKey(Key.Enter, ModifierKeys.None));
            editor.CaretPosition = editor.CaretPosition.InsertParagraphBreak();
            EditorHost.Run();
            AssertRich(Doc(P(T("one")), P(T("two"))), editor.Model);
        });

    [Fact]
    public void SLD_021b_backspace_after_a_line_break_in_a_list_paragraph_keeps_the_marker() =>
        WithEditor(Doc(L(ListKind.Bullet, 1, T("one\ntwo"))), (_, editor) =>
        {
            editor.Select(4, 4);
            Assert.False(editor.HandleKey(Key.Back, ModifierKeys.None));
            editor.Select(0, 0);
            Assert.True(editor.HandleKey(Key.Back, ModifierKeys.None));
        });

    [Fact]
    public void SLD_024_keys_with_a_selection_or_other_modifiers_are_left_alone() =>
        WithEditor(Doc(L(ListKind.Bullet, 1, T("one")), L(ListKind.Bullet, 1)), (_, editor) =>
        {
            editor.Select(4, 4);
            Assert.False(editor.HandleKey(Key.Enter, ModifierKeys.Shift));
            Assert.False(editor.HandleKey(Key.Tab, ModifierKeys.Control));
            editor.Select(0, 1);
            Assert.False(editor.HandleKey(Key.Back, ModifierKeys.None));
        });

    // ---- Paste (decision 10) ----

    [Fact]
    public void SLD_024_SLD_021a_paste_keeps_list_indent_and_underline_and_drops_font_and_color() => Sta.Run(() =>
    {
        const string xaml =
            "<Section xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" FontFamily=\"Calibri\" FontSize=\"14.6666666666667\">" +
            "<List MarkerStyle=\"Disc\"><ListItem><Paragraph><Run Foreground=\"#FFFF0000\" TextDecorations=\"Underline\">first</Run></Paragraph>" +
            "<List MarkerStyle=\"Decimal\"><ListItem><Paragraph><Run FontFamily=\"Georgia\">sub</Run></Paragraph></ListItem></List>" +
            "</ListItem></List><Paragraph>after</Paragraph></Section>";
        var data = new DataObject();
        data.SetData(DataFormats.Xaml, xaml);

        AssertRich(
            Doc(L(ListKind.Bullet, 1, T("first", Underlined)), L(ListKind.Number, 2, T("sub")), P(T("after"))),
            EditorClipboard.Read(data));
    });

    [Fact]
    public void SLD_024_pasting_lines_into_a_list_item_makes_them_list_items() =>
        WithEditor(Doc(L(ListKind.Bullet, 1, T("ab"))), (_, editor) =>
        {
            var data = new DataObject();
            data.SetData(DataFormats.UnicodeText, "x\r\ny");
            editor.Select(1, 1);
            editor.ReplaceSelection(EditorClipboard.Read(data)); // what a paste does once the control's command is done
            AssertRich(Doc(L(ListKind.Bullet, 1, T("ax")), L(ListKind.Bullet, 1, T("yb"))), editor.Model);
        });
}
