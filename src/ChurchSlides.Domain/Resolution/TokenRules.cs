using ChurchSlides.Domain.Text;

namespace ChurchSlides.Domain.Resolution;

/// <summary>Token placement rules shared by the editor and the resolver, so both report the same thing.</summary>
public static class TokenRules
{
    /// <summary>
    /// TMR-009: a Timer token must be the only content of its Text Box, ignoring whitespace and empty paragraphs.
    /// True when the text has no Timer token, or a single Timer token is all there is.
    /// </summary>
    public static bool TimerIsAlone(RichText text)
    {
        var content = Content(text).ToList();
        return content is [TokenRun { Token: TimerToken }] || !content.Any(i => i is TokenRun { Token: TimerToken });
    }

    /// <summary>TMR-009: a Timer may be inserted only into a Text Box with no content yet (whitespace aside).</summary>
    public static bool TimerMayBeInserted(RichText text) => !Content(text).Any();

    private static IEnumerable<Inline> Content(RichText text) => text.Paragraphs
        .SelectMany(p => p.Inlines)
        .Where(i => i is not TextRun { Text: var t } || !string.IsNullOrWhiteSpace(t));
}
