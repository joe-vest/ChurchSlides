using System.Windows.Media;
using ChurchSlides.Domain.Editing;

namespace ChurchSlides.App;

/// <summary>
/// The font families WPF can draw on this computer (C10.9 decision 3): <see cref="Fonts.SystemFontFamilies"/>, the list the
/// font menus use, read once and kept. A font installed while the app runs counts after a restart.
/// </summary>
public sealed class InstalledFonts
{
    private readonly HashSet<string> set;

    public InstalledFonts(IEnumerable<string> names)
    {
        set = new HashSet<string>(names, FontNames.Comparer);
        Names = [.. set.Order(StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>A–Z, once each ignoring case.</summary>
    public IReadOnlyList<string> Names { get; }

    public bool Contains(string name) => set.Contains(name);

    public static InstalledFonts FromSystem() => new(Fonts.SystemFontFamilies.Select(f => f.Source));
}
