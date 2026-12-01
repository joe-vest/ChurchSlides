using System.Collections.Immutable;
using System.Text;

namespace ChurchSlides.Domain.Text;

/// <summary>
/// The marker in front of each list paragraph (SLD-024, C3.1L decisions 3 and 4). Each level is a list of its own:
/// bullets are • ◦ ▪ ▪ and numbers 1. a. i. 1. by level, matching WPF's own markers so the editor draws the same.
/// A numbered paragraph counts on from the last numbered paragraph at its level. Deeper paragraphs in between don't
/// break the count; a shallower paragraph, or a non-numbered one at the same level, starts it again at 1.
/// </summary>
public static class ListNumbering
{
    private static readonly string[] Bullets = ["•", "◦", "▪", "▪"];

    /// <summary>One marker per paragraph, null for a paragraph that isn't in a list.</summary>
    public static ImmutableArray<string?> Markers(ImmutableArray<Paragraph> paragraphs)
    {
        var numbers = Numbers(paragraphs);
        return [.. paragraphs.Select((paragraph, i) => paragraph.List switch
        {
            ListKind.Bullet => Bullets[paragraph.ClampedIndent() - 1],
            ListKind.Number => Number(numbers[i], paragraph.ClampedIndent()) + ".",
            _ => null,
        })];
    }

    /// <summary>Each numbered paragraph's count (1, 2, 3 ...), 0 for any other paragraph. The editor's list start index.</summary>
    public static ImmutableArray<int> Numbers(ImmutableArray<Paragraph> paragraphs)
    {
        var counts = new int[Paragraph.MaxIndent + 1];
        var numbers = ImmutableArray.CreateBuilder<int>(paragraphs.Length);
        foreach (var paragraph in paragraphs)
        {
            var level = paragraph.ClampedIndent();
            Array.Clear(counts, level + 1, counts.Length - level - 1);
            if (paragraph.List != ListKind.Number) counts[level] = 0;
            numbers.Add(paragraph.List == ListKind.Number ? ++counts[level] : 0);
        }
        return numbers.MoveToImmutable();
    }

    private static string Number(int n, int level) => level switch
    {
        2 => Letters(n),
        3 => Roman(n),
        _ => n.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    /// <summary>a..z, then aa, ab and on, as WPF's LowerLatin does.</summary>
    private static string Letters(int n)
    {
        var sb = new StringBuilder();
        for (; n > 0; n = (n - 1) / 26)
            sb.Insert(0, (char)('a' + ((n - 1) % 26)));
        return sb.ToString();
    }

    private static string Roman(int n)
    {
        (int Value, string Digits)[] table =
            [(1000, "m"), (900, "cm"), (500, "d"), (400, "cd"), (100, "c"), (90, "xc"), (50, "l"), (40, "xl"), (10, "x"), (9, "ix"), (5, "v"), (4, "iv"), (1, "i")];
        var sb = new StringBuilder();
        foreach (var (value, digits) in table)
        {
            for (; n >= value; n -= value)
                sb.Append(digits);
        }
        return sb.ToString();
    }
}
