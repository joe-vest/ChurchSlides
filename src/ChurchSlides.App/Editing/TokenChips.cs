using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.App.Editing;

/// <summary>
/// Keeps token chips (shaded runs tagged with their token, G0) whole while the user types in the control (SLD-027):
/// the caret never rests inside a chip, typing at a chip's edge goes into a new run beside it, and after each change a
/// chip whose text was cut is removed whole (Backspace and Delete therefore remove a chip in one go).
/// </summary>
public static class TokenChips
{
    /// <summary>The run formatting the model stores (SLD-021, SLD-021a): copied onto text typed beside a chip.</summary>
    public static readonly DependencyProperty[] FormattingProperties =
    [
        TextElement.FontFamilyProperty,
        TextElement.FontSizeProperty,
        TextElement.ForegroundProperty,
        TextElement.FontWeightProperty,
        TextElement.FontStyleProperty,
        System.Windows.Documents.Inline.TextDecorationsProperty,
    ];

    /// <summary>The chip a position is inside or at the edge of, if any.</summary>
    public static Run? ChipAt(TextPointer position) => position.Parent is Run { Tag: Token } run ? run : null;

    public static void Guard(RichTextBox editor)
    {
        TextPointer? lastCaret = null;
        var busy = false;

        editor.SelectionChanged += (_, _) =>
        {
            if (busy || !editor.Selection.IsEmpty) return;
            var caret = editor.CaretPosition;
            if (ChipAt(caret) is { } run && caret.CompareTo(run.ContentStart) > 0 && caret.CompareTo(run.ContentEnd) < 0)
            {
                // Out of the chip in the direction the caret moved.
                var forward = lastCaret is null || caret.CompareTo(lastCaret) > 0;
                busy = true;
                editor.CaretPosition = forward ? run.ContentEnd : run.ContentStart;
                busy = false;
            }
            lastCaret = editor.CaretPosition;
        };

        editor.PreviewTextInput += (_, e) =>
        {
            if (!editor.Selection.IsEmpty || ChipAt(editor.CaretPosition) is not { } run) return;
            var before = editor.CaretPosition.CompareTo(run.ContentStart) == 0;
            var typed = new Run(e.Text, before ? run.ElementStart : run.ElementEnd);
            CopyFormat(run, typed);
            editor.CaretPosition = typed.ContentEnd;
            e.Handled = true;
        };

        editor.TextChanged += (_, _) =>
        {
            if (busy) return;
            busy = true;
            try
            {
                Repair(editor.Document);
            }
            finally
            {
                busy = false;
            }
        };
    }

    /// <summary>
    /// A chip whose text isn't its markup any more: with the markup still in it (text typed in, or two chips merged by
    /// the control) it is read again as tokens and text; partly deleted, it goes whole.
    /// </summary>
    public static void Repair(FlowDocument doc)
    {
        foreach (var run in Chips(doc).ToList())
        {
            var markup = ((Token)run.Tag).ToMarkup();
            if (run.Text == markup) continue;
            if (run.Text.Contains(markup, StringComparison.Ordinal))
            {
                foreach (var piece in TokenMarkup.Parse(run.Text))
                {
                    var replacement = piece is TokenRun token ? FlowConverter.NewChip(token.Token) : new Run(((TextRun)piece).Text);
                    CopyFormat(run, replacement);
                    run.SiblingInlines.InsertBefore(run, replacement);
                }
            }
            run.SiblingInlines.Remove(run);
        }
    }

    public static void CopyFormat(TextElement from, TextElement to)
    {
        foreach (var property in FormattingProperties)
        {
            var value = from.ReadLocalValue(property);
            if (value != DependencyProperty.UnsetValue) to.SetValue(property, value);
        }
    }

    private static IEnumerable<Run> Chips(FlowDocument doc) => FlowConverter.AllParagraphs(doc.Blocks)
        .SelectMany(p => TextOffsets.Leaves(p.Inlines)).OfType<Run>().Where(r => r.Tag is Token);
}
