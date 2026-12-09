using System.IO;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using static ChurchSlides.Rendering.Tests.Models;

namespace ChurchSlides.Rendering.Tests;

/// <summary>
/// Whole-slide renders at 480×300 compared with hand-checked PNGs in Golden/ (SLD-002, SLD-005,
/// SLD-006, FUT-003). Regenerate with CHURCHSLIDES_UPDATE_GOLDEN=1 and check the images by eye.
/// </summary>
public class GoldenRenderTests
{
    private static readonly PixelSize Small = new(480, 300);

    private static void Check(string name, RenderModel model, PixelSize? output = null, Func<BitmapSource>? background = null, Func<BitmapSource>? picture = null) =>
        Sta.Run(() => GoldenImage.Assert(name, RenderHarness.Render(
            model, output ?? Small, CanvasAspect.Ratio16x10, new SlideImages(background?.Invoke(), picture is null ? [] : [picture()]))));

    [Fact]
    public void SLD_005_hymn_verse_centered_over_a_solid_color() =>
        Check("hymn-verse", Slide(Solid("#1B2A49"), Box(Main, Lines(Verse))));

    [Fact]
    public void SLD_005_mixed_fonts_sizes_colors_bold_and_italic_in_one_box() =>
        Check("mixed-formatting", Slide(Solid("#202830"), Box(Main,
        [
            Para(Text("Grace ", Style(0.1, bold: true)), Text("upon ", Style(0.06, "#FFD54F", italic: true)), Text("grace", Style(0.1, "#81D4FA", "Georgia"))),
            Para(Text("John 1:16 ", Style(0.05, "#CCCCCC", "Georgia", italic: true)), Text("ESV", Style(0.035, "#CCCCCC", bold: true, italic: true))),
        ])));

    [Fact]
    public void SLD_005_left_center_right_with_top_middle_bottom_alignment()
    {
        var third = 1.0 / 3;
        var boxes = new List<RenderTextBox>();
        var h = Enum.GetValues<HorizontalAlign>();
        var v = Enum.GetValues<VerticalAlign>();
        for (var row = 0; row < 3; row++)
        {
            for (var col = 0; col < 3; col++)
                boxes.Add(Box(new RectRelative((col * third) + 0.01, (row * third) + 0.01, third - 0.02, third - 0.02), Lines($"{h[col]}\n{v[row]}", Style(0.045)), h[col], v[row]));
        }
        Check("alignment-grid", Slide(Solid("#333333"), [.. boxes]));
    }

    [Fact]
    public void SLD_005_line_spacing_spreads_the_lines() =>
        Check("line-spacing", Slide(Solid("#1B2A49"), Box(Main, Lines(Verse), lineSpacing: 1.5)));

    [Fact]
    public void SLD_001_two_boxes_plus_the_copyright_box() =>
        Check("two-boxes-copyright", Slide(Solid("#3A1F1F"),
            Box(new RectRelative(0.05, 0.05, 0.9, 0.15), Lines("Amazing Grace", Style(0.08, bold: true))),
            Box(new RectRelative(0.05, 0.22, 0.9, 0.6), Lines(Verse, Style(0.06))),
            Box(CopyrightArea, Lines("Amazing Grace — John Newton · Public domain · CCLI License #1234567", Style(0.025, "#BBBBBB")), copyright: true)));

    [Theory]
    [InlineData(BackgroundFit.Fit)]
    [InlineData(BackgroundFit.Fill)]
    [InlineData(BackgroundFit.Stretch)]
    public void SLD_006_image_background_fit_modes(BackgroundFit fit) =>
        Check($"background-{fit.ToString().ToLowerInvariant()}", Slide(Image(fit), Box(Main, Lines("Fit mode: " + fit))), background: () => TestImage4x3());

    [Fact]
    public void SLD_002_16x9_output_pillarboxes_a_16x10_canvas_in_black() =>
        Check("pillarbox-16x9", Slide(Image(BackgroundFit.Stretch), Box(Main, Lines(Verse, Style(0.06)))), new PixelSize(480, 270), () => TestImage4x3());

    [Fact]
    public void LIB_011_missing_image_shows_dark_gray() =>
        Check("background-missing", Slide(Image(BackgroundFit.Fill), Box(Main, Lines("Missing image"))));

    [Fact]
    public void SLD_025_drop_shadow_behind_white_text_on_blue() =>
        Check("shadow", Slide(Solid("#1A3A6B"), Box(Main, Lines(Verse, Style(0.07)), shadow: new Shadow("#CC000000", 0.008, 0.008, 0.01))));

    [Fact]
    public void SLD_025a_white_text_with_a_black_outline_on_blue() =>
        Check("text-outline", Slide(Solid("#1A3A6B"), Box(Main, Lines(Verse, Style(0.08, font: "Georgia")), outline: Outline.Default)), new PixelSize(960, 600));

    [Fact]
    public void SLD_024_sermon_outline_numbered_points_with_bullet_sub_items_left_aligned() =>
        Check("outline", Slide(Solid("#1B2A49"), Box(Main,
        [
            Item(1, "1.", "Rejoice in the Lord always"),
            Item(2, "◦", "not only when things go well"),
            Item(2, "◦", "the Lord is near", Style(color: "#FF5252")), // the bullet keeps the box's white
            Item(1, "2.", "Do not be anxious about anything, but in every situation present your requests to God"),
            Item(2, "a.", "with thanksgiving"),
            Para(Text("Philippians 4:4-7", Style(0.05, italic: true))),
        ], HorizontalAlign.Left)));

    [Fact]
    public void SLD_021a_underlined_words_among_plain_bold_and_italic() =>
        Check("underline", Slide(Solid("#202830"), Box(Main,
        [
            Para(Text("Rejoice ", Style(underline: true)), Text("in the Lord "), Text("always", Style(bold: true, underline: true))),
            Para(Text("again I will say, ", Style(italic: true)), Text("rejoice", Style(italic: true, underline: true))),
        ])));

    [Fact]
    public void SLD_021b_VAR_010_a_line_break_in_a_bullet_and_a_bold_multi_line_value() =>
        Check("linebreak", Slide(Solid("#1B2A49"), Box(Main,
        [
            Item(1, "•", "One marker\nfor two lines"),
            Item(1, "•", "Next point"),
            Para(Text("A. ", Style(0.06)), Text("That I am not my own,\nbut belong to my faithful\nSavior Jesus Christ.", Style(0.06, bold: true))),
        ], HorizontalAlign.Left)));

    [Fact]
    public void SLD_030_a_logo_picture_in_the_top_right_corner_over_a_background_with_text_over_part_of_it() =>
        Check("picture", Slide(Image(BackgroundFit.Fill), Box(Main, Lines("The peace of God,\nwhich transcends all understanding", Style(0.075, bold: true))),
            Box(new RectRelative(0.55, 0.3, 0.42, 0.08), Lines("Sunday worship", Style(0.06, "#FFD54F", bold: true)), HorizontalAlign.Right)) with
        {
            Pictures = [new RenderPicture(new RectRelative(0.72, 0.04, 0.24, 0.36), LibraryRelativePath.Create("media/images/logo.png"), BackgroundFit.Fit)],
        },
        background: () => TestImage4x3(),
        picture: () => TestLogo());

    [Fact]
    public void Harness_writes_a_png_of_a_sample_slide_at_1440x900()
    {
        var path = Path.Combine(Path.GetTempPath(), $"churchslides-harness-{Guid.NewGuid():N}.png");
        try
        {
            Sta.Run(() => RenderHarness.RenderToPng(Slide(Solid("#1B2A49"), Box(Main, Lines(Verse))), new PixelSize(1440, 900), CanvasAspect.Ratio16x10, SlideImages.None, path));
            var png = Sta.Run(() => Png.Load(path));
            Assert.Equal(1440, png.PixelWidth);
            Assert.Equal(900, png.PixelHeight);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
