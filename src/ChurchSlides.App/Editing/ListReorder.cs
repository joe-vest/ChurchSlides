using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;

namespace ChurchSlides.App.Editing;

/// <summary>
/// Drag and drop to reorder a vertical list (C2.4 decision 12, C2.5 decision 7): a row dragged within the list shows an
/// insertion line on a canvas laid over it, and a drop reports the row's index and the gap it was dropped into (0 above
/// the first row, the row count below the last).
/// </summary>
internal sealed class ListReorder
{
    private readonly ListBox list;
    private readonly Canvas layer;
    private readonly Rectangle line;
    private readonly string format;
    private readonly Action<int, int> drop;
    private Point? start;
    private int from = -1;

    /// <param name="format">The drag data format, unique to this list, so rows from elsewhere are refused.</param>
    /// <param name="drop">Called with the dragged row's index and the gap.</param>
    public ListReorder(ListBox list, Canvas layer, Rectangle line, string format, Action<int, int> drop)
    {
        this.list = list;
        this.layer = layer;
        this.line = line;
        this.format = format;
        this.drop = drop;
        list.AllowDrop = true;
        list.PreviewMouseLeftButtonDown += OnMouseDown;
        list.PreviewMouseMove += OnMouseMove;
        list.DragOver += OnDragOver;
        list.DragLeave += (_, _) => line.Visibility = Visibility.Collapsed;
        list.Drop += OnDrop;
    }

    /// <summary>The row under a mouse event's source, or null.</summary>
    public static ListBoxItem? RowAt(ListBox list, object source) =>
        source is DependencyObject element ? ItemsControl.ContainerFromElement(list, element) as ListBoxItem : null;

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        var row = RowAt(list, e.OriginalSource);
        from = row is null ? -1 : list.ItemContainerGenerator.IndexFromContainer(row);
        start = from < 0 ? null : e.GetPosition(list);
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (start is not { } origin || e.LeftButton != MouseButtonState.Pressed) return;
        var moved = e.GetPosition(list) - origin;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        start = null;
        DragDrop.DoDragDrop(list, new DataObject(format, from), DragDropEffects.Move);
        line.Visibility = Visibility.Collapsed;
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (!e.Data.GetDataPresent(format))
        {
            e.Effects = DragDropEffects.None;
            return;
        }
        var (_, y) = GapAt(e);
        e.Effects = DragDropEffects.Move;
        line.Width = list.ActualWidth;
        Canvas.SetTop(line, Math.Max(0, y - 1));
        line.Visibility = Visibility.Visible;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        line.Visibility = Visibility.Collapsed;
        if (e.Data.GetData(format) is not int dragged) return;
        var (gap, _) = GapAt(e);
        e.Handled = true;
        drop(dragged, gap);
    }

    /// <summary>The gap under the pointer and its height on the canvas.</summary>
    private (int Gap, double Y) GapAt(DragEventArgs e)
    {
        if (RowAt(list, e.OriginalSource) is { } row)
        {
            var index = list.ItemContainerGenerator.IndexFromContainer(row);
            var after = e.GetPosition(row).Y > row.ActualHeight / 2;
            return (after ? index + 1 : index, row.TranslatePoint(new Point(0, after ? row.ActualHeight : 0), layer).Y);
        }
        var last = list.Items.Count > 0 ? list.ItemContainerGenerator.ContainerFromIndex(list.Items.Count - 1) as ListBoxItem : null;
        return (list.Items.Count, last?.TranslatePoint(new Point(0, last.ActualHeight), layer).Y ?? 0);
    }
}
