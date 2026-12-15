using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace ChurchSlides.App.Editing;

/// <summary>
/// A narrow button showing the icon of the value in effect and ▾; a click opens the entries, each an icon and a name,
/// the current one checked (C11.3 decision 8). Used for Align, Vertical and Line spacing in both editors; the entries come
/// from <see cref="BoxSettingChoices"/>.
/// </summary>
public sealed class SymbolDropDown : ToggleButton
{
    private readonly Path shown;
    private IReadOnlyList<BoxSettingEntry> entries = [];
    private int checkedIndex = -1;

    public SymbolDropDown()
    {
        Focusable = false;
        Margin = new Thickness(2, 0, 2, 0);
        Padding = new Thickness(4, 3, 4, 3);
        shown = Icon(null);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(shown);
        row.Children.Add(new TextBlock { Text = "▾", Margin = new Thickness(3, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        Content = row;

        Menu = new ContextMenu { PlacementTarget = this, Placement = PlacementMode.Bottom, Foreground = Brushes.Black };
        Menu.Closed += (_, _) => IsChecked = false;
        Checked += (_, _) => OpenMenu();
    }

    /// <summary>The index of the entry clicked.</summary>
    public event Action<int>? Chosen;

    /// <summary>The list of entries, for the tests.</summary>
    internal ContextMenu Menu { get; }

    /// <summary>The icon key shown on the button.</summary>
    internal string? ShownIcon { get; private set; }

    /// <summary>Shows these entries, the checked one and the icon of the value in effect.</summary>
    public void Show<T>(BoxSettingChoices<T> choices) where T : struct
    {
        entries = choices.Entries;
        checkedIndex = choices.Checked;
        ShownIcon = choices.ShownIcon;
        shown.Data = TryFindResource(choices.ShownIcon) as Geometry;
    }

    private void OpenMenu()
    {
        Menu.Items.Clear();
        for (var i = 0; i < entries.Count; i++)
        {
            var index = i;
            // The icon goes in the header, so the check mark has the icon column to itself (as Title color does).
            var header = new StackPanel { Orientation = Orientation.Horizontal };
            header.Children.Add(Icon(TryFindResource(entries[i].Icon) as Geometry));
            header.Children.Add(new TextBlock { Text = entries[i].Name, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            var item = new MenuItem { Header = header, IsChecked = i == checkedIndex, Tag = entries[i].Name };
            item.Click += (_, _) =>
            {
                Menu.IsOpen = false;
                IsChecked = false;
                Chosen?.Invoke(index);
            };
            Menu.Items.Add(item);
        }
        Menu.IsOpen = true;
    }

    /// <summary>An icon as the <c>IconPath</c> style in <c>EditorIcons.xaml</c> draws it, in the text color around it.</summary>
    private static Path Icon(Geometry? data)
    {
        var path = new Path { Data = data, Width = 16, Height = 16, Stretch = Stretch.None, SnapsToDevicePixels = true, VerticalAlignment = VerticalAlignment.Center };
        path.SetBinding(Shape.FillProperty, new Binding { Path = new PropertyPath(TextElement.ForegroundProperty), RelativeSource = RelativeSource.Self });
        return path;
    }
}
