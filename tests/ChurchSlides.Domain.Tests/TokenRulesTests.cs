using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>TMR-009: one rule for the editor and the resolver (C2.3a).</summary>
public class TokenRulesTests
{
    private static readonly Token Countdown = new TimerToken { Name = "Countdown" };
    private static readonly Token Preacher = new VariableToken { Name = "preacher" };

    private static Paragraph P(params Inline[] inlines) => new() { Inlines = [.. inlines] };
    private static RichText Doc(params Paragraph[] paragraphs) => new() { Paragraphs = [.. paragraphs] };

    [Fact]
    public void TMR_009_a_lone_timer_is_alone_even_with_whitespace_and_empty_paragraphs_around_it()
    {
        Assert.True(TokenRules.TimerIsAlone(Doc(P(Tok(Countdown)))));
        Assert.True(TokenRules.TimerIsAlone(Doc(P(), P(Run("  "), Tok(Countdown, new RunFormat { Bold = true }), Run(" ")), P(Run("\t")))));
    }

    [Fact]
    public void TMR_009_text_with_no_timer_breaks_no_rule()
    {
        Assert.True(TokenRules.TimerIsAlone(RichText.Empty));
        Assert.True(TokenRules.TimerIsAlone(Doc(P(Run("Preacher: "), Tok(Preacher)))));
    }

    [Fact]
    public void TMR_009_a_timer_beside_text_or_another_token_is_not_alone()
    {
        Assert.False(TokenRules.TimerIsAlone(Doc(P(Run("Starts in "), Tok(Countdown)))));
        Assert.False(TokenRules.TimerIsAlone(Doc(P(Tok(Countdown)), P(Tok(Preacher)))));
        Assert.False(TokenRules.TimerIsAlone(Doc(P(Tok(Countdown), Tok(Countdown)))));
    }

    [Fact]
    public void TMR_009_a_timer_may_be_inserted_only_into_an_empty_box()
    {
        Assert.True(TokenRules.TimerMayBeInserted(RichText.Empty));
        Assert.True(TokenRules.TimerMayBeInserted(Doc(P(), P(Run(" ")))));
        Assert.False(TokenRules.TimerMayBeInserted(Doc(P(Run("a")))));
        Assert.False(TokenRules.TimerMayBeInserted(Doc(P(Tok(Preacher)))));
    }
}
