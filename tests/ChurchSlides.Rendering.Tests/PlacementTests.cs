using System.Windows;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Rendering.Tests;

public class PlacementTests
{
    [Fact]
    public void SLD_002_16x10_canvas_on_16x9_output_is_pillarboxed()
    {
        var canvas = Placement.Canvas(new PixelSize(1920, 1080), CanvasAspect.Ratio16x10);
        Assert.Equal(new Rect(96, 0, 1728, 1080), canvas);
    }

    [Fact]
    public void SLD_002_16x9_canvas_on_16x10_output_is_letterboxed()
    {
        var canvas = Placement.Canvas(new PixelSize(1920, 1200), CanvasAspect.Ratio16x9);
        Assert.Equal(new Rect(0, 60, 1920, 1080), canvas);
    }

    [Fact]
    public void SLD_002_matching_aspect_fills_the_output()
    {
        var canvas = Placement.Canvas(new PixelSize(1440, 900), CanvasAspect.Ratio16x10);
        Assert.Equal(new Rect(0, 0, 1440, 900), canvas);
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1280, 800)]
    [InlineData(1440, 900)]
    [InlineData(1600, 900)]
    [InlineData(1680, 1050)]
    [InlineData(1920, 1080)]
    [InlineData(1920, 1200)]
    [InlineData(1024, 768)]
    [InlineData(1366, 768)]
    public void SLD_003_every_resolution_gives_a_canvas_inside_the_screen_with_the_right_aspect(int width, int height)
    {
        foreach (var aspect in Enum.GetValues<CanvasAspect>())
        {
            var canvas = Placement.Canvas(new PixelSize(width, height), aspect);
            Assert.True(canvas.Left >= 0 && canvas.Top >= 0, $"{aspect} at {width}x{height}: {canvas}");
            Assert.True(canvas.Right <= width && canvas.Bottom <= height, $"{aspect} at {width}x{height}: {canvas}");
            Assert.True(canvas.Width == width || canvas.Height == height, "the canvas touches two opposite edges");
            Assert.Equal(Math.Round(canvas.X), canvas.X);
            Assert.Equal(Math.Round(canvas.Width), canvas.Width);
            Assert.Equal(Placement.Ratio(aspect), canvas.Width / canvas.Height, 2);
        }
    }

    [Fact]
    public void SLD_006_fit_shows_the_whole_4x3_image_centered_on_a_16x10_canvas()
    {
        var rect = Placement.Background(new PixelSize(800, 600), new PixelSize(1440, 900), BackgroundFit.Fit);
        Assert.Equal(new Rect(120, 0, 1200, 900), rect);
    }

    [Fact]
    public void SLD_006_fill_covers_the_16x10_canvas_and_crops_the_4x3_image_top_and_bottom()
    {
        var rect = Placement.Background(new PixelSize(800, 600), new PixelSize(1440, 900), BackgroundFit.Fill);
        Assert.Equal(new Rect(0, -90, 1440, 1080), rect);
    }

    [Fact]
    public void SLD_006_stretch_matches_the_canvas_exactly()
    {
        var rect = Placement.Background(new PixelSize(800, 600), new PixelSize(1440, 900), BackgroundFit.Stretch);
        Assert.Equal(new Rect(0, 0, 1440, 900), rect);
    }

    [Fact]
    public void SLD_006_an_empty_image_gives_an_empty_rectangle()
    {
        var rect = Placement.Background(new PixelSize(0, 0), new PixelSize(1440, 900), BackgroundFit.Fill);
        Assert.Equal(new Rect(0, 0, 0, 0), rect);
    }

    [Fact]
    public void SLD_003_target_size_for_a_background_decode_is_the_canvas_size()
    {
        Assert.Equal(new PixelSize(1728, 1080), Placement.CanvasSize(new PixelSize(1920, 1080), CanvasAspect.Ratio16x10));
    }
}
