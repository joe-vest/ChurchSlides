using ChurchSlides.Rendering;

namespace ChurchSlides.App;

/// <summary>
/// Where the Output window goes (C2.2 decision 6). Pure, so the choice is tested without displays. Full screen on the
/// chosen display (LIVE-001), else on the first display that isn't the primary. With neither, a resizable window of half
/// the primary's size, centered on it, and a notice (LIVE-002). The window's size is fixed so the pre-render size is.
/// </summary>
/// <param name="Bounds">The window's rectangle in physical pixels; its size is the size slides are rendered at.</param>
public sealed record OutputPlacement(DisplayInfo Display, bool FullScreen, PixelRect Bounds, string? Notice)
{
    private static readonly DisplayInfo NoDisplay = new("", new PixelRect(0, 0, 1280, 800), IsPrimary: true, RefreshHz: 60);

    public PixelSize Size => new(Bounds.Width, Bounds.Height);

    /// <param name="chosen">The device name from local settings, or null for the default.</param>
    public static OutputPlacement Choose(IReadOnlyList<DisplayInfo> displays, string? chosen)
    {
        var target = chosen is null
            ? displays.FirstOrDefault(d => !d.IsPrimary)
            : displays.FirstOrDefault(d => string.Equals(d.DeviceName, chosen, StringComparison.OrdinalIgnoreCase));
        if (target is not null)
            return new OutputPlacement(target, true, target.Bounds, null);

        var primary = displays.FirstOrDefault(d => d.IsPrimary) ?? displays.FirstOrDefault() ?? NoDisplay;
        var b = primary.Bounds;
        var window = new PixelRect(b.X + b.Width / 4, b.Y + b.Height / 4, b.Width / 2, b.Height / 2);
        const string Where = "When you present, the Output opens in a window on the main display."; // F20: shown from startup, before it opens
        var notice = chosen is null
            ? $"No second display found. {Where}"
            : $"The Output display {chosen} isn't connected. {Where}";
        return new OutputPlacement(primary, false, window, notice);
    }
}
