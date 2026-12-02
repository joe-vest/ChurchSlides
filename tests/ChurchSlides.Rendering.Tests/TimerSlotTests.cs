using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine.Timers;
using static ChurchSlides.Rendering.Tests.Models;

namespace ChurchSlides.Rendering.Tests;

/// <summary>Timer slots (C5.1 decisions 3 and 4): the reserved width, digit cells, and the drawn value.</summary>
public class TimerSlotTests
{
    private static readonly PixelSize Small = new(480, 300);
    private static readonly RectRelative Area = new(0.2, 0.25, 0.6, 0.5);
    private const double CanvasHeight = 300;

    private static RenderTimerRun Timer(string reserve, string? warning = "#FF0000", RunStyle? style = null) =>
        new() { TimerName = "Countdown", Style = style ?? Style(0.2), Reserve = reserve, WarningThresholdSeconds = 60, WarningColorHex = warning };

    private static LiveSlot SlotOf(RenderTimerRun timer, Shadow? shadow = null) =>
        Assert.Single(TextLayout.Layout(Box(Area, [Para(timer)], shadow: shadow), Small).LiveSlots);

    private static double Width(char c, RunStyle style) => new FormattedText(
        c.ToString(), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
        new Typeface(style.FontFamily), style.FontSize * CanvasHeight, Brushes.White, 1.0).WidthIncludingTrailingWhitespace;

    [Theory]
    [InlineData("0:00")]
    [InlineData("00:00")]
    [InlineData("0:00:00")]
    [InlineData(":00")]
    public void TMR_010_the_slot_is_as_wide_as_the_reserve_in_digit_cells(string reserve) => Sta.Run(() =>
    {
        var slot = SlotOf(Timer(reserve));

        var cells = TimerSlot.Cells(slot, reserve, CanvasHeight);

        Assert.True(slot.DigitWidth > 0);
        Assert.Equal(slot.Bounds.Right - cells[0].Left, slot.Bounds.Width, 1.5);
    });

    [Fact]
    public void TMR_010_the_widest_digit_sets_the_cell_width() => Sta.Run(() =>
    {
        var style = Style(0.2, font: "Georgia"); // old-style figures of different widths
        var slot = SlotOf(Timer("0:00", style: style));

        var (_, widest) = TextLayout.WidestDigit(style, CanvasHeight);
        Assert.Equal(widest, slot.DigitWidth, 3);
        for (var d = '0'; d <= '9'; d++)
            Assert.True(Width(d, style) <= slot.DigitWidth + 1e-9);
    });

    [Fact]
    public void TMR_010_each_digit_keeps_its_place_as_the_value_shortens_and_goes_negative() => Sta.Run(() =>
    {
        var slot = SlotOf(Timer("00:00"));
        string[] values = ["10:00", "9:59", ":59", "-:01"];

        var layouts = values.Select(v => TimerSlot.Cells(slot, v, CanvasHeight)).ToList();

        foreach (var cells in layouts)
        {
            Assert.Equal(slot.Bounds.Right, cells[^1].Left + cells[^1].Width, 6); // right-aligned
            Assert.Equal(':', cells[^3].Char);
        }
        for (var fromEnd = 1; fromEnd <= 3; fromEnd++) // seconds digits and the colon stay put
            Assert.Single(layouts.Select(c => Math.Round(c[^fromEnd].Left, 6)).Distinct());
        Assert.Equal(layouts[0][1].Left, layouts[1][0].Left, 6); // the 9 of 9:59 sits where the 0 of 10:00 was
        Assert.All(layouts.SelectMany(c => c).Where(c => char.IsAsciiDigit(c.Char)), c => Assert.Equal(slot.DigitWidth, c.Width, 9));
    });

    [Fact]
    public void TMR_010_a_value_longer_than_the_reserve_grows_to_the_left() => Sta.Run(() =>
    {
        var slot = SlotOf(Timer("0:00"));

        var cells = TimerSlot.Cells(slot, "1:00:00", CanvasHeight);

        Assert.True(cells[0].Left < slot.Bounds.Left - slot.DigitWidth);
        Assert.Equal(slot.Bounds.Right, cells[^1].Left + cells[^1].Width, 6);
    });

    [Fact]
    public void TMR_006_the_warning_color_applies_only_while_warning_and_only_with_a_color() => Sta.Run(() =>
    {
        var colored = SlotOf(Timer("0:00"));
        var plain = SlotOf(Timer("0:00", warning: null));

        Assert.Equal("#FF0000", TimerSlot.ColorOf(colored, new TimerDisplay(":30", true, TimerState.Running)));
        Assert.Equal("#FFFFFF", TimerSlot.ColorOf(colored, new TimerDisplay("1:30", false, TimerState.Running)));
        Assert.Equal("#FFFFFF", TimerSlot.ColorOf(plain, new TimerDisplay(":30", true, TimerState.Running)));
    });

    [Fact]
    public void TMR_010_an_empty_slot_or_value_draws_nothing() => Sta.Run(() =>
    {
        var slot = SlotOf(Timer("0:00"));

        Assert.Null(TimerSlot.Draw(slot, new TimerDisplay("", false, TimerState.Stopped), CanvasHeight));
        Assert.Null(TimerSlot.Draw(slot with { Bounds = Rect.Empty }, new TimerDisplay("5:00", false, TimerState.Stopped), CanvasHeight));
    });

    [Fact]
    public void SLD_025_TMR_006_a_warning_value_with_the_boxs_shadow_over_the_slide() => Sta.Run(() =>
    {
        var model = Slide(Solid("#1A3A6B"), Box(Area, [Para(Timer("0:00"))], shadow: new Shadow("#CC000000", 0.008, 0.008, 0.01)));
        var slide = SlideRenderer.Render(model, Small, CanvasAspect.Ratio16x10, SlideImages.None);
        var slot = Assert.Single(slide.LiveSlots);

        var drawn = TimerSlot.Draw(slot, new TimerDisplay(":42", true, TimerState.Running), slide.Canvas.Height);

        Assert.NotNull(drawn);
        Assert.True(drawn.Place.Contains(slot.Bounds.BottomRight));
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawDrawing(SlideVisual.Create(slide, Small).Drawing);
            var place = drawn.Place;
            place.Offset(slide.Canvas.X, slide.Canvas.Y);
            dc.DrawImage(drawn.Bitmap, place);
        }
        var bitmap = new RenderTargetBitmap(Small.Width, Small.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        GoldenImage.Assert("timer-slot", bitmap);
    });
}
