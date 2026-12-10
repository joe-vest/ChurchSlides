using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Editing;

/// <summary>Font family names match ignoring case, as WPF looks them up (C10.9 decision 2).</summary>
public static class FontNames
{
    public static StringComparer Comparer => StringComparer.OrdinalIgnoreCase;
}

/// <summary>The outcome of adding a standard font. When refused, <see cref="Settings"/> is the unchanged input.</summary>
public sealed record FontEditResult(LibrarySettings Settings, string? RefusedReason = null)
{
    public bool Succeeded => RefusedReason is null;
}

/// <summary>
/// The Library's Standard fonts list (SLD-021d, C10.9 decision 5), in order. Every change returns new settings, or the same
/// instance when nothing changes.
/// </summary>
public static class FontListEditing
{
    public const string BlankReason = "Choose a font to add.";

    public static string DuplicateReason(string name) => $"{name} is already a standard font.";

    public static FontEditResult Add(LibrarySettings settings, string name)
    {
        name = name.Trim();
        if (name.Length == 0) return new(settings, BlankReason);
        if (Find(settings, name) is { } listed) return new(settings, DuplicateReason(listed));
        return new(settings with { StandardFonts = settings.StandardFonts.Add(name) });
    }

    public static LibrarySettings Remove(LibrarySettings settings, string name) =>
        Find(settings, name) is { } listed ? settings with { StandardFonts = settings.StandardFonts.Remove(listed) } : settings;

    /// <summary>One place up or down; nothing at the ends or for a font not listed.</summary>
    public static LibrarySettings Move(LibrarySettings settings, string name, bool up)
    {
        var fonts = settings.StandardFonts;
        var index = fonts.IndexOf(name, 0, FontNames.Comparer);
        var other = up ? index - 1 : index + 1;
        if (index < 0 || other < 0 || other >= fonts.Length) return settings;
        return settings with { StandardFonts = fonts.SetItem(index, fonts[other]).SetItem(other, fonts[index]) };
    }

    private static string? Find(LibrarySettings settings, string name) =>
        settings.StandardFonts.FirstOrDefault(f => FontNames.Comparer.Equals(f, name));
}
