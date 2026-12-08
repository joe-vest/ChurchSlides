using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;

namespace ChurchSlides.Domain.Tests;

/// <summary>Timer display and typed times (C5.1a).</summary>
public class TimerFormatTests
{
    [Theory]
    [InlineData(36_000, "10:00:00")]
    [InlineData(3909, "1:05:09")]
    [InlineData(3600, "1:00:00")]
    [InlineData(3599, "59:59")]
    [InlineData(720, "12:00")]
    [InlineData(600, "10:00")]
    [InlineData(599, "9:59")]
    [InlineData(60, "1:00")]
    [InlineData(59, "0:59")]
    [InlineData(5, "0:05")]
    [InlineData(0, "0:00")]
    public void TMR_009_leading_zero_parts_drop_away(int seconds, string expected) =>
        Assert.Equal(expected, TimerFormat.Format(seconds));

    [Theory]
    [InlineData(-1, "-0:01")]
    [InlineData(-5, "-0:05")]
    [InlineData(-60, "-1:00")]
    [InlineData(-83, "-1:23")]
    [InlineData(-3600, "-1:00:00")]
    public void TMR_005_a_negative_value_keeps_the_same_form_after_its_minus(int seconds, string expected) =>
        Assert.Equal(expected, TimerFormat.Format(seconds));

    [Theory]
    [InlineData(30, "0:00")]
    [InlineData(300, "0:00")]
    [InlineData(720, "00:00")]
    [InlineData(5400, "0:00:00")]
    public void TMR_010_a_duration_timer_reserves_the_form_of_its_duration(int seconds, string expected) =>
        Assert.Equal(expected, TimerFormat.Reserve(new CountdownTimer
        {
            Name = "t",
            Type = TimerType.CountdownDuration,
            Duration = TimeSpan.FromSeconds(seconds),
        }));

    [Fact]
    public void TMR_010_a_clock_timer_reserves_minutes_and_seconds() =>
        Assert.Equal("00:00", TimerFormat.Reserve(new CountdownTimer
        {
            Name = "t",
            Type = TimerType.CountdownToClockTime,
            TargetClockTime = new TimeOnly(10, 0),
        }));

    [Theory]
    [InlineData("5:00", 300)]
    [InlineData(" 1:30:00 ", 5400)]
    [InlineData("5", 300)]
    [InlineData("90", 5400)]
    [InlineData("0:30", 30)]
    public void TMR_002_a_duration_is_typed_as_time_or_minutes(string text, int seconds) =>
        Assert.Equal(TimeSpan.FromSeconds(seconds), TimerFormat.ParseDuration(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("0:00")]
    [InlineData("-5")]
    [InlineData("5:60")]
    [InlineData("1:60:00")]
    [InlineData("1:2:3:4")]
    [InlineData("5.5")]
    [InlineData("five")]
    [InlineData("5:")]
    [InlineData("999999999")]
    public void TMR_002_a_bad_duration_is_refused(string? text) => Assert.Null(TimerFormat.ParseDuration(text));

    [Theory]
    [InlineData("1:00", 60)]
    [InlineData("60", 60)]
    [InlineData("90", 90)]
    [InlineData("0", 0)]
    public void TMR_006_a_warning_is_typed_as_time_or_seconds(string text, int seconds) =>
        Assert.Equal(seconds, TimerFormat.ParseSeconds(text));

    [Theory]
    [InlineData("")]
    [InlineData("-1")]
    [InlineData("1:75")]
    [InlineData("1:00:00")]
    [InlineData("soon")]
    public void TMR_006_a_bad_warning_is_refused(string text) => Assert.Null(TimerFormat.ParseSeconds(text));

    [Theory]
    [InlineData("10:30", 10, 30)]
    [InlineData("10:30 AM", 10, 30)]
    [InlineData("10:30 pm", 22, 30)]
    [InlineData("10:30PM", 22, 30)]
    [InlineData("22:00", 22, 0)]
    [InlineData(" 9:05 ", 9, 5)]
    public void TMR_002_a_target_is_typed_as_a_time_of_day(string text, int hour, int minute) =>
        Assert.Equal(new TimeOnly(hour, minute), TimerFormat.ParseClockTime(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("10")]
    [InlineData("24:00")]
    [InlineData("10:60")]
    [InlineData("13:00 PM")]
    [InlineData("noon")]
    public void TMR_002_a_bad_target_is_refused(string? text) => Assert.Null(TimerFormat.ParseClockTime(text));
}
