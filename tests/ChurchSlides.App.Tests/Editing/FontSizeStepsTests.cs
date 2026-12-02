using ChurchSlides.App.Editing;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The larger / smaller size steps (SLD-021c).</summary>
public class FontSizeStepsTests
{
    [Fact]
    public void SLD_021c_steps_through_the_size_list_both_ways()
    {
        Assert.Equal(28, FontSizeSteps.Step(24, 1));
        Assert.Equal(90, FontSizeSteps.Step(80, 1));
        Assert.Equal(160, FontSizeSteps.Step(140, 1));
        Assert.Equal(140, FontSizeSteps.Step(160, -1));
        Assert.Equal(24, FontSizeSteps.Step(28, -1));
    }

    [Theory]
    [InlineData(70.2, 1, 72)]
    [InlineData(70.2, -1, 64)]
    [InlineData(26, -1, 24)]
    [InlineData(165, -1, 160)]
    public void SLD_021c_a_size_between_entries_goes_to_the_next_entry(double from, int direction, double expected) =>
        Assert.Equal(expected, FontSizeSteps.Step(from, direction));

    [Fact]
    public void SLD_021c_below_the_list_steps_by_2_down_to_8()
    {
        Assert.Equal(22, FontSizeSteps.Step(24, -1));
        Assert.Equal(8, FontSizeSteps.Step(10, -1));
        Assert.Equal(8, FontSizeSteps.Step(8, -1));
        Assert.Equal(24, FontSizeSteps.Step(23, 1));
        Assert.Equal(12, FontSizeSteps.Step(10, 1));
    }

    [Fact]
    public void SLD_021c_above_the_list_steps_by_20_up_to_400()
    {
        Assert.Equal(180, FontSizeSteps.Step(160, 1));
        Assert.Equal(200, FontSizeSteps.Step(180, 1));
        Assert.Equal(400, FontSizeSteps.Step(390, 1));
        Assert.Equal(400, FontSizeSteps.Step(400, 1));
        Assert.Equal(180, FontSizeSteps.Step(200, -1));
    }
}
