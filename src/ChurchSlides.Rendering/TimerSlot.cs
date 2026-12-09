using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.Engine.Timers;

namespace ChurchSlides.Rendering;

/// <summary>A Timer value drawn for its slot: a small frozen bitmap and where it goes, in canvas pixels.</summary>
public sealed record DrawnSlot(BitmapSource Bitmap, Rect Place);

/// <summary>One character's cell in a drawn value: its left edge and width in canvas pixels.</summary>
public sealed record SlotCell(char Char, double Left, double Width);

/// <summary>
/// Draws a Timer's value into a small bitmap (C5.1 decision 4), so a tick costs one small upload and a fade costs the
/// compositor nothing more. Each digit sits centred in a cell as wide as the font's widest digit; the colon and minus
/// keep their own widths; the value is right-aligned on the slot's right edge, so a longer value grows to the left
/// (decision 3, TMR-010). The warning color applies at or below the threshold when the Timer has one (TMR-006). The
/// box's shadow and outline are drawn as on the baked text (SLD-025, SLD-025a). Call on the UI thread or another STA thread.
/// </summary>
public static class TimerSlot
{
    /// <summary>Room around the digits for italic overhang and anti-aliasing, as a fraction of the font size.</summary>
    private const double Margin = 0.25;

    /// <summary>The text color the value takes: the warning color while warning, else the run's color.</summary>
    public static string ColorOf(LiveSlot slot, TimerDisplay display) =>
        display.IsWarning && slot.Timer.WarningColorHex is { } warning ? warning : slot.Timer.Style.ColorHex;

    /// <summary>
    /// Where each character of <paramref name="text"/> goes (decision 3): a digit in a cell <see cref="LiveSlot.DigitWidth"/>
    /// wide, anything else at its own width, the last cell ending on the slot's right edge.
    /// </summary>
    public static IReadOnlyList<SlotCell> Cells(LiveSlot slot, string text, double canvasHeight)
    {
        var widths = text.Select(c => char.IsAsciiDigit(c) ? slot.DigitWidth
            : TextLayout.NewText(c.ToString(), slot.Timer.Style, canvasHeight).WidthIncludingTrailingWhitespace).ToList();
        var x = slot.Bounds.Right - widths.Sum();
        var cells = new List<SlotCell>(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            cells.Add(new SlotCell(text[i], x, widths[i]));
            x += widths[i];
        }
        return cells;
    }

    public static DrawnSlot? Draw(LiveSlot slot, TimerDisplay display, double canvasHeight)
    {
        if (slot.Bounds.IsEmpty || display.Text.Length == 0)
            return null;

        var style = slot.Timer.Style with { ColorHex = ColorOf(slot, display) };
        var cells = Cells(slot, display.Text, canvasHeight);

        var fontSize = Math.Max(1, style.FontSize * canvasHeight);
        var shadow = slot.Shadow is { } s ? (Math.Abs(s.OffsetX) + Math.Abs(s.OffsetY) + (s.Blur * 2)) * canvasHeight : 0;
        var outline = slot.Outline is { } o ? Math.Max(0, o.Thickness) * canvasHeight : 0;
        var pad = (Margin * fontSize) + shadow + outline;
        var left = Math.Floor(cells[0].Left - pad);
        var top = Math.Floor(slot.Bounds.Top - pad);
        var place = new Rect(left, top, Math.Ceiling(slot.Bounds.Right + pad) - left, Math.Ceiling(slot.Bounds.Bottom + pad) - top);

        var visual = new DrawingVisual { Effect = SlideRenderer.ShadowEffect(slot.Shadow, (int)canvasHeight) };
        var pen = SlideRenderer.OutlinePen(slot.Outline, canvasHeight);
        using (var dc = visual.RenderOpen())
        {
            foreach (var cell in cells)
            {
                var glyph = TextLayout.NewText(cell.Char.ToString(), style, canvasHeight);
                var x = cell.Left + ((cell.Width - glyph.WidthIncludingTrailingWhitespace) / 2) - left;
                SlideRenderer.DrawText(dc, glyph, new Point(x, slot.Baseline - glyph.Baseline - top), pen);
            }
        }

        var bitmap = new RenderTargetBitmap((int)place.Width, (int)place.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return new DrawnSlot(bitmap, place);
    }
}
