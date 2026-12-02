using ChurchSlides.Domain.Editing;

namespace ChurchSlides.Domain.Tests;

/// <summary>Preset dates for New and Duplicate in the Services window (C2.5 decision 4; SVC-003).</summary>
public class ServiceDatesTests
{
    private static readonly DateOnly Sunday = new(2026, 12, 6);

    [Theory]
    [InlineData(1)] // Monday
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)] // Saturday
    public void SVC_003_the_coming_sunday_from_each_weekday(int daysAfterSunday)
    {
        var today = Sunday.AddDays(daysAfterSunday);

        Assert.Equal(Sunday.AddDays(7), ServiceDates.ComingSunday(today));
    }

    [Fact]
    public void SVC_003_on_a_sunday_the_coming_sunday_is_the_next_one()
    {
        Assert.Equal(Sunday.AddDays(7), ServiceDates.ComingSunday(Sunday));
    }

    [Fact]
    public void SVC_003_duplicating_a_past_service_presets_the_sunday_after_today()
    {
        var today = Sunday.AddDays(10); // a Wednesday

        Assert.Equal(Sunday.AddDays(14), ServiceDates.SundayAfter(Sunday.AddDays(-7), today));
    }

    [Fact]
    public void SVC_003_duplicating_a_future_service_presets_the_sunday_after_it()
    {
        var today = Sunday.AddDays(-3);

        Assert.Equal(Sunday.AddDays(7), ServiceDates.SundayAfter(Sunday, today));
    }

    [Fact]
    public void SVC_003_duplicating_on_its_own_sunday_presets_next_sunday()
    {
        Assert.Equal(Sunday.AddDays(7), ServiceDates.SundayAfter(Sunday, Sunday));
    }

    [Fact]
    public void SVC_003_the_sunday_after_a_midweek_service_is_that_week_s_sunday()
    {
        var thursday = Sunday.AddDays(4);

        Assert.Equal(Sunday.AddDays(7), ServiceDates.SundayAfter(thursday, Sunday));
    }
}
