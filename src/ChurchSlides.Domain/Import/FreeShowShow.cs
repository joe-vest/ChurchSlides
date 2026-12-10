using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.Domain.Import;

/// <summary>A FreeShow global group: the name FreeShow shows for it and its color (<c>#rrggbb</c>, or null).</summary>
public sealed record FreeShowGroup(string Name, string? Color);

/// <summary>
/// FreeShow's global groups by key (C10.8 decisions 3 and 5): FreeShow's own defaults, overridden by those in its
/// settings file.
/// </summary>
public sealed record FreeShowGroups(ImmutableDictionary<string, FreeShowGroup> ByKey)
{
    /// <summary>FreeShow's built-in groups, as it names and colors them.</summary>
    public static FreeShowGroups Defaults { get; } = new(new Dictionary<string, FreeShowGroup>
    {
        ["verse"] = new("Verse", "#5825f5"),
        ["chorus"] = new("Chorus", "#f525d2"),
        ["pre_chorus"] = new("Pre-Chorus", "#8825f5"),
        ["bridge"] = new("Bridge", "#f52598"),
        ["tag"] = new("Tag", "#7525f5"),
        ["intro"] = new("Intro", "#d525f5"),
        ["outro"] = new("Outro", "#a525f5"),
        ["break"] = new("Break", "#f5255e"),
    }.ToImmutableDictionary(StringComparer.Ordinal));

    /// <summary>The name FreeShow shows for a built-in group key; null for any other key.</summary>
    public static string? DefaultName(string key) => Defaults.ByKey.GetValueOrDefault(key)?.Name;

    public FreeShowGroups With(string key, FreeShowGroup group) => new(ByKey.SetItem(key, group));

    public FreeShowGroup? Find(string? key) => key is null ? null : ByKey.GetValueOrDefault(key);

    /// <summary>True when a slide's title is the name of a group, ignoring case.</summary>
    public bool IsGroupName(string label) => ByKey.Values.Any(g => string.Equals(g.Name, label, StringComparison.OrdinalIgnoreCase));
}

/// <summary>One slide of an imported show, ready to become a new Slide.</summary>
public sealed record ImportedSlide(string Label, string? LabelColor, bool SkippedByDefault, RichText Content);

/// <summary>
/// A FreeShow show read for import (IMP-001, IMP-002, C10.8 decisions 2-8a). A one-time conversion (DEC-008): only the
/// title, slides in playback order, their titles and text, the metadata and the category's name are kept.
/// </summary>
public sealed record FreeShowShow(string Title, string? CategoryName, ImmutableArray<ImportedSlide> Slides, SongMetadata? Metadata)
{
    /// <summary>
    /// Reads a <c>.show</c> file's JSON (<c>[id, show]</c>). <paramref name="categoryNames"/> maps FreeShow category keys to
    /// their names in its settings. Throws <see cref="FormatException"/> when the file can't be read as a show.
    /// </summary>
    public static FreeShowShow Parse(string json, FreeShowGroups groups, IReadOnlyDictionary<string, string> categoryNames, bool keepEmphasis)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() < 2 || root[1].ValueKind != JsonValueKind.Object)
                throw new FormatException("Not a FreeShow show.");
            return Read(root[1], groups, categoryNames, keepEmphasis);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            throw new FormatException("Not a FreeShow show: " + e.Message, e);
        }
    }

    /// <summary>A FreeShow category name as words: its built-in names are stored as keys such as <c>category.scripture</c>.</summary>
    public static string CategoryWords(string name)
    {
        const string prefix = "category.";
        if (!name.StartsWith(prefix, StringComparison.Ordinal) || name.Length == prefix.Length) return name.Trim();
        var words = name[prefix.Length..].Replace('_', ' ');
        return char.ToUpper(words[0], CultureInfo.InvariantCulture) + words[1..];
    }

    private static FreeShowShow Read(JsonElement show, FreeShowGroups groups, IReadOnlyDictionary<string, string> categoryNames, bool keepEmphasis)
    {
        var slides = show.GetProperty("slides");
        if (slides.ValueKind != JsonValueKind.Object) throw new FormatException("The show's slides aren't a map.");

        var title = (String(show, "name") ?? "").Trim();
        if (title.Length == 0 && Object(show, "meta") is { } meta) title = (String(meta, "title") ?? "").Trim();
        if (title.Length == 0) throw new FormatException("The show has no name.");

        var category = String(show, "category") is { } key && categoryNames.TryGetValue(key, out var name) ? CategoryWords(name) : null;

        return new FreeShowShow(
            title,
            string.IsNullOrEmpty(category) ? null : category,
            ReadSlides(show, slides, groups, keepEmphasis),
            ReadMetadata(Object(show, "meta")));
    }

    /// <summary>A layout entry as played: its slide, then that slide's children; numbered as one (decision 4).</summary>
    private sealed record PlayedEntry(string Label, bool Numbered, string? Color, string? GlobalGroup, List<(bool Skipped, RichText Content)> Slides)
    {
        public string Text => string.Join("\n\f", Slides.Select(s => s.Content.ToPlainText()));
    }

    private static ImmutableArray<ImportedSlide> ReadSlides(JsonElement show, JsonElement slides, FreeShowGroups groups, bool keepEmphasis)
    {
        if (Layout(show) is not { } layout) return [];

        var played = new List<PlayedEntry>();
        foreach (var entry in Items(layout, "slides"))
        {
            if (entry.ValueKind != JsonValueKind.Object || String(entry, "id") is not { } id || Object(slides, id) is not { } parent) continue;
            var disabled = Bool(entry, "disabled");
            var global = String(parent, "globalGroup");
            var group = (String(parent, "group") ?? "").Trim();
            var known = groups.Find(global);
            var (label, numbered) = group.Length > 0 ? (group, groups.IsGroupName(group)) : (known?.Name ?? "", known is not null);

            var current = new PlayedEntry(label, numbered, String(parent, "color"), global, [(disabled, Content(parent, keepEmphasis))]);
            foreach (var childId in Items(parent, "children").Select(c => c.ValueKind == JsonValueKind.String ? c.GetString() : null))
            {
                if (childId is null || Object(slides, childId) is not { } child) continue;
                var childDisabled = disabled || (Object(entry, "children") is { } overrides && Object(overrides, childId) is { } o && Bool(o, "disabled"));
                current.Slides.Add((childDisabled, Content(child, keepEmphasis)));
            }
            played.Add(current);
        }

        var labels = Numbered(played);
        var result = ImmutableArray.CreateBuilder<ImportedSlide>();
        for (var i = 0; i < played.Count; i++)
        {
            var color = ChosenColor(played[i], labels[i], groups);
            result.AddRange(played[i].Slides.Select(s => new ImportedSlide(labels[i], color, s.Skipped, s.Content)));
        }
        return result.ToImmutable();
    }

    /// <summary>
    /// Decision 4: a group title used by more than one different entry is numbered in playback order; entries with
    /// the same text share a number. Typed titles stay as written.
    /// </summary>
    private static List<string> Numbered(List<PlayedEntry> entries)
    {
        var labels = entries.Select(s => s.Label).ToList();
        foreach (var same in entries.Select((s, i) => (s, i)).Where(x => x.s.Numbered && x.s.Label.Length > 0)
                     .GroupBy(x => x.s.Label, StringComparer.OrdinalIgnoreCase))
        {
            var texts = same.Select(x => x.s.Text).Distinct().ToList();
            if (texts.Count < 2) continue;
            foreach (var (entry, index) in same)
                labels[index] = $"{entry.Label} {texts.IndexOf(entry.Text) + 1}";
        }
        return labels;
    }

    /// <summary>
    /// Decision 5: a color differing from FreeShow's own for the slide's global group was chosen; it becomes the nearest
    /// palette color, kept only when that differs from the title's automatic color.
    /// </summary>
    private static string? ChosenColor(PlayedEntry entry, string label, FreeShowGroups groups)
    {
        if (Rgb(entry.Color) is not { } chosen) return null;
        if (Rgb(groups.Find(entry.GlobalGroup)?.Color) is { } own && own == chosen) return null;

        var nearest = SlideTitleColors.Palette.MinBy(c => Distance(Rgb(c.Hex)!.Value, chosen))!;
        return nearest == SlideTitleColors.Automatic(label) ? null : nearest.Name;
    }

    private static int Distance((int R, int G, int B) a, (int R, int G, int B) b) =>
        ((a.R - b.R) * (a.R - b.R)) + ((a.G - b.G) * (a.G - b.G)) + ((a.B - b.B) * (a.B - b.B));

    private static (int R, int G, int B)? Rgb(string? hex)
    {
        var digits = (hex ?? "").Trim().TrimStart('#');
        if (digits.Length != 6 || !int.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value)) return null;
        return ((value >> 16) & 0xff, (value >> 8) & 0xff, value & 0xff);
    }

    private static JsonElement? Layout(JsonElement show)
    {
        if (Object(show, "layouts") is not { } layouts) return null;
        var active = Object(show, "settings") is { } settings ? String(settings, "activeLayout") : null;
        if (active is not null && Object(layouts, active) is { } chosen) return chosen;
        return layouts.EnumerateObject().Select(p => p.Value).FirstOrDefault(v => v.ValueKind == JsonValueKind.Object) is { ValueKind: JsonValueKind.Object } first
            ? first
            : null;
    }

    /// <summary>Decisions 6-7: every text item's lines, one paragraph each; only bold and italic kept when asked.</summary>
    private static RichText Content(JsonElement slide, bool keepEmphasis)
    {
        var paragraphs = new List<Paragraph>();
        foreach (var item in Items(slide, "items"))
        {
            if (item.ValueKind != JsonValueKind.Object || String(item, "type") is { } type && type != "text") continue;
            foreach (var line in Items(item, "lines"))
            {
                var runs = Items(line, "text");
                paragraphs.Add(new Paragraph
                {
                    Inlines = [.. runs.Where(r => r.ValueKind == JsonValueKind.Object && String(r, "value") is { Length: > 0 })
                        .Select(r => new TextRun { Text = String(r, "value")!, Format = keepEmphasis ? Emphasis(String(r, "style")) : null })],
                });
            }
        }
        return paragraphs.Count == 0 ? RichText.Empty : RichTextEdit.Normalize(new RichText { Paragraphs = [.. paragraphs] });
    }

    /// <summary>IMP-002: <c>font-weight</c> bold (or 600 and above) and <c>font-style: italic</c>; nothing else.</summary>
    private static RunFormat? Emphasis(string? css)
    {
        bool bold = false, italic = false;
        foreach (var declaration in (css ?? "").Split(';'))
        {
            var parts = declaration.Split(':', 2);
            if (parts.Length != 2) continue;
            var (property, value) = (parts[0].Trim().ToLowerInvariant(), parts[1].Trim().ToLowerInvariant());
            if (property == "font-weight")
                bold = value is "bold" or "bolder" || (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var weight) && weight >= 600);
            else if (property == "font-style")
                italic = value is "italic" or "oblique";
        }
        return bold || italic ? new RunFormat { Bold = bold ? true : null, Italic = italic ? true : null } : null;
    }

    /// <summary>Decision 8: authors, CCLI number and copyright; "Public Domain" sets the flag instead; null when all are empty.</summary>
    private static SongMetadata? ReadMetadata(JsonElement? meta)
    {
        if (meta is not { } m) return null;
        var authors = Clean(String(m, "author"));
        var ccli = Clean(String(m, "CCLI"));
        var copyright = Clean(ShowText.StripCopyrightPrefix(String(m, "copyright") ?? ""));
        var publicDomain = string.Equals(copyright, "Public Domain", StringComparison.OrdinalIgnoreCase);
        if (publicDomain) copyright = null;
        if (authors is null && ccli is null && copyright is null && !publicDomain) return null;
        return new SongMetadata { Authors = authors, CcliSongNumber = ccli, Copyright = copyright, IsPublicDomain = publicDomain };

        static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static JsonElement? Object(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object ? value : null;

    /// <summary>The elements of an array property; none when it is missing or not an array.</summary>
    private static IEnumerable<JsonElement> Items(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray()
            : [];

    /// <summary>A string, or a number as written; null for anything else.</summary>
    private static string? String(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value)
            ? value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.GetRawText(),
                _ => null,
            }
            : null;

    private static bool Bool(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;
}
