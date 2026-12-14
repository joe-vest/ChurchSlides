using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ChurchSlides.App.Tests;

/// <summary>Checks that controls show in full: buttons not cut off by the panel that holds them, text not cut off by its box.</summary>
internal static class LayoutChecks
{
    public static IEnumerable<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found) yield return found;
            else foreach (var inner in Descendants<T>(child)) yield return inner;
        }
    }

    /// <summary>
    /// Every button in the panel gets its full width and ends inside the panel's parent. (A panel arranged narrower than it
    /// wants keeps its wanted width as ActualWidth and is clipped, so the parent is the width that shows.)
    /// </summary>
    public static void EveryButtonShowsInFull(FrameworkElement panel, int count)
    {
        panel.UpdateLayout();
        var frame = (FrameworkElement)VisualTreeHelper.GetParent(panel);
        var buttons = Descendants<Button>(panel).ToList();
        Assert.Equal(count, buttons.Count);
        foreach (var button in buttons)
        {
            var bounds = button.TransformToAncestor(frame).TransformBounds(new Rect(button.RenderSize));
            var fullWidth = button.ActualWidth + button.Margin.Left + button.Margin.Right >= button.DesiredSize.Width - 0.5;
            Assert.True(fullWidth && bounds.Right <= frame.ActualWidth + 0.5,
                $"\"{button.Content}\" is cut off: it ends at {bounds.Right:0} of {frame.ActualWidth:0}, {button.ActualWidth:0} wide");
        }
    }

    /// <summary>The buttons sit on the tab row: level with the tab headers, right of the last one (C11.3 decision 3).</summary>
    public static void ButtonsSitInTheTabRow(TabControl tabs, params string[] contents)
    {
        tabs.UpdateLayout();
        var window = Window.GetWindow(tabs)!;
        var headers = tabs.Items.OfType<TabItem>().Select(t => t.TransformToAncestor(window).TransformBounds(new Rect(t.RenderSize))).ToList();
        var buttons = Descendants<Button>(window).ToList();
        foreach (var content in contents)
        {
            var button = buttons.Single(b => b.Content as string == content && b.IsVisible);
            var bounds = button.TransformToAncestor(window).TransformBounds(new Rect(button.RenderSize));
            var middle = (bounds.Top + bounds.Bottom) / 2;
            Assert.True(middle > headers[0].Top && middle < headers[0].Bottom, $"\"{content}\" is at {bounds.Top:0}, not in the tab row ({headers[0].Top:0} to {headers[0].Bottom:0})");
            Assert.True(bounds.Left > headers.Max(h => h.Right), $"\"{content}\" overlaps the tab headers");
        }
    }

    /// <summary>The text of every text box in the panel fits its box, with no part scrolled out of sight.</summary>
    public static void EveryTextShowsInFull(FrameworkElement panel, int count)
    {
        panel.UpdateLayout();
        var boxes = Descendants<TextBox>(panel).ToList();
        Assert.Equal(count, boxes.Count);
        foreach (var box in boxes)
            Assert.True(box.ExtentWidth <= box.ViewportWidth + 0.5, $"\"{box.Text}\" is cut off: {box.ExtentWidth:0} wide in a box of {box.ViewportWidth:0}");
    }
}
