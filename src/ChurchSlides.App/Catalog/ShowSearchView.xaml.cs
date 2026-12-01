using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChurchSlides.App.Catalog;

/// <summary>
/// The search box, filters and results over a <see cref="ShowSearchViewModel"/>. Up and Down in the box move through
/// the results; Enter or a double-click raises <see cref="Chosen"/> for the selected Show.
/// </summary>
public partial class ShowSearchView : UserControl
{
    public ShowSearchView()
    {
        InitializeComponent();
    }

    /// <summary>Enter or a double-click on a Show.</summary>
    public event Action? Chosen;

    private ShowSearchViewModel? ViewModel => DataContext as ShowSearchViewModel;

    public void FocusBox() => Keyboard.Focus(Box);

    private void OnBoxKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down or Key.Up:
                ViewModel?.MoveSelection(e.Key == Key.Down ? 1 : -1);
                if (List.SelectedItem is { } item) List.ScrollIntoView(item);
                e.Handled = true;
                break;
            case Key.Enter:
                Chosen?.Invoke();
                e.Handled = true;
                break;
        }
    }

    private void OnListKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        Chosen?.Invoke();
        e.Handled = true;
    }

    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(List, source) is ListBoxItem)
            Chosen?.Invoke();
    }
}
