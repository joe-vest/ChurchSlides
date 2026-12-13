using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ChurchSlides.App.Catalog;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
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
        Assert.Equal(11, list.Items.Count);
        h.ViewModel.Search.Text = "doxo";
        Dispatching.Until(() => list.Items.Count == 1);
        Assert.Same(h.ViewModel.Search.Selected, list.SelectedItem);

        window.Close();
    });

    [Theory]
    [InlineData(860.0)] // the opening width
    [InlineData(640.0)] // the narrowest it can be made
    public void CAT_002_every_catalog_button_shows_in_full_at_the_opening_and_the_narrowest_width(double width) => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        using var h = new CatalogHarness();
        var window = new CatalogWindow(h.ViewModel) { Left = -20000, Top = -20000, ShowActivated = false, Width = width };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        LayoutChecks.EveryButtonShowsInFull(window.Buttons, 10);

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

        var list = Find<ListBox>(window);
        Assert.Equal(5, list.Items.Count);
        var templates = Find<ComboBox>(window); // TPL-012: the Default Template drop-down
        Assert.False(templates.IsEnabled);
        list.SelectedIndex = 1; // Hymns (after Communion liturgy)
        Dispatching.Until(() => templates.IsEnabled);
        Assert.Equal("Hymns", Assert.IsType<EditorChoice<Id<Template>?>>(templates.SelectedItem).Name);
        Assert.Equal(5, templates.Items.Count); // None, Hymns, Plain, Scripture, Worship

        window.Close();
    });

    [Fact]
    public void IMP_001_the_import_from_freeshow_window_opens_and_closes() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        using var h = new CatalogHarness();
        FreeShowImportViewModel? dialog = null;
        h.ViewModel.ImportFreeShowRequested += d => dialog = d;
        h.ViewModel.ImportFreeShowCommand.Execute(null);
        var window = new FreeShowImportWindow(dialog!) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        Assert.Empty(Find<ListView>(window).Items);
        Assert.Equal([FreeShowImportViewModel.AllCategories], Find<ComboBox>(window).Items.Cast<string>()); // the FreeShow category filter

        window.Close();
    });

    private static T Find<T>(DependencyObject root)
        where T : DependencyObject => LayoutChecks.Descendants<T>(root).FirstOrDefault() ?? throw new InvalidOperationException($"No {typeof(T).Name}");
}
