using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ChurchSlides.App.Catalog;
using ChurchSlides.Rendering.Tests;

namespace ChurchSlides.App.Tests.Catalog;

/// <summary>Smoke tests of the Catalog and Categories windows (XAML, bindings) on the sample Library (C2.4b).</summary>
public sealed class CatalogWindowTests
{
    [Fact]
    public void CAT_003_the_catalog_window_opens_lists_the_sample_shows_filters_as_you_type_and_closes() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        using var h = new CatalogHarness();
        var window = new CatalogWindow(h.ViewModel) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        var list = Find<ListBox>(window);
        Assert.Equal(6, list.Items.Count);
        h.ViewModel.Search.Text = "doxo";
        Dispatching.Until(() => list.Items.Count == 1);
        Assert.Same(h.ViewModel.Search.Selected, list.SelectedItem);

        window.Close();
    });

    [Fact]
    public void CAT_002_the_categories_window_opens_lists_the_categories_and_closes() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        using var h = new CatalogHarness();
        var window = new CategoriesWindow(h.ViewModel.NewCategories()) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        Assert.Equal(4, Find<ListBox>(window).Items.Count);

        window.Close();
    });

    private static T Find<T>(DependencyObject root)
        where T : DependencyObject => TryFind<T>(root) ?? throw new InvalidOperationException($"No {typeof(T).Name}");

    private static T? TryFind<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if ((child as T ?? TryFind<T>(child)) is { } found) return found;
        }
        return null;
    }
}
