using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using ChurchSlides.Rendering.Tests;
using static ChurchSlides.App.Tests.Editing.EditorSamples;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The slide text editor control (C2.3b): the S3-c scripted edits through the paths a user takes.</summary>
public class SlideTextEditorTests
{
    private static readonly RunFormat Bold = new() { Bold = true };
    private static readonly RunFormat Italic = new() { Italic = true };

    private static RichText Doc(params Domain.Text.Paragraph[] paragraphs) => new() { Paragraphs = [.. paragraphs] };

    private static void AssertRich(RichText expected, RichText actual) =>
        Assert.Equal(RichTextJson.Serialize(RichTextEdit.Normalize(expected)), RichTextJson.Serialize(actual));

    /// <summary>"ab " 0-3, token 3-15, " cd" 15-18.</summary>
    private static readonly RichText AroundToken = Doc(P(T("ab "), Tok("{{preacher}}", Bold), T(" cd")));

    private static void WithEditor(RichText text, Action<EditorHost, SlideTextEditor> act) => Sta.Run(() =>
    {
        using var host = new EditorHost();
        act(host, host.Load(text));
    });

    // ---- Formatting (SLD-021, VAR-006, TPL-025) ----

    [Fact]
    public void SLD_021_bold_a_range_across_runs() => WithEditor(Doc(P(T("Amazing "), T("grace", Italic), T(" how sweet"))), (_, editor) =>
    {
        editor.Select(4, 16);
        editor.ToggleBold();
        AssertRich(Doc(P(T("Amaz"), T("ing ", Bold), T("grace", new RunFormat { Bold = true, Italic = true }), T(" ho", Bold), T("w sweet"))), editor.Model);
        Assert.Equal((4, 16), editor.Caret);
    });

    [Fact]
    public void SLD_021_bold_again_on_an_all_bold_range_sets_it_not_bold() => WithEditor(Doc(P(T("abc", Bold))), (_, editor) =>
    {
        editor.Select(0, 3);
        editor.ToggleBold();
        AssertRich(Doc(P(T("abc", new RunFormat { Bold = false }))), editor.Model);
    });

    [Fact]
    public void VAR_006_recoloring_part_of_a_token_colors_the_whole_token() => WithEditor(Doc(P(T("Preacher: "), Tok("{{preacher}}"))), (_, editor) =>
    {
        editor.Select(12, 16);
        editor.SetColor("#FFD54F");
        AssertRich(Doc(P(T("Preacher: "), Tok("{{preacher}}", new RunFormat { ColorHex = "#FFD54F" }))), editor.Model);
        Assert.Equal((10, 22), editor.Caret);
    });

    [Fact]
    public void SLD_021_template_default_color_removes_the_runs_color() => WithEditor(Doc(P(T("ab", new RunFormat { ColorHex = "#FF0000", Bold = true }))), (_, editor) =>
    {
        editor.Select(0, 2);
        editor.SetColor(null);
        AssertRich(Doc(P(T("ab", Bold))), editor.Model);
    });

    [Fact]
    public void SLD_021_bold_two_neighbouring_tokens() => WithEditor(Doc(P(Tok("{{show.title}}"), Tok("{{show.ccli}}"), T(" end"))), (_, editor) =>
    {
        editor.Select(0, 26);
        editor.ToggleBold();
        AssertRich(Doc(P(Tok("{{show.title}}", Bold), Tok("{{show.ccli}}", Bold), T(" end"))), editor.Model);
    });

    [Fact]
    public void TPL_025_clear_formatting_on_everything_keeps_tokens_and_their_shading() => WithEditor(All[5].Text, (_, editor) =>
    {
        editor.Select(0, RichTextEdit.Length(editor.Model));
        editor.ClearFormatting();
        AssertRich(All[5].Text.WithoutFormatting(), editor.Model);
        var chips = FlowConverter.AllParagraphs(editor.Document.Blocks).SelectMany(p => TextOffsets.Leaves(p.Inlines)).OfType<Run>().Where(r => r.Tag is Token).ToList();
        Assert.Equal(7, chips.Count);
        Assert.All(chips, c => Assert.NotNull(c.Background));
    });

    [Fact]
    public void TPL_025_clear_formatting_with_no_selection_clears_the_whole_box() => WithEditor(Doc(P(T("a", Bold), T("b", Italic))), (_, editor) =>
    {
        editor.Select(1, 1);
        editor.ClearFormatting();
        AssertRich(Doc(P(T("ab"))), editor.Model);
    });

    [Fact]
    public void SLD_021_font_size_72_is_stored_as_72_of_1080_lines_at_any_editor_scale() => Sta.Run(() =>
    {
        using var host = new EditorHost();
        foreach (var canvasHeight in new[] { 360.0, 540 })
        {
            var editor = host.Load(Doc(P(T("abc"))), canvasHeight: canvasHeight);
            editor.Select(0, 3);
            editor.SetFontSize(72);
            var size = Assert.IsType<TextRun>(editor.Model.Paragraphs[0].Inlines[0]).Format?.FontSize;
            Assert.Equal(72.0 / 1080, size!.Value, 6);
            Assert.Equal(72, editor.SelectionFormat.FontSize);
        }
    });

    [Fact]
    public void SLD_021_font_size_is_kept_within_8_to_400() => WithEditor(Doc(P(T("abc"))), (_, editor) =>
    {
        editor.Select(0, 3);
        editor.SetFontSize(2);
        Assert.Equal(8, editor.SelectionFormat.FontSize);
        editor.SetFontSize(1000);
        Assert.Equal(400, editor.SelectionFormat.FontSize);
    });

    [Fact]
    public void SLD_021c_larger_steps_each_run_from_its_own_size() => WithEditor(Doc(P(T("ab", new RunFormat { FontSize = 40.0 / 1080 }), T("cd", new RunFormat { FontSize = 100.0 / 1080 }))), (_, editor) =>
    {
        editor.Select(0, 4);
        editor.StepFontSize(1);
        var runs = editor.Model.Paragraphs[0].Inlines.Cast<TextRun>().ToList();
        Assert.Equal(48.0 / 1080, runs[0].Format!.FontSize!.Value, 6);
        Assert.Equal(110.0 / 1080, runs[1].Format!.FontSize!.Value, 6);
        Assert.Equal((0, 4), editor.Caret);
    });

    [Fact]
    public void SLD_021c_unset_size_steps_from_the_template_default() => WithEditor(Doc(P(T("abc"))), (_, editor) =>
    {
        var start = editor.SelectionFormat.FontSize!.Value;
        editor.Select(0, 3);
        editor.StepFontSize(1);
        Assert.Equal(FontSizeSteps.Step(start, 1), editor.SelectionFormat.FontSize!.Value, 1);
    });

    [Fact]
    public void SLD_021c_with_no_selection_sets_the_typing_size() => WithEditor(Doc(P(T("abc"))), (host, editor) =>
    {
        var start = editor.SelectionFormat.FontSize!.Value;
        editor.Select(3, 3);
        editor.StepFontSize(1);
        host.Type("x");
        var last = editor.Model.Paragraphs[0].Inlines.Cast<TextRun>().Last();
        Assert.Equal("x", last.Text);
        Assert.Equal(FontSizeSteps.Step(start, 1) / 1080, last.Format!.FontSize!.Value, 4);
    });

    [Fact]
    public void SLD_021c_ctrl_bracket_shortcuts_step_the_size() => WithEditor(Doc(P(T("abc", new RunFormat { FontSize = 72.0 / 1080 }))), (_, editor) =>
    {
        editor.Select(0, 3);
        EditingCommands.IncreaseFontSize.Execute(null, editor);
        Assert.Equal(80, editor.SelectionFormat.FontSize);
        EditingCommands.DecreaseFontSize.Execute(null, editor);
        EditingCommands.DecreaseFontSize.Execute(null, editor);
        Assert.Equal(64, editor.SelectionFormat.FontSize);
    });

    [Fact]
    public void SLD_021c_one_step_is_one_undo_step() => WithEditor(Doc(P(T("abc", new RunFormat { FontSize = 72.0 / 1080 }))), (_, editor) =>
    {
        var paused = 0;
        editor.TextPaused += (_, _) => paused++;
        editor.Select(0, 3);
        editor.StepFontSize(1);
        Assert.Equal(1, paused);
    });

    [Fact]
    public void SLD_021_font_family_sets_the_range() => WithEditor(Doc(P(T("abc"))), (_, editor) =>
    {
        editor.Select(1, 2);
        editor.SetFontFamily("Georgia");
        AssertRich(Doc(P(T("a"), T("b", new RunFormat { FontFamily = "Georgia" }), T("c"))), editor.Model);
    });

    [Fact]
    public void TPL_024_selection_format_shows_template_values_and_null_where_mixed() => WithEditor(Doc(P(T("ab"), T("cd", new RunFormat { Bold = true, FontFamily = "Georgia" }))), (_, editor) =>
    {
        var defaults = All[0].Defaults;
        editor.Select(0, 2);
        Assert.Equal(new SelectionFormat(defaults.FontFamily, Math.Round(defaults.FontSizeRelative * 1080, 1), defaults.ColorHex, false, false, false, null), editor.SelectionFormat);

        editor.Select(1, 3);
        var mixed = editor.SelectionFormat;
        Assert.Null(mixed.FontFamily);
        Assert.Null(mixed.Bold);
        Assert.Equal(defaults.ColorHex, mixed.ColorHex);
        Assert.Equal(false, mixed.Italic);
    });

    [Fact]
    public void SLD_021_selection_format_at_a_caret_is_the_text_before_it() => WithEditor(Doc(P(T("ab", Bold), T("cd"))), (_, editor) =>
    {
        editor.Select(2, 2);
        Assert.Equal(true, editor.SelectionFormat.Bold);
        editor.Select(0, 0);
        Assert.Equal(true, editor.SelectionFormat.Bold);
        editor.Select(4, 4);
        Assert.Equal(false, editor.SelectionFormat.Bold);
    });

    // ---- Typing and deleting through the control (SLD-021) ----

    [Fact]
    public void SLD_021_typing_inside_a_bold_run_stays_bold() => WithEditor(Doc(P(T("Amazing "), T("grace", Bold), T(" sound"))), (host, editor) =>
    {
        editor.Select(10, 10);
        host.Type("xyz");
        AssertRich(Doc(P(T("Amazing "), T("grxyzace", Bold), T(" sound"))), editor.Model);
    });

    [Fact]
    public void SLD_021_bold_at_a_caret_applies_to_what_is_typed_next() => WithEditor(Doc(P(T("ab"))), (host, editor) =>
    {
        editor.Select(2, 2);
        editor.ToggleBold();
        host.Type("c");
        AssertRich(Doc(P(T("ab"), T("c", Bold))), editor.Model);
    });

    [Fact]
    public void SLD_021_delete_across_paragraphs() => WithEditor(Doc(P(T("first line")), P(T("second", Bold), T(" line")), P(T("third line"))), (_, editor) =>
    {
        editor.Select(6, 14);
        EditingCommands.Delete.Execute(null, editor);
        AssertRich(Doc(P(T("first "), T("ond", Bold), T(" line")), P(T("third line"))), editor.Model);
    });

    // ---- Token chips (SLD-027) ----

    [Fact]
    public void SLD_027_right_and_left_step_over_a_chip() => WithEditor(AroundToken, (_, editor) =>
    {
        editor.Select(3, 3);
        EditingCommands.MoveRightByCharacter.Execute(null, editor);
        Assert.Equal((15, 15), editor.Caret);
        EditingCommands.MoveLeftByCharacter.Execute(null, editor);
        Assert.Equal((3, 3), editor.Caret);
    });

    [Fact]
    public void SLD_027_typing_right_after_a_chip_goes_beside_it_with_its_format() => WithEditor(AroundToken, (host, editor) =>
    {
        editor.Select(15, 15);
        host.Type("x");
        AssertRich(Doc(P(T("ab "), Tok("{{preacher}}", Bold), T("x", Bold), T(" cd"))), editor.Model);
    });

    [Fact]
    public void SLD_027_backspace_after_a_chip_removes_it_whole() => WithEditor(AroundToken, (_, editor) =>
    {
        editor.Select(15, 15);
        EditingCommands.Backspace.Execute(null, editor);
        AssertRich(Doc(P(T("ab  cd"))), editor.Model);
    });

    [Fact]
    public void SLD_027_delete_before_a_chip_removes_it_whole() => WithEditor(AroundToken, (_, editor) =>
    {
        editor.Select(3, 3);
        EditingCommands.Delete.Execute(null, editor);
        AssertRich(Doc(P(T("ab  cd"))), editor.Model);
    });

    [Fact]
    public void SLD_027_insert_token_replaces_the_selection_and_puts_the_caret_after_it() => WithEditor(Doc(P(T("By someone."))), (_, editor) =>
    {
        editor.Select(3, 10);
        editor.InsertToken(new ShowMetadataToken { Field = ShowMetadataField.Authors });
        AssertRich(Doc(P(T("By "), Tok("{{show.authors}}"), T("."))), editor.Model);
        Assert.Equal((19, 19), editor.Caret);
    });

    [Fact]
    public void SLD_027_copy_a_chip_and_paste_it_at_the_end() => WithEditor(AroundToken, (_, editor) =>
    {
        // Through a private DataObject, as the Copy and Paste commands hand it to the editor: the Windows clipboard can be
        // held by another program (C11.2e).
        var data = new DataObject();
        editor.Select(3, 15);
        editor.RaiseEvent(new DataObjectCopyingEventArgs(data, isDragDrop: false) { RoutedEvent = DataObject.CopyingEvent });
        editor.Select(18, 18);
        editor.RaiseEvent(new DataObjectPastingEventArgs(data, isDragDrop: false, EditorClipboard.ModelFormat) { RoutedEvent = DataObject.PastingEvent });
        EditorHost.Run(); // the paste lands after the command
        AssertRich(Doc(P(T("ab "), Tok("{{preacher}}", Bold), T(" cd"), Tok("{{preacher}}", Bold))), editor.Model);
        Assert.Equal((30, 30), editor.Caret);
    });

    // ---- Keys (decisions 8, 13, 16) ----

    [Fact]
    public void SLD_021_alignment_and_script_keys_do_nothing() => WithEditor(Doc(P(T("abc"))), (_, editor) =>
    {
        editor.Select(0, 3);
        foreach (var command in new[] { EditingCommands.AlignCenter, EditingCommands.AlignRight, EditingCommands.ToggleSubscript })
            command.Execute(null, editor);
        AssertRich(Doc(P(T("abc"))), editor.Model);
        Assert.Equal(TextAlignment.Center, editor.Document.TextAlignment);
    });

    [Fact]
    public void SAFE_003_ctrl_z_and_ctrl_y_go_to_the_window_and_change_nothing_here() => WithEditor(Doc(P(T("abc"))), (host, editor) =>
    {
        var undo = 0;
        var redo = 0;
        editor.UndoRequested += (_, _) => undo++;
        editor.RedoRequested += (_, _) => redo++;
        editor.Select(3, 3);
        host.Type("d");
        ApplicationCommands.Undo.Execute(null, editor);
        ApplicationCommands.Redo.Execute(null, editor);
        AssertRich(Doc(P(T("abcd"))), editor.Model);
        Assert.Equal((1, 1), (undo, redo));
    });

    [Fact]
    public void SLD_021_ctrl_b_toggles_bold_through_the_model() => WithEditor(Doc(P(T("abc"))), (_, editor) =>
    {
        editor.Select(0, 1);
        EditingCommands.ToggleBold.Execute(null, editor);
        AssertRich(Doc(P(T("a", Bold), T("bc"))), editor.Model);
    });

    // ---- Typing pause (D-2) and layout (SLD-023, SLD-026) ----

    [Fact]
    public void SAFE_003_a_typing_pause_is_reported_once_after_300_ms_and_commands_report_at_once() => WithEditor(Doc(P(T("abc"))), (host, editor) =>
    {
        var paused = 0;
        editor.TextPaused += (_, _) => paused++;
        editor.Select(3, 3);
        var typing = System.Diagnostics.Stopwatch.StartNew();
        host.Type("d", "e"); // with no wait between them: a stall there would make two pauses
        AssertRich(Doc(P(T("abcde"))), editor.Model);
        Assert.True(paused == 0 || typing.ElapsedMilliseconds >= 290, "reported before 300 ms");
        Dispatching.Until(() => paused > 0, 2000);
        Dispatching.For(400);
        Assert.Equal(1, paused);

        editor.Select(0, 1);
        editor.ToggleItalic();
        Assert.Equal(2, paused);
    });

    [Fact]
    public void SAFE_003_with_nothing_typed_no_pause_is_reported() => Sta.Run(() =>
    {
        var editor = new SlideTextEditor();
        var paused = 0;
        editor.TextPaused += (_, _) => paused++;
        Dispatching.For(500);
        Assert.Equal(0, paused);
    });

    [Fact]
    public void SLD_026_the_document_has_no_side_padding_and_the_editor_is_exactly_the_box() => WithEditor(Doc(P(T("abc"))), (_, editor) =>
    {
        Assert.Equal(0, editor.Document.PagePadding.Left);
        Assert.Equal(0, editor.Document.PagePadding.Right);
        Assert.Equal(768, editor.ActualWidth);
    });

    [Theory]
    [InlineData(VerticalAlign.Top)]
    [InlineData(VerticalAlign.Middle)]
    [InlineData(VerticalAlign.Bottom)]
    public void SLD_023_text_is_aligned_vertically_like_the_renderer(VerticalAlign align) => Sta.Run(() =>
    {
        using var host = new EditorHost();
        var text = Doc(P(T("one")), P(T("two")));
        var defaults = All[0].Defaults with { VAlign = align };
        var editor = host.Load(text, defaults, canvasHeight: 540);
        var render = TextLayout.Layout(new RenderTextBox
        {
            Geometry = new RectRelative(0, 0, 768.0 / 960, 378.0 / 540),
            HAlign = defaults.HAlign,
            VAlign = align,
            LineSpacing = 1,
            Paragraphs = [.. text.Paragraphs.Select(p => new RenderParagraph { Runs = [.. p.Inlines.Select(i => (RenderRun)new RenderTextRun { Text = ((TextRun)i).Text, Style = new RunStyle { FontFamily = defaults.FontFamily, FontSize = defaults.FontSizeRelative, ColorHex = defaults.ColorHex, Bold = false, Italic = false } })] })],
        }, new PixelSize(960, 540));
        Assert.Equal(render.Origin.Y, editor.Document.PagePadding.Top, 0);
    });
}
