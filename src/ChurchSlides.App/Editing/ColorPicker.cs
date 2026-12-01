using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace ChurchSlides.App.Editing;

/// <summary>
/// A color button: a swatch of the current color that opens the editors' swatches and a <c>#RRGGBB</c> field (C2.3
/// decision 6). Raises <see cref="Chosen"/>; the caller sets <see cref="Color"/> back from its view-model.
/// </summary>
public sealed class ColorPicker : ToggleButton
{
    /// <summary>The swatches every editor offers.</summary>
    public static readonly string[] Swatches =
        ["#FFFFFF", "#000000", "#D0D0D0", "#808080", "#404040", "#FFD700", "#FFF2CC", "#F9AB00", "#C5221F", "#8AB4F8", "#1A3A6B", "#81C995"];

    private readonly Border swatch = new() { Width = 14, Height = 14, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 4, 0) };
    private readonly TextBox hex = new() { Text = "#FFFFFF" };
    private string? color;

    public ColorPicker()
    {
        Focusable = false;
        Margin = new Thickness(2, 0, 2, 0);
        Padding = new Thickness(8, 3, 8, 3);
        Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { swatch, new TextBlock { Text = "▾" } } };

        var swatches = new WrapPanel();
        foreach (var value in Swatches)
        {
            var button = new Button { Width = 28, Height = 28, Margin = new Thickness(2), Background = FlowConverter.BrushOf(value), Focusable = false, ToolTip = value };
            button.Click += (_, _) => Choose(value);
            swatches.Children.Add(button);
        }
        var set = new Button { Content = "Set", Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(4, 0, 0, 0), Focusable = false };
        set.Click += (_, _) => ChooseTyped();
        hex.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            ChooseTyped();
        };
        var row = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(set, Dock.Right);
        row.Children.Add(set);
        row.Children.Add(hex);

        var popup = new Popup
        {
            PlacementTarget = this,
            StaysOpen = false,
            Child = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x30, 0x31, 0x34)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x5F, 0x63, 0x68)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8),
                Child = new StackPanel { Width = 200, Children = { swatches, row } },
            },
        };
        popup.SetBinding(Popup.IsOpenProperty, new Binding(nameof(IsChecked)) { Source = this, Mode = BindingMode.TwoWay });
    }

    /// <summary>A color picked from the swatches or typed.</summary>
    public event Action<string>? Chosen;

    /// <summary>The color shown, or null for none (a mixed selection).</summary>
    public string? Color
    {
        get => color;
        set
        {
            color = value;
            swatch.Background = value is null ? Brushes.Transparent : FlowConverter.BrushOf(value);
            if (value is not null) hex.Text = value;
        }
    }

    /// <summary><c>#RRGGBB</c> in capitals from "#ffd700" or "ffd700", or null when it isn't a color.</summary>
    public static string? Normalize(string? text)
    {
        var value = text?.Trim() ?? "";
        if (!value.StartsWith('#')) value = "#" + value;
        return value.Length == 7 && int.TryParse(value.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _)
            ? value.ToUpperInvariant()
            : null;
    }

    private void Choose(string value)
    {
        IsChecked = false;
        Color = value;
        Chosen?.Invoke(value);
    }

    private void ChooseTyped()
    {
        if (Normalize(hex.Text) is { } value)
            Choose(value);
        else if (Window.GetWindow(this) is { } owner)
            MessageBox.Show(owner, "Type a color as #RRGGBB, for example #FFD700.", "ChurchSlides");
    }
}
