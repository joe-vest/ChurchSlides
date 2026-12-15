using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The move and resize math of a box on an editor canvas (C11.3 decision 14; SLD-032, TPL-023).</summary>
public sealed class BoxDragTests
{
    private static readonly RectRelative Box = new(0.2, 0.3, 0.4, 0.2);

    private static void Near(RectRelative expected, RectRelative actual)
    {
        Assert.Equal(expected.X, actual.X, 6);
        Assert.Equal(expected.Y, actual.Y, 6);
        Assert.Equal(expected.Width, actual.Width, 6);
        Assert.Equal(expected.Height, actual.Height, 6);
    }

    [Fact]
    public void SLD_032_a_move_keeps_the_size_and_stays_inside_the_canvas()
    {
        Near(new RectRelative(0.3, 0.2, 0.4, 0.2), BoxDrag.Move(Box, 0.1, -0.1));
        Near(new RectRelative(0.6, 0.8, 0.4, 0.2), BoxDrag.Move(Box, 0.9, 0.9));
        Near(new RectRelative(0, 0, 0.4, 0.2), BoxDrag.Move(Box, -0.9, -0.9));
        Assert.Equal(BoxDrag.Move(Box, 0.1, 0.1), BoxDrag.Resize(Box, BoxHandle.Move, 0.1, 0.1));
    }

    [Theory]
    [InlineData(BoxHandle.TopLeft, 0.25, 0.35, 0.35, 0.15)]
    [InlineData(BoxHandle.Top, 0.2, 0.35, 0.4, 0.15)]
    [InlineData(BoxHandle.TopRight, 0.2, 0.35, 0.45, 0.15)]
    [InlineData(BoxHandle.Right, 0.2, 0.3, 0.45, 0.2)]
    [InlineData(BoxHandle.BottomRight, 0.2, 0.3, 0.45, 0.25)]
    [InlineData(BoxHandle.Bottom, 0.2, 0.3, 0.4, 0.25)]
    [InlineData(BoxHandle.BottomLeft, 0.25, 0.3, 0.35, 0.25)]
    [InlineData(BoxHandle.Left, 0.25, 0.3, 0.35, 0.2)]
    public void SLD_032_each_handle_moves_its_own_sides(BoxHandle handle, double x, double y, double width, double height) =>
        Near(new RectRelative(x, y, width, height), BoxDrag.Resize(Box, handle, 0.05, 0.05));

    [Fact]
    public void SLD_032_a_resize_keeps_the_two_percent_minimum_and_stays_inside_the_canvas()
    {
        Near(new RectRelative(0.2, 0.3, BoxDrag.MinSize, BoxDrag.MinSize), BoxDrag.Resize(Box, BoxHandle.BottomRight, -0.9, -0.9));
        Near(new RectRelative(0.6 - BoxDrag.MinSize, 0.5 - BoxDrag.MinSize, BoxDrag.MinSize, BoxDrag.MinSize), BoxDrag.Resize(Box, BoxHandle.TopLeft, 0.9, 0.9));
        Near(new RectRelative(0.2, 0.3, 0.8, 0.7), BoxDrag.Resize(Box, BoxHandle.BottomRight, 0.9, 0.9));
        Near(new RectRelative(0, 0, 0.6, 0.5), BoxDrag.Resize(Box, BoxHandle.TopLeft, -0.9, -0.9));
    }

    [Fact]
    public void SLD_032_shift_on_a_corner_keeps_the_shape_and_on_a_side_handle_does_nothing_more()
    {
        // Twice as wide as high: dragging the corner by more across than down still doubles both.
        var picture = new RectRelative(0.1, 0.1, 0.2, 0.1);
        Near(new RectRelative(0.1, 0.1, 0.4, 0.2), BoxDrag.Resize(picture, BoxHandle.BottomRight, 0.2, 0.05, keepShape: true));
        Near(new RectRelative(0.1, 0, 0.4, 0.2), BoxDrag.Resize(picture, BoxHandle.TopRight, 0.2, 0, keepShape: true));

        // Kept inside the canvas and above the minimum, with the shape still kept.
        var grown = BoxDrag.Resize(picture, BoxHandle.BottomRight, 5, 5, keepShape: true);
        Near(new RectRelative(0.1, 0.1, 0.9, 0.45), grown);
        var shrunk = BoxDrag.Resize(picture, BoxHandle.BottomRight, -5, -5, keepShape: true);
        Assert.Equal(2, shrunk.Width / shrunk.Height, 6);
        Assert.True(shrunk.Height >= BoxDrag.MinSize - 1e-9);

        Assert.Equal(BoxDrag.Resize(picture, BoxHandle.Right, 0.1, 0.1), BoxDrag.Resize(picture, BoxHandle.Right, 0.1, 0.1, keepShape: true));
    }

    [Fact]
    public void SLD_032_a_drag_of_under_two_pixels_is_a_click()
    {
        Assert.True(BoxDrag.IsClick(1.5, -1.5));
        Assert.False(BoxDrag.IsClick(2, 0));
        Assert.False(BoxDrag.IsClick(0, -3));
    }
}
