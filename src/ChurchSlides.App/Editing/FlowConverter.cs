using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Text;
using DomainInline = ChurchSlides.Domain.Text.Inline;
using DomainParagraph = ChurchSlides.Domain.Text.Paragraph;
using WpfInline = System.Windows.Documents.Inline;
using WpfParagraph = System.Windows.Documents.Paragraph;

namespace ChurchSlides.App.Editing;

/// <summary>
/// <see cref="RichText"/> ⇄ <see cref="FlowDocument"/> (D-3). The document is only the editing surface. It carries the
/// Template defaults and the Text Box's overrides, so a run reads back only what was set on it or on an element below
/// the document (TPL-024). Tokens are shaded runs tagged with their token (G0, S3-2).
/// </summary>
public static class FlowConverter
{
    // ---- Model → document ----

    public static FlowDocument ToDocument(RichText text, TextDefaults defaults, SlideTextBox box, double canvasHeight)
    {
        var doc = new FlowDocument
        {
            PagePadding = new Thickness(0),
            FontFamily = new FontFamily(defaults.FontFamily),
            FontSize = defaults.FontSizeRelative * canvasHeight,
            Foreground = BrushOf(defaults.ColorHex),
            FontWeight = defaults.Bold ? FontWeights.Bold : FontWeights.Normal,
            FontStyle = defaults.Italic ? FontStyles.Italic : FontStyles.Normal,
            TextAlignment = Alignment(box.HAlign ?? defaults.HAlign),
        };
        TextOptions.SetTextFormattingMode(doc, TextFormattingMode.Ideal);

        // The renderer's rule (TextLayout): a uniform line height from the first run's font, unless spacing is 1.
        var lineSpacing = box.LineSpacing ?? defaults.LineSpacing;
        if (Math.Abs(lineSpacing - 1.0) > 1e-9)
        {
            var first = text.Paragraphs.SelectMany(p => p.Inlines).FirstOrDefault(i => i is not TextRun { Text.Length: 0 })?.Format;
            var family = first?.FontFamily ?? defaults.FontFamily;
            var size = first?.FontSize ?? defaults.FontSizeRelative;
            doc.LineHeight = Math.Max(1, size * canvasHeight * new FontFamily(family).LineSpacing * lineSpacing);
            doc.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        }

        // Lists (SLD-024, C3.1L decisions 3 and 5): consecutive list paragraphs of one kind and level share a WPF List,
        // whose padding holds the marker in the last level's space. Indent steps are 1.5 × the default size, as in
        // the renderer, and WPF draws the markers in the document's font, size and color, as the renderer does.
        var paragraphs = text.Paragraphs.IsDefaultOrEmpty ? [new DomainParagraph()] : text.Paragraphs;
        var step = IndentStep(doc);
        var numbers = ListNumbering.Numbers(paragraphs);
        List? list = null;
        for (var i = 0; i < paragraphs.Length; i++)
        {
            var p = paragraphs[i];
            var level = p.ClampedIndent();
            var paragraph = new WpfParagraph { Margin = new Thickness(p.List is null ? level * step : 0, 0, 0, 0) };
            foreach (var inline in p.Inlines)
                paragraph.Inlines.AddRange(ToInlines(inline, canvasHeight));

            if (p.List is not { } kind)
            {
                list = null;
                doc.Blocks.Add(paragraph);
                continue;
            }
            var marker = MarkerOf(kind, level);
            var margin = (level - 1) * step;
            if (list is null || list.MarkerStyle != marker || Math.Abs(list.Margin.Left - margin) > 0.01)
            {
                list = new List
                {
                    MarkerStyle = marker,
                    Margin = new Thickness(margin, 0, 0, 0),
                    Padding = new Thickness(step, 0, 0, 0),
                    StartIndex = Math.Max(1, numbers[i]),
                };
                doc.Blocks.Add(list);
            }
            list.ListItems.Add(new ListItem(paragraph) { Margin = new Thickness(0) });
        }
        return doc;
    }

    /// <summary>
    /// A token as shown in the editor: its markup in a shaded run, with the token in <c>Tag</c>. A new brush per chip,
    /// so the control doesn't merge two chips side by side (it merges runs whose formatting values are equal).
    /// </summary>
    public static Run NewChip(Token token) => new(token.ToMarkup()) { Tag = token, Background = NewChipShade() };

    private static Brush NewChipShade() => Frozen(new SolidColorBrush(Color.FromArgb(110, 90, 160, 255)));

    /// <summary>Sets the format's values locally on the element. Unset values stay unset.</summary>
    public static void ApplyFormat(TextElement element, RunFormat? format, double canvasHeight)
    {
        if (format is null) return;
        if (format.FontFamily is { } family) element.FontFamily = new FontFamily(family);
        if (format.FontSize is { } size) element.FontSize = Math.Max(1, size * canvasHeight);
        if (format.ColorHex is { } color) element.Foreground = BrushOf(color);
        if (format.Bold is { } bold) element.FontWeight = bold ? FontWeights.Bold : FontWeights.Normal;
        if (format.Italic is { } italic) element.FontStyle = italic ? FontStyles.Italic : FontStyles.Normal;
        if (format.Underline is { } underline) element.SetValue(WpfInline.TextDecorationsProperty, Decorations(underline));
    }

    /// <summary>Underline, or an empty collection for an explicit "not underlined" (SLD-021a).</summary>
    public static TextDecorationCollection Decorations(bool underline) =>
        underline ? TextDecorations.Underline : Frozen(new TextDecorationCollection());

    /// <summary>One indent level: 1.5 × the document's (the Template's) font size, as the renderer's IndentStep.</summary>
    private static double IndentStep(FlowDocument doc) => 1.5 * doc.FontSize;

    /// <summary>WPF's own markers by kind and level (decision 3), the same as <see cref="ListNumbering"/> gives.</summary>
    private static TextMarkerStyle MarkerOf(ListKind kind, int level) => kind switch
    {
        ListKind.Bullet => level switch { 1 => TextMarkerStyle.Disc, 2 => TextMarkerStyle.Circle, _ => TextMarkerStyle.Square },
        _ => level switch { 2 => TextMarkerStyle.LowerLatin, 3 => TextMarkerStyle.LowerRoman, _ => TextMarkerStyle.Decimal },
    };

    private static ListKind? KindOf(TextMarkerStyle marker) => marker switch
    {
        TextMarkerStyle.None => null,
        TextMarkerStyle.Disc or TextMarkerStyle.Circle or TextMarkerStyle.Square or TextMarkerStyle.Box => ListKind.Bullet,
        _ => ListKind.Number,
    };

    private static TextAlignment Alignment(HorizontalAlign align) => align switch
    {
        HorizontalAlign.Left => TextAlignment.Left,
        HorizontalAlign.Right => TextAlignment.Right,
        _ => TextAlignment.Center,
    };

    /// <summary>A model inline as editor inlines: a line break in a text run (<c>\n</c>) is a WPF LineBreak (SLD-021b).</summary>
    private static List<WpfInline> ToInlines(DomainInline inline, double canvasHeight)
    {
        var result = new List<WpfInline>();
        switch (inline)
        {
            case TextRun run:
                var lines = run.Text.Split('\n');
                for (var i = 0; i < lines.Length; i++)
                {
                    if (i > 0) result.Add(new LineBreak());
                    if (lines[i].Length > 0) result.Add(new Run(lines[i]));
                }
                break;
            case TokenRun token:
                result.Add(NewChip(token.Token));
                break;
        }
        foreach (var wpf in result) ApplyFormat(wpf, inline.Format, canvasHeight);
        return result;
    }

    // ---- Document → model ----

    /// <summary>
    /// The document as normalized rich text. A LineBreak (Shift+Enter) is a <c>\n</c> in a text run, a line break
    /// within the paragraph (SLD-021b); sections a paste brought in are flattened to their paragraphs; token markup is
    /// read as tokens wherever it is (the control merges neighbouring chips and pastes lose the tag). Lists are read back as list
    /// paragraphs (SLD-024): the kind from the marker, the level from the left margins plus one per enclosing list,
    /// since a paste may nest lists. A list without a marker reads as indented plain paragraphs.
    /// </summary>
    public static RichText ToModel(FlowDocument doc, double canvasHeight)
    {
        var paragraphs = ImmutableArray.CreateBuilder<DomainParagraph>();
        var step = IndentStep(doc);

        int Levels(Thickness margin) =>
            double.IsNaN(margin.Left) ? 0 : (int)Math.Max(0, Math.Round(margin.Left / step, MidpointRounding.AwayFromZero));

        void Read(BlockCollection blocks, int level, ListKind? kind)
        {
            foreach (var block in blocks)
            {
                switch (block)
                {
                    case WpfParagraph p:
                        ReadParagraph(p, kind, level + Levels(p.Margin));
                        break;
                    case Section s:
                        Read(s.Blocks, level + Levels(s.Margin), kind);
                        break;
                    case List l:
                        foreach (var item in l.ListItems)
                            Read(item.Blocks, level + Levels(l.Margin) + 1, KindOf(l.MarkerStyle));
                        break;
                }
            }
        }

        void ReadParagraph(WpfParagraph block, ListKind? kind, int indent)
        {
            var inlines = TextOffsets.Leaves(block.Inlines).Select(leaf => ReadInline(leaf, canvasHeight)).OfType<DomainInline>();
            paragraphs.Add(new DomainParagraph { Inlines = [.. inlines], List = kind, Indent = indent });
        }

        Read(doc.Blocks, 0, null);
        return RichTextEdit.Normalize(new RichText { Paragraphs = paragraphs.ToImmutable() });
    }

    /// <summary>Paragraphs in order, including any inside lists or sections.</summary>
    public static IEnumerable<WpfParagraph> AllParagraphs(BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case WpfParagraph p:
                    yield return p;
                    break;
                case Section s:
                    foreach (var p in AllParagraphs(s.Blocks)) yield return p;
                    break;
                case List l:
                    foreach (var p in l.ListItems.SelectMany(item => AllParagraphs(item.Blocks))) yield return p;
                    break;
            }
        }
    }

    /// <summary>The token an editor run stands for, if its text is still exactly the token's markup.</summary>
    public static Token? TokenOf(WpfInline inline) =>
        inline is Run { Tag: Token token } run && run.Text == token.ToMarkup() ? token : null;

    /// <summary>A leaf as a model inline. Text runs may still hold markup; <see cref="RichTextEdit.Normalize"/> reads it.</summary>
    private static DomainInline? ReadInline(WpfInline leaf, double canvasHeight)
    {
        var format = ReadFormat(leaf, canvasHeight);
        if (TokenOf(leaf) is { } token) return new TokenRun { Token = token, Format = format };
        return leaf switch
        {
            Run run => new TextRun { Text = run.Text, Format = format },
            LineBreak => new TextRun { Text = "\n", Format = format },
            _ => null,
        };
    }

    /// <summary>
    /// Formatting set on the inline or an element between it and the document (the control puts whole-paragraph
    /// formatting on the Paragraph or a Span). The nearest local value wins.
    /// </summary>
    private static RunFormat? ReadFormat(WpfInline inline, double canvasHeight)
    {
        object? Local(DependencyProperty property)
        {
            // FlowDocument isn't a TextElement, so the walk stops below it.
            for (var e = (TextElement?)inline; e is not null; e = e.Parent as TextElement)
            {
                var value = e.ReadLocalValue(property);
                if (value != DependencyProperty.UnsetValue) return value;
            }
            return null;
        }

        var format = new RunFormat
        {
            FontFamily = (Local(TextElement.FontFamilyProperty) as FontFamily)?.Source,
            FontSize = Local(TextElement.FontSizeProperty) is double size ? Math.Round(size / canvasHeight, 6) : null,
            ColorHex = Local(TextElement.ForegroundProperty) is SolidColorBrush brush ? HexOf(brush.Color) : null,
            Bold = Local(TextElement.FontWeightProperty) is FontWeight weight ? weight.ToOpenTypeWeight() >= 600 : null,
            Italic = Local(TextElement.FontStyleProperty) is FontStyle style ? style != FontStyles.Normal : null,
            Underline = Local(WpfInline.TextDecorationsProperty) is TextDecorationCollection decorations ? decorations.Count > 0 : null,
        };
        return format == RunFormat.None ? null : format;
    }

    // ---- Colors ----

    /// <summary>The model's color as a brush; an unreadable color shows white, as in the renderer.</summary>
    public static SolidColorBrush BrushOf(string hex)
    {
        Color color;
        try
        {
            color = (Color)ColorConverter.ConvertFromString(hex);
        }
        catch (FormatException)
        {
            color = Colors.White;
        }
        return Frozen(new SolidColorBrush(color));
    }

    public static string HexOf(Color c) => c.A == 255
        ? string.Create(CultureInfo.InvariantCulture, $"#{c.R:X2}{c.G:X2}{c.B:X2}")
        : string.Create(CultureInfo.InvariantCulture, $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}");

    private static T Frozen<T>(T f) where T : Freezable
    {
        f.Freeze();
        return f;
    }
}
