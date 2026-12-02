using ChurchSlides.Domain.Editing;

namespace ChurchSlides.Domain.Tests;

/// <summary>Cue and trim times as the Audio tab shows and reads them (C4.2 decision 6, AUD-011).</summary>
public class CueTimeTests
{
    [Theory]
    [InlineData(0, "0:00.0")]
    [InlineData(83.4, "1:23.4")]
    [InlineData(83.46, "1:23.5")]
    [InlineData(59.96, "1:00.0")]
    [InlineData(605.2, "10:05.2")]
    public void AUD_011_formats_tenths(double seconds, string expected) =>
        Assert.Equal(expected, CueTime.Format(TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData("1:23.4", 83.4)]
    [InlineData("83.4", 83.4)]
    [InlineData("1:23", 83)]
    [InlineData(" 0:05.25 ", 5.25)]
    [InlineData("12", 12)]
    public void AUD_011_parses_minutes_seconds_and_plain_seconds(string text, double expected)
    {
        Assert.True(CueTime.TryParse(text, out var time));
        Assert.Equal(TimeSpan.FromSeconds(expected), time);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("-1")]
    [InlineData("-0:05")]
    [InlineData("abc")]
    [InlineData("1:75")]
    [InlineData("1:")]
    [InlineData(":12")]
    [InlineData("1.2.3")]
    [InlineData("1:2:3")]
    public void AUD_011_refuses_negative_and_garbage(string? text) =>
        Assert.False(CueTime.TryParse(text, out _));
}
