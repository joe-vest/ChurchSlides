using System.Windows.Media;

namespace ChurchSlides.Rendering;

/// <summary>Colors from the model's hex strings. An unreadable value falls back instead of throwing (LIB-011).</summary>
internal static class Paint
{
    public static Color Color(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return fallback;
        try
        {
            return ColorConverter.ConvertFromString(hex) is Color c ? c : fallback;
        }
        catch (FormatException)
        {
            return fallback;
        }
    }

    public static SolidColorBrush Brush(string? hex) => Frozen(new SolidColorBrush(Color(hex, Colors.White)));

    public static T Frozen<T>(T f) where T : System.Windows.Freezable
    {
        f.Freeze();
        return f;
    }
}
