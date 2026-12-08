using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ChurchSlides.App;

/// <summary>
/// A Slide title in the slide lists (C10.2 decision 6, SHOW-009): a rounded chip filled with its title color and white
/// text, or plain text in the list's own color when <see cref="Color"/> is null. Code-only, so it needs no App resource.
/// </summary>
public sealed class TitleChip : Border
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(TitleChip), new PropertyMetadata("", (d, e) => ((TitleChip)d).text.Text = (string?)e.NewValue ?? ""));

    public static readonly DependencyProperty ColorProperty =
        DependencyProperty.Register(nameof(Color), typeof(string), typeof(TitleChip), new PropertyMetadata(null, (d, _) => ((TitleChip)d).Paint()));

    private static readonly Dictionary<string, SolidColorBrush> Cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly TextBlock text = new() { TextTrimming = TextTrimming.CharacterEllipsis };

    public TitleChip()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        CornerRadius = new CornerRadius(3);
        Child = text;
        Paint();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>The title color as <c>#RRGGBB</c>; null for a plain title.</summary>
    public string? Color
    {
        get => (string?)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    private void Paint()
    {
        if (Color is { } hex)
        {
            Background = BrushOf(hex);
            Padding = new Thickness(5, 0, 5, 1);
            text.Foreground = Brushes.White;
        }
        else
        {
            ClearValue(BackgroundProperty);
            ClearValue(PaddingProperty);
            text.ClearValue(TextBlock.ForegroundProperty);
        }
    }

    /// <summary>One frozen brush per palette color, shared by every chip.</summary>
    private static SolidColorBrush BrushOf(string hex)
    {
        if (Cache.TryGetValue(hex, out var brush)) return brush;
        brush = new SolidColorBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        Cache[hex] = brush;
        return brush;
    }
}
