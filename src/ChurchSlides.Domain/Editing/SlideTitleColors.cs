using System.Collections.Immutable;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Editing;

/// <summary>A title color: its saved name, the name the menu shows and its color as <c>#RRGGBB</c>.</summary>
public sealed record TitleColor(string Name, string DisplayName, string Hex);

/// <summary>
/// Slide title colors (SHOW-009, C10.2 decisions 2-5): a fixed palette, the automatic rule from the title's first word,
/// and a color chosen per title. Never projected.
/// </summary>
public static class SlideTitleColors
{
    public static TitleColor Blue { get; } = new("blue", "Blue", "#1A73E8");
    public static TitleColor Red { get; } = new("red", "Red", "#C5221F");
    public static TitleColor Orange { get; } = new("orange", "Orange", "#B35C00");
    public static TitleColor Purple { get; } = new("purple", "Purple", "#8430CE");
    public static TitleColor Green { get; } = new("green", "Green", "#188038");
    public static TitleColor Teal { get; } = new("teal", "Teal", "#3F7F7F");
    public static TitleColor Yellow { get; } = new("yellow", "Yellow", "#8C6D00");
    public static TitleColor Pink { get; } = new("pink", "Pink", "#C2185B");

    /// <summary>The order the Title color menu lists them in.</summary>
    public static ImmutableArray<TitleColor> Palette { get; } = [Blue, Red, Orange, Purple, Green, Teal, Yellow, Pink];

    private static readonly Dictionary<string, TitleColor> ByFirstWord = new(StringComparer.OrdinalIgnoreCase)
    {
        ["verse"] = Blue,
        ["chorus"] = Red,
        ["refrain"] = Red,
        ["pre-chorus"] = Orange,
        ["prechorus"] = Orange,
        ["bridge"] = Purple,
        ["tag"] = Green,
        ["ending"] = Green,
        ["outro"] = Green,
        ["intro"] = Teal,
        ["interlude"] = Teal,
    };

    /// <summary>The palette entry with this name, ignoring case; null for anything else.</summary>
    public static TitleColor? Find(string? name) =>
        name is null ? null : Palette.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The rule: the title's first word (its leading letters and hyphens) picks the color; null is neutral.</summary>
    public static TitleColor? Automatic(string? label)
    {
        var text = (label ?? "").TrimStart();
        var length = 0;
        while (length < text.Length && (char.IsLetter(text[length]) || text[length] == '-')) length++;
        return length == 0 ? null : ByFirstWord.GetValueOrDefault(text[..length]);
    }

    /// <summary>The slide's color: the chosen one when it is a palette name, otherwise the rule's (a hand-edited unknown name reads as automatic).</summary>
    public static TitleColor? Of(Slide slide) => Find(slide.LabelColor) ?? Automatic(slide.Label);

    private static bool SameTitle(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Chooses <paramref name="name"/> (a palette name, or null for Automatic) for every slide titled <paramref name="label"/>.
    /// A chosen color is kept even when it equals the automatic one. An empty title colors nothing.
    /// Returns the same Show when nothing changes.
    /// </summary>
    public static Show SetForTitle(Show show, string label, string? name)
    {
        if (name is not null && Find(name) is null)
            throw new ArgumentException($"'{name}' is not a title color.", nameof(name));
        if (string.IsNullOrWhiteSpace(label)) return show;

        var color = Find(name)?.Name;
        var changed = false;
        var slides = show.Slides.Select(s =>
        {
            if (!SameTitle(s.Label, label) || s.LabelColor == color) return s;
            changed = true;
            return s with { LabelColor = color };
        }).ToImmutableArray();

        return changed ? show with { Slides = slides } : show;
    }
}
