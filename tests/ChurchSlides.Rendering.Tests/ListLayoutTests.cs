using System.Windows;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using static ChurchSlides.Rendering.Tests.Models;

namespace ChurchSlides.Rendering.Tests;

/// <summary>Lists, indent and underline in the renderer (C3.1La: SLD-024, SLD-021a, SLD-028, TMR-010).</summary>
public class ListLayoutTests
{
    private static readonly PixelSize Canvas = new(1440, 900);
    private static readonly RectRelative Area = new(0.1, 0.1, 0.8, 0.8);
    private static readonly Rect AreaPx = new(144, 90, 1152, 720);
    private const double Step = 1.5 * 0.07 * 900; // the box's indent step in pixels

    private static LaidOutBox Lay(RenderTextBox box) => Sta.Run(() => TextLayout.Layout(box, Canvas));

    [Fact]
    public void SLD_024_level_2_text_starts_one_indent_step_right_of_level_1()
    {
        var laid = Lay(Box(Area, [Item(1, "1.", "Rejoice"), Item(2, "◦", "always"), Para(Text("plain"))], HorizontalAlign.Left));

        Assert.Equal(AreaPx.X + Step, laid.Paragraphs[0].Origin.X, 3);
        Assert.Equal(AreaPx.X + (2 * Step), laid.Paragraphs[1].Origin.X, 3);
        Assert.Equal(AreaPx.X, laid.Paragraphs[2].Origin.X, 3);
        Assert.Null(laid.Paragraphs[2].Marker);
    }

    [Fact]
    public void SLD_024_paragraphs_stack_top_to_bottom()
    {
        var laid = Lay(Box(Area, [Item(1, "1.", "one"), Item(1, "2.", "two")], HorizontalAlign.Left, VerticalAlign.Top));

        Assert.Equal(AreaPx.Y, laid.Paragraphs[0].Origin.Y, 3);
        Assert.Equal(laid.Paragraphs[0].Origin.Y + laid.Paragraphs[0].Text.Height, laid.Paragraphs[1].Origin.Y, 3);
        Assert.Equal(laid.Paragraphs.Sum(p => p.Text.Height), laid.Height, 3);
    }

    /// <summary>F24: a reading starts with a small verse number; its lines must not run together (SCR-010).</summary>
    [Fact]
    public void SLD_023_line_spacing_follows_the_largest_run_not_the_first_one()
    {
        var words = Text("The LORD is my shepherd");
        var number = words with { Text = "1 ", Style = words.Style with { FontSize = words.Style.FontSize * 0.3 } };

        var plain = Lay(Box(Area, [Para(words)]) with { LineSpacing = 1.2 });
        var numbered = Lay(Box(Area, [Para(number, words)]) with { LineSpacing = 1.2 });

        Assert.Equal(plain.Height, numbered.Height, 3);
    }

    [Fact]
    public void SLD_024_an_indented_paragraph_is_narrower_and_wraps_earlier()
    {
        const string Long = "Do not be anxious about anything, but in every situation, by prayer and petition, with thanksgiving";
        var laid = Lay(Box(Area, [Para(Text(Long)), Item(3, null, Long)], HorizontalAlign.Left));

        Assert.Equal(AreaPx.Width, laid.Paragraphs[0].Text.MaxTextWidth, 3);
        Assert.Equal(AreaPx.Width - (3 * Step), laid.Paragraphs[1].Text.MaxTextWidth, 3);
        Assert.True(laid.Paragraphs[1].Text.Height > laid.Paragraphs[0].Text.Height, "the indented copy wraps onto more lines");
    }

    [Fact]
    public void SLD_024_in_a_centered_box_the_marker_sits_at_the_left_and_the_text_is_centered_after_the_indent()
    {
        var laid = Lay(Box(Area, [Item(1, "1.", "Rejoice")], HorizontalAlign.Center));
        var p = laid.Paragraphs[0];

        Assert.NotNull(p.Marker);
        Assert.InRange(p.MarkerOrigin.X, AreaPx.X, AreaPx.X + Step);
        Assert.True(p.MarkerOrigin.X + p.Marker!.Width <= AreaPx.X + Step, "the marker ends inside the indent");
        Assert.Equal(AreaPx.X + Step, p.Origin.X, 3);
        Assert.Equal(TextAlignment.Center, p.Text.TextAlignment);
        Assert.Equal(AreaPx.Width - Step, p.Text.MaxTextWidth, 3);
    }

    [Fact]
    public void SLD_024_the_marker_sits_on_the_first_lines_baseline_even_beside_a_bigger_run()
    {
        var laid = Lay(Box(Area, [Item(1, "•", "Big", Style(0.15))], HorizontalAlign.Left));
        var p = laid.Paragraphs[0];

        Assert.Equal(p.Origin.Y + p.Text.Baseline, p.MarkerOrigin.Y + p.Marker!.Baseline, 3);
    }

    [Fact]
    public void SLD_024_an_empty_paragraph_keeps_one_lines_height()
    {
        var one = Lay(Box(Area, [Para(Text("a"))]));
        var three = Lay(Box(Area, [Para(Text("a")), Para(), Para(Text("b"))]));

        Assert.Equal(3 * one.Height, three.Height, 1);
    }

    [Fact]
    public void SLD_028_overflow_counts_the_stacked_height_of_all_paragraphs()
    {
        var shallow = new RectRelative(0.1, 0.1, 0.8, 0.2); // 180 px: two lines of 0.07 fit, three don't
        Assert.False(Lay(Box(shallow, [Item(1, "1.", "one"), Item(1, "2.", "two")])).Overflows);
        Assert.True(Lay(Box(shallow, [Item(1, "1.", "one"), Item(1, "2.", "two"), Item(1, "3.", "three")])).Overflows);
    }

    [Fact]
    public void SLD_028_an_indent_wider_than_the_box_leaves_a_1_px_width_and_overflows()
    {
        var narrow = new RectRelative(0.1, 0.1, 0.1, 0.8); // 144 px, less than two steps
        var laid = Lay(Box(narrow, [Item(2, "◦", "text")]));

        Assert.Equal(1, laid.Paragraphs[0].Text.MaxTextWidth);
        Assert.True(laid.Overflows);
    }

    [Fact]
    public void TMR_010_a_timer_in_a_later_paragraph_gets_its_slot_on_that_paragraphs_line()
    {
        var timer = new RenderTimerRun { TimerName = "countdown", Style = Style() };
        var laid = Lay(Box(Area, [Para(Text("Starts in")), Para(timer)]));

        var slot = Assert.Single(laid.LiveSlots);
        var second = laid.Paragraphs[1];
        Assert.InRange(slot.Bounds.Top, second.Origin.Y - 1, second.Origin.Y + second.Text.Height);
    }

    [Fact]
    public void SLD_021a_underline_adds_ink_below_the_text()
    {
        var area = new RectRelative(0.1, 0.1, 0.8, 0.3);
        var (plain, underlined) = Sta.Run(() => (
            SlideRenderer.Render(Slide(Solid("#000000"), Box(area, [Para(Text("mmmm", Style(0.2)))])), Canvas, CanvasAspect.Ratio16x10, SlideImages.None),
            SlideRenderer.Render(Slide(Solid("#000000"), Box(area, [Para(Text("mmmm", Style(0.2, underline: true)))])), Canvas, CanvasAspect.Ratio16x10, SlideImages.None)));

        Assert.True(Ink(underlined.Text) > Ink(plain.Text) * 1.05, "the underline is drawn");
    }

    private static int Ink(System.Windows.Media.Imaging.BitmapSource layer)
    {
        var pixels = Pixels.Bgra(layer);
        var ink = 0;
        for (var i = 3; i < pixels.Length; i += 4)
        {
            if (pixels[i] > 128) ink++;
        }
        return ink;
    }
}
