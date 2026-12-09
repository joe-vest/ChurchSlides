using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Rendering.Tests;

/// <summary>Small builders for resolved models, so tests read as the slide they draw.</summary>
internal static class Models
{
    public static RunStyle Style(double size = 0.07, string color = "#FFFFFF", string font = "Segoe UI", bool bold = false, bool italic = false, bool underline = false) =>
        new() { FontFamily = font, FontSize = size, ColorHex = color, Bold = bold, Italic = italic, Underline = underline };

    public static RenderTextRun Text(string text, RunStyle? style = null) => new() { Text = text, Style = style ?? Style() };

    public static RenderParagraph Para(params RenderRun[] runs) => new() { Runs = [.. runs] };

    /// <summary>A list or indented paragraph (SLD-024).</summary>
    public static RenderParagraph Item(int indent, string? marker, string text, RunStyle? style = null) =>
        new() { Runs = [Text(text, style)], Indent = indent, Marker = marker };

    public static RenderParagraph[] Lines(string text, RunStyle? style = null) =>
        [.. text.Split('\n').Select(line => Para(Text(line, style)))];

    public static RenderTextBox Box(
        RectRelative geometry,
        IEnumerable<RenderParagraph> paragraphs,
        HorizontalAlign h = HorizontalAlign.Center,
        VerticalAlign v = VerticalAlign.Middle,
        double lineSpacing = 1.0,
        Id<SlideTextBox>? id = null,
        bool copyright = false,
        Shadow? shadow = null,
        RunStyle? markerStyle = null,
        Outline? outline = null) => new()
        {
            SourceId = copyright ? null : id ?? Id<SlideTextBox>.New(),
            IsCopyright = copyright,
            Geometry = geometry,
            HAlign = h,
            VAlign = v,
            LineSpacing = lineSpacing,
            Shadow = shadow,
            Outline = outline,
            MarkerStyle = markerStyle ?? Style(),
            IndentStep = 1.5 * (markerStyle ?? Style()).FontSize,
            Paragraphs = [.. paragraphs],
        };

    public static RenderModel Slide(Background background, params RenderTextBox[] boxes) => new()
    {
        TemplateId = Id<Template>.New(),
        Background = background,
        TextBoxes = [.. boxes],
    };

    public static Background Solid(string hex) => new() { Kind = MediaKind.SolidColor, ColorHex = hex };

    public static Background Image(BackgroundFit fit)
    {
        LibraryRelativePath.TryCreate("Media/test.png", out var path);
        return new() { Kind = MediaKind.Image, MediaPath = path, Fit = fit };
    }

    public static readonly RectRelative Main = new(0.05, 0.05, 0.9, 0.75);
    public static readonly RectRelative CopyrightArea = new(0.05, 0.86, 0.9, 0.1);

    public const string Verse = "Amazing grace! How sweet the sound\nThat saved a wretch like me!\nI once was lost, but now am found;\nWas blind, but now I see.";

    /// <summary>A square logo made in code: a white ring with a gold cross on a transparent ground (SLD-031 keeps the transparency).</summary>
    public static BitmapSource TestLogo(int size = 200)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            var c = size / 2.0;
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(0xB0, 0x10, 0x20, 0x40)), new Pen(Brushes.White, size * 0.06), new Point(c, c), c * 0.9, c * 0.9);
            dc.DrawRectangle(Brushes.Gold, null, new Rect(c - (size * 0.06), size * 0.2, size * 0.12, size * 0.6));
            dc.DrawRectangle(Brushes.Gold, null, new Rect(size * 0.3, size * 0.35, size * 0.4, size * 0.12));
        }
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>A 4:3 test image made in code: a checker of colored quarters with a white border and a cross, so crops and stretches show.</summary>
    public static BitmapSource TestImage4x3(int width = 400, int height = 300)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
            var w = width / 2.0;
            var h = height / 2.0;
            const double b = 10;
            dc.DrawRectangle(Brushes.Firebrick, null, new Rect(b, b, w - b, h - b));
            dc.DrawRectangle(Brushes.SteelBlue, null, new Rect(w, b, w - b, h - b));
            dc.DrawRectangle(Brushes.SeaGreen, null, new Rect(b, h, w - b, h - b));
            dc.DrawRectangle(Brushes.Goldenrod, null, new Rect(w, h, w - b, h - b));
            dc.DrawEllipse(null, new Pen(Brushes.White, 6), new Point(w, h), h * 0.8, h * 0.8);
        }
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }
}
