using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace ChurchSlides.Domain.Editing;

/// <summary>One slide read from pasted text (IMP-003): its title ("" for none) and its lines.</summary>
public sealed record TextSlide(string Label, ImmutableArray<string> Lines);

/// <summary>
/// Pasted words split into slides for a new Show (IMP-003, C10.7 decisions 1-6). A one-time conversion (DEC-008):
/// nothing links the Show back to the text.
/// </summary>
public sealed partial record ShowText(
    string? Title,
    ImmutableArray<TextSlide> Slides,
    string? Authors,
    string? Copyright,
    string? CcliSongNumber)
{
    public static ShowText Empty { get; } = new(null, [], null, null, null);

    /// <summary>
    /// Blank lines end a slide; a wholly bracketed line or a section word on a block's first line is a Slide title; a block
    /// without a title takes the one before it; SongSelect's title line and footer go to the Show's metadata.
    /// </summary>
    public static ShowText Parse(string text)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n').Select(l => l.TrimEnd()).ToList();

        var (authors, copyright, ccli) = TakeFooter(lines);
        var blocks = Blocks(lines);

        string? title = null;
        if (blocks.Count >= 2 && blocks[0].Count == 1 && TitleOf(blocks[0][0]) is null && TitleOf(blocks[1][0]) is not null)
        {
            title = blocks[0][0].Trim();
            blocks.RemoveAt(0);
        }

        var slides = ImmutableArray.CreateBuilder<TextSlide>(blocks.Count);
        var previous = "";
        foreach (var block in blocks)
        {
            var own = TitleOf(block[0]);
            var label = own ?? previous;
            slides.Add(new TextSlide(label, [.. own is null ? block : block.Skip(1)]));
            previous = label;
        }

        return new ShowText(title, slides.ToImmutable(), authors, copyright, ccli);
    }

    /// <summary>Removes SongSelect's footer (the <c>CCLI Song #</c> line and everything after it) and reads it.</summary>
    private static (string? Authors, string? Copyright, string? Ccli) TakeFooter(List<string> lines)
    {
        var start = lines.FindIndex(l => CcliSongLine().IsMatch(l));
        if (start < 0) return (null, null, null);

        var footer = lines.Skip(start + 1).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var ccli = CcliSongLine().Match(lines[start]).Groups[1].Value;
        lines.RemoveRange(start, lines.Count - start);

        string? authors = null;
        if (footer.Count > 0 && !IsCopyrightLine(footer[0]) && !IsBoilerplate(footer[0]))
            authors = string.Join(", ", footer[0].Split('|').Select(a => a.Trim()).Where(a => a.Length > 0));

        var copyright = footer.FirstOrDefault(IsCopyrightLine) is { } line ? StripCopyrightPrefix(line) : null;
        return (string.IsNullOrEmpty(authors) ? null : authors, string.IsNullOrEmpty(copyright) ? null : copyright, ccli);
    }

    private static bool IsCopyrightLine(string line) => CopyrightPrefix().IsMatch(line);

    /// <summary>The text without a leading <c>©</c> or <c>Copyright</c> (the copyright line adds its own), trimmed.</summary>
    internal static string StripCopyrightPrefix(string text) => CopyrightPrefix().Replace(text, "").Trim();

    private static bool IsBoilerplate(string line) =>
        line.StartsWith("For use solely", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("CCLI License", StringComparison.OrdinalIgnoreCase);

    /// <summary>Runs of non-blank lines; a bracketed title line also starts a block where it stands.</summary>
    private static List<List<string>> Blocks(List<string> lines)
    {
        var blocks = new List<List<string>>();
        List<string>? current = null;
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                current = null;
                continue;
            }
            if (current is null || BracketTitle(line) is not null)
            {
                current = [];
                blocks.Add(current);
            }
            current.Add(line);
        }
        return blocks;
    }

    /// <summary>The Slide title a block's first line gives, or null when it is lyrics.</summary>
    private static string? TitleOf(string line)
    {
        if (BracketTitle(line) is { } bracketed) return bracketed;
        var trimmed = line.Trim();
        return SectionWord().IsMatch(trimmed) ? trimmed.TrimEnd(':').TrimEnd() : null;
    }

    private static string? BracketTitle(string line)
    {
        var match = Bracketed().Match(line.Trim());
        return match.Success && match.Groups[1].Value.Trim() is { Length: > 0 } inside ? inside : null;
    }

    [GeneratedRegex(@"^\[([^\[\]]+)\]$")]
    private static partial Regex Bracketed();

    [GeneratedRegex(
        @"^(verse|chorus|refrain|pre-?chorus|pre chorus|post-?chorus|post chorus|bridge|tag|intro|outro|ending|interlude|instrumental|vamp|coda|turnaround)(\s+\d+[a-z]?)?\s*:?$",
        RegexOptions.IgnoreCase)]
    private static partial Regex SectionWord();

    [GeneratedRegex(@"^\s*CCLI\s+Song\s*#\s*(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex CcliSongLine();

    /// <summary>A leading <c>©</c> or <c>Copyright</c>, or both, in any mix: the copyright line adds its own <c>©</c>.</summary>
    [GeneratedRegex(@"^(\s*(©|copyright\b))+", RegexOptions.IgnoreCase)]
    private static partial Regex CopyrightPrefix();
}
