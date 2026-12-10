namespace ChurchSlides.HelpBuild;

/// <summary>One <c>key: value</c> or <c>key: [a, b]</c> line (or a <c>key:</c> with <c>- item</c> lines under it).</summary>
internal sealed record YamlEntry(string Key, string? Value, IReadOnlyList<string>? List, int Line);

/// <summary>
/// The small YAML subset the guide uses (C11.1 decision 2): <c>key: value</c>, <c>key: [a, b, c]</c> and, for the two
/// <c>.yml</c> files, one level of <c>- item</c> lists under a <c>key:</c>. Anything else is an error with file and line.
/// </summary>
internal static class FrontMatter
{
    private const string Fence = "---";

    /// <summary>
    /// Splits a topic into its front matter entries and the line its Markdown body starts on. Null (with an error) when
    /// the file doesn't start with a <c>---</c> block.
    /// </summary>
    public static IReadOnlyList<YamlEntry>? ReadHeader(string[] lines, string file, List<string> errors)
    {
        if (lines.Length == 0 || lines[0].Trim() != Fence)
        {
            errors.Add($"{file}:1: no front matter (the file must start with a --- block)");
            return null;
        }
        var end = Array.FindIndex(lines, 1, l => l.Trim() == Fence);
        if (end < 0)
        {
            errors.Add($"{file}:1: the front matter has no closing ---");
            return null;
        }
        return Parse(lines[1..end], 2, file, allowBlockLists: false, errors);
    }

    /// <summary>Reads <paramref name="lines"/>, the first of which is line <paramref name="firstLine"/> of <paramref name="file"/>.</summary>
    public static IReadOnlyList<YamlEntry> Parse(IReadOnlyList<string> lines, int firstLine, string file, bool allowBlockLists, List<string> errors)
    {
        var entries = new List<YamlEntry>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        List<string>? block = null;
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var number = firstLine + i;
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
                continue;

            if (char.IsWhiteSpace(line[0]) || trimmed.StartsWith('-'))
            {
                if (block is not null && trimmed.StartsWith("- ", StringComparison.Ordinal) && trimmed.Length > 2)
                    block.Add(trimmed[2..].Trim());
                else
                    errors.Add($"{file}:{number}: unsupported YAML (only key: value, key: [a, b]{(allowBlockLists ? " and - item lists under a key:" : "")})");
                continue;
            }

            block = null;
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            var key = colon > 0 ? line[..colon].Trim() : "";
            var value = colon > 0 ? line[(colon + 1)..].Trim() : "";
            if (key.Length == 0 || "[{\"'&*!|>".Contains(key[0], StringComparison.Ordinal) || (colon + 1 < line.Length && line[colon + 1] != ' '))
            {
                errors.Add($"{file}:{number}: unsupported YAML (expected key: value)");
                continue;
            }
            if (!keys.Add(key))
            {
                errors.Add($"{file}:{number}: '{key}' is given twice");
                continue;
            }

            if (value.Length == 0)
            {
                if (!allowBlockLists)
                {
                    errors.Add($"{file}:{number}: '{key}' has no value");
                    continue;
                }
                block = [];
                entries.Add(new YamlEntry(key, null, block, number));
            }
            else if (value.StartsWith('['))
            {
                if (!value.EndsWith(']'))
                {
                    errors.Add($"{file}:{number}: the list for '{key}' has no closing ]");
                    continue;
                }
                var items = value[1..^1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                entries.Add(new YamlEntry(key, null, items, number));
            }
            else if ("{&*!|>".Contains(value[0], StringComparison.Ordinal))
                errors.Add($"{file}:{number}: unsupported YAML (expected key: value)");
            else
                entries.Add(new YamlEntry(key, value, null, number));
        }
        return entries;
    }
}
