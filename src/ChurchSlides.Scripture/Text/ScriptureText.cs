using System.Text;

namespace ChurchSlides.Scripture.Text;

/// <summary>Verse text as it goes on a slide (C7.2 decision 4). The cache keeps the file's text unchanged.</summary>
public static class ScriptureText
{
    /// <summary>
    /// Removes the brackets of a single-bracket span closed inside the verse, keeping its words (the NKJV's supplied
    /// words), unless its letters are all capitals and there are two or more (the ESV's notes); <c>[[</c> and <c>]]</c>
    /// stay. Then adds a space after <c>. ! ? : ;</c> when a letter follows directly ("DAVID.The").
    /// </summary>
    public static string ForSlide(string verse)
    {
        ArgumentNullException.ThrowIfNull(verse);
        return AddSpaces(RemoveSuppliedBrackets(verse));
    }

    private static string RemoveSuppliedBrackets(string text)
    {
        if (!text.Contains('[', StringComparison.Ordinal))
            return text;

        var result = new StringBuilder(text.Length);
        var i = 0;
        while (i < text.Length)
        {
            if (text[i] == '[' && !IsDoubled(text, i) && Close(text, i) is var close and > 0 && !IsNote(text.AsSpan(i + 1, close - i - 1)))
            {
                result.Append(text, i + 1, close - i - 1);
                i = close + 1;
            }
            else
            {
                result.Append(text[i++]);
            }
        }
        return result.ToString();
    }

    private static bool IsDoubled(string text, int i) =>
        (i + 1 < text.Length && text[i + 1] == text[i]) || (i > 0 && text[i - 1] == text[i]);

    /// <summary>The index of the single <c>]</c> closing the span opened at <paramref name="open"/>, or -1.</summary>
    private static int Close(string text, int open)
    {
        for (var j = open + 1; j < text.Length; j++)
        {
            if (text[j] == '[')
                return -1;
            if (text[j] == ']')
                return IsDoubled(text, j) ? -1 : j;
        }
        return -1;
    }

    /// <summary>An editor's note: two or more letters, all capitals.</summary>
    private static bool IsNote(ReadOnlySpan<char> inside)
    {
        var letters = 0;
        foreach (var c in inside)
        {
            if (!char.IsLetter(c))
                continue;
            if (!char.IsUpper(c))
                return false;
            letters++;
        }
        return letters >= 2;
    }

    private static string AddSpaces(string text)
    {
        StringBuilder? result = null;
        for (var i = 0; i < text.Length; i++)
        {
            if (i > 0 && char.IsLetter(text[i]) && text[i - 1] is '.' or '!' or '?' or ':' or ';')
            {
                result ??= new StringBuilder(text, 0, i, text.Length + 8);
                result.Append(' ');
            }
            result?.Append(text[i]);
        }
        return result?.ToString() ?? text;
    }
}
