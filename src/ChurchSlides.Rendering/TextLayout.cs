using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Rendering;

/// <summary>
/// Where a Timer's digits go (TMR-010): the space reserved for its usual longest value. <see cref="Bounds"/> and
/// <see cref="Baseline"/> are in canvas pixels. Each digit takes a cell <see cref="DigitWidth"/> wide (the font's
/// widest digit), so digits keep their places as the value changes (C5.1 decision 3). <see cref="Shadow"/> and
/// <see cref="Outline"/> are the box's, drawn with the digits as with the baked text (SLD-025, SLD-025a).
/// </summary>
public sealed record LiveSlot(RenderTimerRun Timer, Rect Bounds, HorizontalAlign Align, double Baseline, double DigitWidth, Shadow? Shadow, Outline? Outline);

/// <summary>
/// One laid-out paragraph (SLD-024). <see cref="Origin"/> is the top-left of its text, after the indent; the list
/// marker, if any, is drawn at <see cref="MarkerOrigin"/>, on the first line's baseline. Canvas pixels.
/// <see cref="HasTimer"/>: the text holds a Timer's (transparent) reserve, so it isn't outlined; the slot draws the digits.
/// </summary>
public sealed record LaidOutParagraph(FormattedText Text, Point Origin, FormattedText? Marker, Point MarkerOrigin, bool HasTimer);

/// <summary>
/// A laid-out Text Box: its paragraphs stacked top to bottom. <see cref="Origin"/> is the top-left of the stack,
/// <see cref="Width"/> the widest line including its indent, <see cref="Height"/> the stacked height. Canvas pixels.
/// </summary>
public sealed record LaidOutBox(
    RenderTextBox Box, ImmutableArray<LaidOutParagraph> Paragraphs, Point Origin, double Width, double Height, bool Overflows, ImmutableArray<LiveSlot> LiveSlots);

/// <summary>
/// Lays out one Text Box with a <see cref="FormattedText"/> per paragraph (so each can have its own indent, C3.1L
/// decision 7) and a range setter per run (D-4, ARCH 7.2). Font sizes are fractions of canvas height (SLD-005).
/// Every paragraph takes the box's first run as its default font, and the box keeps one line height rule, as when
/// the box was a single <see cref="FormattedText"/>. Missing fonts fall back the way WPF does, the same as the editor.
/// </summary>
public static class TextLayout
{
    /// <summary>A Timer's reserve when its run has none.</summary>
    private const string DefaultReserve = "0:00";

    /// <summary>The space between a list marker's right edge and the text, as a fraction of the marker's font size.</summary>
    private const double MarkerGap = 0.3;

    private static readonly RunStyle FallbackStyle = new() { FontFamily = "Segoe UI", FontSize = 0.07, ColorHex = "#FFFFFF", Bold = false, Italic = false };

    public static LaidOutBox Layout(RenderTextBox box, PixelSize canvas)
    {
        var g = box.Geometry;
        var bounds = new Rect(g.X * canvas.Width, g.Y * canvas.Height, g.Width * canvas.Width, g.Height * canvas.Height);
        var height = canvas.Height;

        var pieces = box.Paragraphs.Select(Pieces).ToList();
        var styles = pieces.SelectMany(p => p.Ranges).Select(r => r.Run.Style).DefaultIfEmpty(FallbackStyle).ToList();
        var first = styles[0];
        double? lineHeight = Math.Abs(box.LineSpacing - 1.0) > 1e-9
            ? styles.Max(s => s.FontSize * new FontFamily(s.FontFamily).LineSpacing) * height * box.LineSpacing // the tallest run: a reading starts with a small verse number (F24)
            : null;
        var alignment = box.HAlign switch
        {
            HorizontalAlign.Left => TextAlignment.Left,
            HorizontalAlign.Right => TextAlignment.Right,
            _ => TextAlignment.Center,
        };

        var texts = new List<(FormattedText Text, double Indent, List<(int Start, int Length, RenderRun Run)> Ranges, string? Marker)>();
        for (var i = 0; i < box.Paragraphs.Length; i++)
        {
            var indent = box.Paragraphs[i].Indent * box.IndentStep * height;
            var (plain, ranges) = pieces[i];
            plain = WidestDigits(plain, ranges, height);
            var text = NewText(plain.Length == 0 ? " " : plain, first, height); // an empty paragraph keeps one line's height
            text.MaxTextWidth = Math.Max(1, bounds.Width - indent);
            text.TextAlignment = alignment;
            text.Trimming = TextTrimming.None; // the default is WordEllipsis, which the editor never does
            if (lineHeight is { } lh) text.LineHeight = lh;
            foreach (var (start, length, run) in ranges)
                ApplyStyle(text, run, start, length, height);
            texts.Add((text, indent, ranges, box.Paragraphs[i].Marker));
        }

        var totalHeight = texts.Sum(t => t.Text.Height);
        var origin = new Point(bounds.X, bounds.Y + VerticalOffset(box.VAlign, bounds.Height, totalHeight));
        var markerStyle = box.MarkerStyle ?? first;
        var paragraphs = ImmutableArray.CreateBuilder<LaidOutParagraph>(texts.Count);
        var slots = ImmutableArray.CreateBuilder<LiveSlot>();
        var y = origin.Y;
        foreach (var (text, indent, ranges, markerText) in texts)
        {
            var at = new Point(bounds.X + indent, y);
            FormattedText? marker = null;
            var markerAt = default(Point);
            if (markerText is not null)
            {
                marker = NewText(markerText, markerStyle, height);
                var gap = MarkerGap * markerStyle.FontSize * height;
                markerAt = new Point(at.X - gap - marker.WidthIncludingTrailingWhitespace, y + text.Baseline - marker.Baseline);
            }
            paragraphs.Add(new LaidOutParagraph(text, at, marker, markerAt, ranges.Any(r => r.Run is RenderTimerRun)));
            foreach (var (start, length, run) in ranges.Where(r => r.Run is RenderTimerRun))
            {
                var slot = text.BuildHighlightGeometry(at, start, length)?.Bounds ?? Rect.Empty;
                var baseline = slot.IsEmpty ? 0 : slot.Top + text.Baseline; // a Timer is alone in its box (TMR-009), so its line is the first
                slots.Add(new LiveSlot((RenderTimerRun)run, slot, box.HAlign, baseline, WidestDigit(run.Style, height).Width, box.Shadow, box.Outline));
            }
            y += text.Height;
        }

        var width = texts.Count == 0 ? 0 : texts.Max(t => t.Indent + t.Text.Width);
        var overflows = totalHeight > bounds.Height + 0.5 || width > bounds.Width + 0.5;
        return new LaidOutBox(box, paragraphs.MoveToImmutable(), origin, width, totalHeight, overflows, slots.ToImmutable());
    }

    /// <summary>
    /// The font's widest digit and its advance width, in canvas pixels (C5.1 decision 3). Kerning aside, a value drawn in
    /// cells this wide fits the reserve written with this digit.
    /// </summary>
    public static (char Digit, double Width) WidestDigit(RunStyle style, double canvasHeight)
    {
        var widest = ('0', 0.0);
        for (var d = '0'; d <= '9'; d++)
        {
            var width = NewText(d.ToString(), style, canvasHeight).WidthIncludingTrailingWhitespace;
            if (width > widest.Item2) widest = (d, width);
        }
        return widest;
    }

    /// <summary>Writes each Timer's reserve with its font's widest digit, so the slot is as wide as its digit cells.</summary>
    private static string WidestDigits(string plain, List<(int Start, int Length, RenderRun Run)> ranges, double canvasHeight)
    {
        if (!ranges.Any(r => r.Run is RenderTimerRun))
            return plain;
        var chars = plain.ToCharArray();
        foreach (var (start, length, run) in ranges.Where(r => r.Run is RenderTimerRun))
        {
            var digit = WidestDigit(run.Style, canvasHeight).Digit;
            for (var i = start; i < start + length; i++)
            {
                if (char.IsAsciiDigit(chars[i])) chars[i] = digit;
            }
        }
        return new string(chars);
    }

    /// <summary>A paragraph's text (a Timer as its reserve, <see cref="RenderTimerRun.Reserve"/>) and where each run sits in it.</summary>
    private static (string Plain, List<(int Start, int Length, RenderRun Run)> Ranges) Pieces(RenderParagraph paragraph)
    {
        var plain = new StringBuilder();
        var ranges = new List<(int Start, int Length, RenderRun Run)>();
        foreach (var run in paragraph.Runs)
        {
            var piece = run switch
            {
                RenderTextRun textRun => textRun.Text,
                RenderTimerRun timer => timer.Reserve.Length == 0 ? DefaultReserve : timer.Reserve,
                _ => "",
            };
            if (piece.Length == 0)
                continue;
            ranges.Add((plain.Length, piece.Length, run));
            plain.Append(piece);
        }
        return (plain.ToString(), ranges);
    }

    internal static FormattedText NewText(string text, RunStyle style, double canvasHeight) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, TypefaceOf(style),
            Math.Max(1, style.FontSize * canvasHeight), Paint.Brush(style.ColorHex), 1.0);

    private static void ApplyStyle(FormattedText text, RenderRun run, int start, int length, double canvasHeight)
    {
        var s = run.Style;
        text.SetFontFamily(s.FontFamily, start, length);
        text.SetFontSize(Math.Max(1, s.FontSize * canvasHeight), start, length);
        text.SetFontWeight(s.Bold ? FontWeights.Bold : FontWeights.Normal, start, length);
        text.SetFontStyle(s.Italic ? FontStyles.Italic : FontStyles.Normal, start, length);
        text.SetForegroundBrush(run is RenderTimerRun ? Brushes.Transparent : Paint.Brush(s.ColorHex), start, length);
        if (s.Underline)
            text.SetTextDecorations(TextDecorations.Underline, start, length); // SLD-021a
    }

    /// <summary>Where the text block's top goes in the box. Overflowing text starts at the top, as in the editor.</summary>
    private static double VerticalOffset(VerticalAlign align, double boxHeight, double textHeight)
    {
        var spare = Math.Max(0, boxHeight - textHeight);
        return align switch
        {
            VerticalAlign.Top => 0,
            VerticalAlign.Bottom => spare,
            _ => spare / 2,
        };
    }

    internal static Typeface TypefaceOf(RunStyle s) => new(new FontFamily(s.FontFamily),
        s.Italic ? FontStyles.Italic : FontStyles.Normal, s.Bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
}
