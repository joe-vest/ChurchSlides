using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Rendering;

/// <summary>
/// Where a Timer's digits go (TMR-010). C2.1 reserves the space; C5.1 draws the value each second.
/// <see cref="Bounds"/> is in canvas pixels.
/// </summary>
public sealed record LiveSlot(RenderTimerRun Timer, Rect Bounds, HorizontalAlign Align);

/// <summary>A laid-out Text Box. <see cref="Origin"/> is in canvas pixels.</summary>
public sealed record LaidOutBox(RenderTextBox Box, FormattedText Text, Point Origin, bool Overflows, ImmutableArray<LiveSlot> LiveSlots);

/// <summary>
/// Lays out one Text Box with a single <see cref="FormattedText"/> and a range setter per run (D-4,
/// ARCH 7.2). Font sizes are fractions of canvas height (SLD-005). Missing fonts fall back the way
/// WPF does, the same as the editor.
/// </summary>
public static class TextLayout
{
    /// <summary>Reserves a Timer's width. Wide enough for <c>h:mm:ss</c>, the longest common value (TMR-009).</summary>
    public const string TimerPlaceholder = "0:00:00";

    private static readonly RunStyle FallbackStyle = new() { FontFamily = "Segoe UI", FontSize = 0.07, ColorHex = "#FFFFFF", Bold = false, Italic = false };

    public static LaidOutBox Layout(RenderTextBox box, PixelSize canvas)
    {
        var g = box.Geometry;
        var bounds = new Rect(g.X * canvas.Width, g.Y * canvas.Height, g.Width * canvas.Width, g.Height * canvas.Height);

        var plain = new StringBuilder();
        var ranges = new List<(int Start, int Length, RenderRun Run)>();
        for (var i = 0; i < box.Paragraphs.Length; i++)
        {
            if (i > 0)
                plain.Append('\n');
            foreach (var run in box.Paragraphs[i].Runs)
            {
                var piece = run switch
                {
                    RenderTextRun textRun => textRun.Text,
                    RenderTimerRun => TimerPlaceholder,
                    _ => "",
                };
                if (piece.Length == 0)
                    continue;
                ranges.Add((plain.Length, piece.Length, run));
                plain.Append(piece);
            }
        }

        var first = ranges.Count > 0 ? ranges[0].Run.Style : FallbackStyle;
        var height = canvas.Height;
        var text = new FormattedText(plain.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, TypefaceOf(first),
            Math.Max(1, first.FontSize * height), Paint.Brush(first.ColorHex), 1.0)
        {
            MaxTextWidth = Math.Max(1, bounds.Width),
            TextAlignment = box.HAlign switch
            {
                HorizontalAlign.Left => TextAlignment.Left,
                HorizontalAlign.Right => TextAlignment.Right,
                _ => TextAlignment.Center,
            },
            Trimming = TextTrimming.None, // the default is WordEllipsis, which the editor never does
        };
        if (Math.Abs(box.LineSpacing - 1.0) > 1e-9)
            text.LineHeight = first.FontSize * height * new FontFamily(first.FontFamily).LineSpacing * box.LineSpacing;

        foreach (var (start, length, run) in ranges)
        {
            var s = run.Style;
            text.SetFontFamily(s.FontFamily, start, length);
            text.SetFontSize(Math.Max(1, s.FontSize * height), start, length);
            text.SetFontWeight(s.Bold ? FontWeights.Bold : FontWeights.Normal, start, length);
            text.SetFontStyle(s.Italic ? FontStyles.Italic : FontStyles.Normal, start, length);
            text.SetForegroundBrush(run is RenderTimerRun ? Brushes.Transparent : Paint.Brush(s.ColorHex), start, length);
        }

        var origin = new Point(bounds.X, bounds.Y + VerticalOffset(box.VAlign, bounds.Height, text.Height));
        var slots = ranges
            .Where(r => r.Run is RenderTimerRun)
            .Select(r => new LiveSlot((RenderTimerRun)r.Run, text.BuildHighlightGeometry(origin, r.Start, r.Length)?.Bounds ?? Rect.Empty, box.HAlign))
            .ToImmutableArray();
        var overflows = text.Height > bounds.Height + 0.5 || text.Width > bounds.Width + 0.5;
        return new LaidOutBox(box, text, origin, overflows, slots);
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

    private static Typeface TypefaceOf(RunStyle s) => new(new FontFamily(s.FontFamily),
        s.Italic ? FontStyles.Italic : FontStyles.Normal, s.Bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
}
