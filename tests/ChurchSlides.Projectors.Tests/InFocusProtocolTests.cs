namespace ChurchSlides.Projectors.Tests;

/// <summary>The InFocus commands and answers (PRJ-001; C11.5, "What the old app teaches").</summary>
public sealed class InFocusProtocolTests
{
    [Theory]
    [InlineData("(0-1,1)", 1)]
    [InlineData("(0-1,0)", 0)]
    [InlineData("(0-1, 1)", 1)]
    [InlineData("( 0 - 1 , 1 )\r\n", 1)]
    [InlineData("\0x#(0-1,1)", 1)] // noise before the answer
    [InlineData("(0-(0-1,1)", 1)] // an answer cut short, then a whole one
    [InlineData("(PWR1)(0-1,1)", 1)] // the echo of an earlier command
    [InlineData("(0-1,7)(0-1,0)", 0)] // neither on nor off
    public void PRJ_001_an_answer_is_read_from_its_range_and_value(string received, int value) =>
        Assert.Equal(value == 1 ? ProjectorAnswer.Yes : ProjectorAnswer.No, InFocusProtocol.Read("(PWR?)", received));

    [Theory]
    [InlineData("")]
    [InlineData("(")]
    [InlineData("(0-1,")]
    [InlineData("(PWR?")] // not a refusal: the frame isn't closed yet
    [InlineData("noise)")]
    [InlineData("(BLK?)")]
    public void PRJ_001_half_an_answer_or_noise_is_no_answer_yet(string received) =>
        Assert.Equal(ProjectorAnswer.None, InFocusProtocol.Read("(PWR?)", received));

    [Fact]
    public void PRJ_002_an_echo_of_what_was_sent_is_recognized() =>
        Assert.Equal(ProjectorAnswer.Echo, InFocusProtocol.Read("(PWR?)", "\r\n(PWR?)"));

    [Theory]
    [InlineData("?")]
    [InlineData("(?)")]
    [InlineData("\r\n?")]
    public void PRJ_002_a_question_mark_is_a_refusal(string received) =>
        Assert.Equal(ProjectorAnswer.Refused, InFocusProtocol.Read("(PWR1)", received));
}
