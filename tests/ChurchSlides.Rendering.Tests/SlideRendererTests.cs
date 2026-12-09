using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using Xunit.Abstractions;
using static ChurchSlides.Rendering.Tests.Models;

namespace ChurchSlides.Rendering.Tests;

public class SlideRendererTests(ITestOutputHelper output)
{
    private static readonly PixelSize Output1440 = new(1440, 900);

    [Fact]
    public void SLD_002_text_layer_is_canvas_sized_and_placed_in_the_letterboxed_canvas()
    {
        var slide = Sta.Run(() => SlideRenderer.Render(Slide(Solid("#000080"), Box(Main, Lines(Verse))), new PixelSize(1920, 1080), CanvasAspect.Ratio16x10, SlideImages.None));

        Assert.Equal(new Rect(96, 0, 1728, 1080), slide.Canvas);
        Assert.Equal(1728, slide.Text.PixelWidth);
        Assert.Equal(1080, slide.Text.PixelHeight);
        Assert.True(slide.Text.IsFrozen);
    }

    [Fact]
    public void SLD_005_font_size_scales_with_canvas_height()
    {
        var model = Slide(Solid("#000000"), Box(Main, Lines(Verse + " and some more words to make the lines wrap at the box width")));

        var (small, large) = Sta.Run(() => (
            TextLayout.Layout(model.TextBoxes[0], new PixelSize(1280, 800)),
            TextLayout.Layout(model.TextBoxes[0], new PixelSize(1920, 1200))));

        Assert.Equal(small.Height / 800, large.Height / 1200, 2);
        Assert.Equal(small.Width / 1280, large.Width / 1920, 2);
        Assert.True(large.Height > 4 * 0.07 * 1200, "more lines than paragraphs: the long line wrapped");
    }

    [Fact]
    public void SLD_025_a_shadow_adds_dark_ink_below_right_of_the_text_and_none_when_unset()
    {
        var shadow = new Shadow("#FF000000", 0.01, 0.01, 0);
        var box = new RectRelative(0.1, 0.1, 0.8, 0.8);
        var (plain, shadowed) = Sta.Run(() => (
            SlideRenderer.Render(Slide(Solid("#1A3A6B"), Box(box, Lines("I", Style(0.5, bold: true)))), Output1440, CanvasAspect.Ratio16x10, SlideImages.None),
            SlideRenderer.Render(Slide(Solid("#1A3A6B"), Box(box, Lines("I", Style(0.5, bold: true)), shadow: shadow)), Output1440, CanvasAspect.Ratio16x10, SlideImages.None)));

        var (plainInk, plainDark) = Ink(plain.Text);
        var (shadowInk, shadowDark) = Ink(shadowed.Text);
        Assert.Equal(0, plainDark); // white text only: no shadow drawn when unset
        Assert.True(shadowDark > plainInk / 10, $"shadow pixels {shadowDark}, text pixels {plainInk}");
        Assert.InRange(shadowInk - shadowDark, plainInk * 0.9, plainInk * 1.1); // the text itself is unchanged
    }

    // ---- Outline (SLD-025a, C10.5) ----

    private static readonly Outline RedOutline = new("#FF0000", 0.01);
    private static readonly RectRelative BigBox = new(0.1, 0.1, 0.8, 0.8);

    private static RenderedSlide RenderI(Outline? outline = null, Shadow? shadow = null, PixelSize? output = null) =>
        Sta.Run(() => SlideRenderer.Render(Slide(Solid("#1A3A6B"), Box(BigBox, Lines("I", Style(0.5, bold: true)), outline: outline, shadow: shadow)),
            output ?? Output1440, CanvasAspect.Ratio16x10, SlideImages.None));

    private static bool IsRed(byte[] p, int i) => p[i + 3] > 200 && p[i + 2] > 150 && p[i + 1] < 80 && p[i] < 80;

    private static bool IsWhite(byte[] p, int i) => p[i + 3] == 255 && p[i] > 245 && p[i + 1] > 245 && p[i + 2] > 245;

    private static int Count(System.Windows.Media.Imaging.BitmapSource layer, Func<byte[], int, bool> test)
    {
        var pixels = Pixels.Bgra(layer);
        var n = 0;
        for (var i = 0; i < pixels.Length; i += 4)
        {
            if (test(pixels, i)) n++;
        }
        return n;
    }

    [Fact]
    public void SLD_025a_an_outline_adds_its_color_around_the_letters_and_none_when_unset()
    {
        var plain = RenderI();
        var outlined = RenderI(RedOutline);

        Assert.Equal(0, Count(plain.Text, IsRed));
        var red = Count(outlined.Text, IsRed);
        var white = Count(plain.Text, IsWhite);
        Assert.True(red > white / 10, $"outline pixels {red}, letter pixels {white}");
    }

    [Fact]
    public void SLD_025a_the_fill_inside_the_letters_is_unchanged_by_an_outline()
    {
        var plain = Pixels.Bgra(RenderI().Text);
        var outlined = Pixels.Bgra(RenderI(RedOutline).Text);

        Assert.Equal(plain.Length, outlined.Length);
        var whiteInPlain = 0;
        var whiteInOutlined = 0;
        for (var i = 0; i < plain.Length; i += 4)
        {
            if (!IsWhite(plain, i)) continue;
            whiteInPlain++;
            if (IsWhite(outlined, i)) whiteInOutlined++;
        }
        Assert.True(whiteInPlain > 1000);
        Assert.InRange(whiteInOutlined, whiteInPlain * 0.98, whiteInPlain); // only edge pixels may change; the letters don't thin
    }

    /// <summary>Opaque columns in the middle row of a text layer (the stem of the I).</summary>
    private static int InkWidth(System.Windows.Media.Imaging.BitmapSource layer)
    {
        var pixels = Pixels.Bgra(layer);
        var row = layer.PixelHeight / 2 * layer.PixelWidth * 4;
        var n = 0;
        for (var x = 0; x < layer.PixelWidth; x++)
        {
            if (pixels[row + (x * 4) + 3] > 128) n++;
        }
        return n;
    }

    [Fact]
    public void SLD_025a_width_scales_with_the_canvas()
    {
        var large = new PixelSize(1728, 1080);
        var small = new PixelSize(864, 540);

        var bandLarge = (InkWidth(RenderI(RedOutline, output: large).Text) - InkWidth(RenderI(output: large).Text)) / 2.0;
        var bandSmall = (InkWidth(RenderI(RedOutline, output: small).Text) - InkWidth(RenderI(output: small).Text)) / 2.0;

        Assert.InRange(bandLarge, (RedOutline.Thickness * 1080) - 1.5, (RedOutline.Thickness * 1080) + 1.5); // the visible width outside the letters
        Assert.InRange(bandLarge / bandSmall, 1.7, 2.3);
    }

    [Fact]
    public void SLD_025a_SLD_025_outline_and_shadow_together()
    {
        var slide = RenderI(RedOutline, new Shadow("#FF000000", 0.03, 0.03, 0));

        Assert.True(Count(slide.Text, IsRed) > 100);
        Assert.True(Count(slide.Text, (p, i) => p[i + 3] > 200 && p[i] < 40 && p[i + 1] < 40 && p[i + 2] < 40) > 100, "the shadow falls from the outlined letters");
        Assert.True(Count(slide.Text, IsWhite) > 1000);
    }

    [Fact]
    public void SLD_025a_list_markers_are_outlined()
    {
        RenderedSlide MarkerOnly(Outline? outline) => Sta.Run(() => SlideRenderer.Render(
            Slide(Solid("#000000"), Box(BigBox, [Item(1, "1.", " ")], HorizontalAlign.Left, markerStyle: Style(0.3), outline: outline)),
            Output1440, CanvasAspect.Ratio16x10, SlideImages.None));

        Assert.Equal(0, Count(MarkerOnly(null).Text, IsRed));
        Assert.True(Count(MarkerOnly(RedOutline).Text, IsRed) > 100);
    }

    /// <summary>Opaque pixels in a text layer, and how many of them are dark (shadow, not white text).</summary>
    private static (int Ink, int Dark) Ink(System.Windows.Media.Imaging.BitmapSource layer)
    {
        var pixels = Pixels.Bgra(layer);
        int ink = 0, dark = 0;
        for (var i = 0; i < pixels.Length; i += 4)
        {
            if (pixels[i + 3] < 200) continue;
            ink++;
            if (pixels[i + 2] < 64) dark++;
        }
        return (ink, dark);
    }

    [Fact]
    public void SLD_028_text_that_does_not_fit_its_box_is_reported_as_overflowing()
    {
        var id = Id<SlideTextBox>.New();
        var fits = Box(Main, Lines("Short"));
        var tooMuch = Box(new RectRelative(0.1, 0.1, 0.3, 0.1), Lines(Verse), id: id);

        var slide = Sta.Run(() => SlideRenderer.Render(Slide(Solid("#000000"), fits, tooMuch), Output1440, CanvasAspect.Ratio16x10, SlideImages.None));

        Assert.Equal(id, Assert.Single(slide.Overflowing));
    }

    [Fact]
    public void TMR_010_a_timer_run_gives_a_live_slot_and_no_ink_in_the_text_layer()
    {
        var timer = new RenderTimerRun { TimerName = "countdown", Style = Style(0.15), WarningThresholdSeconds = 60, WarningColorHex = "#FF0000" };
        var box = Box(new RectRelative(0.25, 0.3, 0.5, 0.4), [Para(timer)]);

        var slide = Sta.Run(() => SlideRenderer.Render(Slide(Solid("#000000"), box), Output1440, CanvasAspect.Ratio16x10, SlideImages.None));

        var live = Assert.Single(slide.LiveSlots);
        Assert.Same(timer, live.Timer);
        Assert.Equal(HorizontalAlign.Center, live.Align);
        var boxRect = new Rect(360, 270, 720, 360);
        Assert.True(boxRect.Contains(live.Bounds), $"slot {live.Bounds} inside box {boxRect}");
        Assert.InRange(live.Bounds.Height, 0.15 * 900 * 0.9, 0.15 * 900 * 2);
        Assert.True(live.Bounds.Width > 0);
        Assert.False(Pixels.AnyInk(slide.Text, new Int32Rect(0, 0, 1440, 900)), "the Timer's digits are drawn each second by C5.1, not in the text layer");
    }

    [Fact]
    public void SLD_006_solid_color_background_is_just_the_color()
    {
        var slide = Sta.Run(() => SlideRenderer.Render(Slide(Solid("#336699")), Output1440, CanvasAspect.Ratio16x10, SlideImages.None));

        Assert.Equal(Color.FromRgb(0x33, 0x66, 0x99), slide.Background.Fill);
        Assert.Null(slide.Background.Image);
        Assert.False(slide.Background.Missing);
    }

    [Fact]
    public void SLD_006_image_background_is_the_decoded_image_and_its_rectangle_in_output_pixels()
    {
        var slide = Sta.Run(() =>
        {
            var image = TestImage4x3(800, 600);
            return (SlideRenderer.Render(Slide(Image(BackgroundFit.Fit)), new PixelSize(1920, 1080), CanvasAspect.Ratio16x10, SlideImages.None with { Background = image }), image);
        });

        Assert.Same(slide.image, slide.Item1.Background.Image);
        Assert.Equal(new Rect(96 + 144, 0, 1440, 1080), slide.Item1.Background.ImageRect);
        Assert.Equal(Colors.Black, slide.Item1.Background.Fill);
    }

    [Fact]
    public void LIB_011_image_background_with_no_decoded_image_is_reported_missing_and_dark_gray()
    {
        var slide = Sta.Run(() => SlideRenderer.Render(Slide(Image(BackgroundFit.Fill)), Output1440, CanvasAspect.Ratio16x10, SlideImages.None));

        Assert.True(slide.Background.Missing);
        Assert.Equal(Color.FromRgb(0x20, 0x20, 0x20), slide.Background.Fill);
        Assert.Null(slide.Background.Image);
    }

    [Fact]
    public void LIB_011_unreadable_colors_never_throw()
    {
        var box = Box(Main, Lines("Text", Style(color: "not a color")));
        var slide = Sta.Run(() => SlideRenderer.Render(Slide(Solid("#12"), box), Output1440, CanvasAspect.Ratio16x10, SlideImages.None));

        Assert.Equal(Colors.Black, slide.Background.Fill);
        Assert.True(Pixels.AnyInk(slide.Text, new Int32Rect(0, 0, 1440, 900)), "the text falls back to white");
    }

    [Fact]
    public void PLT_006_render_time_at_1440x900_is_recorded()
    {
        var model = Slide(Solid("#000040"), Box(Main, Lines(Verse)), Box(CopyrightArea, Lines("Amazing Grace — John Newton · Public domain", Style(0.025)), copyright: true));
        var times = Sta.Run(() =>
        {
            SlideRenderer.Render(model, Output1440, CanvasAspect.Ratio16x10, SlideImages.None); // warm up fonts
            var list = new List<double>();
            for (var i = 0; i < 10; i++)
            {
                var watch = Stopwatch.StartNew();
                SlideRenderer.Render(model, Output1440, CanvasAspect.Ratio16x10, SlideImages.None);
                list.Add(watch.Elapsed.TotalMilliseconds);
            }
            return list;
        });
        output.WriteLine($"Render at 1440x900: avg {times.Average():F1} ms, max {times.Max():F1} ms (software, this PC)");
    }
}
