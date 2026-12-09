using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Rendering;

namespace ChurchSlides.App.Tests;

/// <summary>The app.log line per Output pre-render, compared on the church PC (C10.5 decision 7).</summary>
public class PreRenderLogTests
{
    private static RenderModel Model(Shadow? shadow, Outline? outline) => new()
    {
        TemplateId = Id<Template>.New(),
        Background = new Background { Kind = MediaKind.SolidColor, ColorHex = "#000000" },
        TextBoxes =
        [
            new RenderTextBox
            {
                Geometry = new RectRelative(0, 0, 1, 1), HAlign = HorizontalAlign.Center, VAlign = VerticalAlign.Middle, LineSpacing = 1,
                Shadow = shadow, Outline = outline,
            },
        ],
    };

    [Theory]
    [InlineData(false, false, "Pre-render 48 ms at 1440x900")]
    [InlineData(true, false, "Pre-render 48 ms at 1440x900, with shadow")]
    [InlineData(false, true, "Pre-render 48 ms at 1440x900, with outline")]
    [InlineData(true, true, "Pre-render 48 ms at 1440x900, with shadow, with outline")]
    public void SLD_025a_PLT_002_the_pre_render_line_says_with_outline(bool shadow, bool outline, string expected)
    {
        var model = Model(shadow ? Shadow.Default : null, outline ? Outline.Default : null);

        Assert.Equal(expected, PreRenderLog.Line(model, TimeSpan.FromMilliseconds(47.6), new PixelSize(1440, 900)));
    }
}
