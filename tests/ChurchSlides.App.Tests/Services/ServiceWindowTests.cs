using ChurchSlides.Domain.Model;
using System.Windows.Controls.Primitives;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.Rendering.Tests;

namespace ChurchSlides.App.Tests.Services;

/// <summary>Smoke tests of the Services window and the Service editor window (XAML, bindings) on the sample Library (C2.5b).</summary>
public sealed class ServiceWindowTests
{
    [Fact]
    public void SVC_004_the_services_window_opens_lists_the_sample_service_and_closes() => OnUiThread(h =>
    {
        var window = new ServicesWindow(h.ViewModel) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        var list = Find<ListBox>(window, "List");
        Assert.Single(list.Items);
        Assert.Same(h.ViewModel.Selected, list.SelectedItem);

        window.Close();
    });

    [Fact]
    public void SVC_002_the_service_editor_opens_on_the_sample_service_shows_items_slides_and_search_and_closes() => OnUiThread(h =>
    {
        var vm = h.Edit();
        var window = new ServiceEditorWindow(vm) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        Assert.Equal(12, Find<ListBox>(window, "ItemList").Items.Count);
        vm.ItemIndex = 2; // Amazing Grace
        Dispatching.Until(() => Find<ListBox>(window, "SlideList").Items.Count == 4);
        Assert.Equal(11, Find<ListBox>(window, "List").Items.Count); // the Catalog search

        window.Close();
        Assert.False(window.IsVisible);
    });

    [Fact]
    public void SVC_002_undo_redo_and_save_sit_in_the_tab_row() => OnUiThread(h =>
    {
        var window = new ServiceEditorWindow(h.Edit()) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        LayoutChecks.ButtonsSitInTheTabRow(Find<TabControl>(window, "Tabs"), "Undo", "Redo", "Save");

        window.Close();
    });

    [Theory]
    [InlineData(1280.0)] // the opening width
    [InlineData(900.0)] // the narrowest it can be made
    public void SVC_002_every_button_under_the_shows_list_shows_in_full_at_the_opening_and_the_narrowest_width(double width) => OnUiThread(h =>
    {
        var window = new ServiceEditorWindow(h.Edit()) { Left = -20000, Top = -20000, ShowActivated = false, Width = width };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        LayoutChecks.EveryButtonShowsInFull(Find<FrameworkElement>(window, "ItemButtons"), 6);

        window.Close();
    });

    [Theory]
    [InlineData(1280.0)] // the opening width
    [InlineData(900.0)] // the narrowest it can be made
    public void SVC_002_the_catalog_search_in_the_service_editor_fits_its_column_and_keeps_the_filters_with_their_labels(double width) => OnUiThread(h =>
    {
        var window = new ServiceEditorWindow(h.Edit()) { Left = -20000, Top = -20000, ShowActivated = false, Width = width };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        var list = Find<ListBox>(window, "List");
        Dispatching.Until(() => list.Items.Count == 11);
        window.UpdateLayout();

        // No row wider than the list, and the slide counts start in one line down the list, whatever the title's length.
        var scroll = LayoutChecks.Descendants<ScrollViewer>(list).First();
        Assert.True(scroll.ExtentWidth <= scroll.ViewportWidth + 0.5, $"The rows are {scroll.ExtentWidth:0} wide in a list of {scroll.ViewportWidth:0}");
        var counts = LayoutChecks.Descendants<TextBlock>(list).Where(t => t.Text.EndsWith(" slides", StringComparison.Ordinal) || t.Text.EndsWith(" slide", StringComparison.Ordinal))
            .Select(t => Math.Round(t.TranslatePoint(new Point(), list).X)).ToList();
        Assert.Equal(11, counts.Count);
        Assert.Single(counts.Distinct());

        // Each filter's label is on the line of its box.
        foreach (var (label, box) in new[] { ("Kind", "KindBox"), ("Category", "CategoryBox"), ("Tag", "TagBox") })
        {
            var text = LayoutChecks.Descendants<TextBlock>(window).First(t => t.Text == label && t.IsDescendantOf(Find<FrameworkElement>(window, "SearchView")));
            var combo = Find<ComboBox>(window, box);
            Assert.InRange(text.TranslatePoint(new Point(0, text.ActualHeight / 2), window).Y, combo.TranslatePoint(new Point(), window).Y, combo.TranslatePoint(new Point(0, combo.ActualHeight), window).Y);
        }

        window.Close();
    });

    [Fact]
    public void VAR_007_the_service_editor_opens_on_variables_with_a_row_per_variable_and_the_caret_in_the_first_not_filled() => OnUiThread(h =>
    {
        var vm = h.Edit();
        vm.SetVariable("preacher", "");
        var window = new ServiceEditorWindow(vm) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        var tab = Find<TabItem>(window, "VariablesTab");
        Assert.Equal("Variables (1 not filled)", tab.Header);
        tab.IsSelected = true;
        Dispatching.Until(() => TryFind<ItemsControl>(window, "VariableList") is { Items.Count: 4 } list &&
                                list.ItemContainerGenerator.ContainerFromIndex(3) is ContentPresenter { IsLoaded: true });
        var list = Find<ItemsControl>(window, "VariableList");
        Assert.Equal(Visibility.Visible, Find<ComboBox>((ContentPresenter)list.ItemContainerGenerator.ContainerFromIndex(1), "ChoiceBox").Visibility);
        Assert.Equal(Visibility.Visible, Find<TextBox>((ContentPresenter)list.ItemContainerGenerator.ContainerFromIndex(3), "LongBox").Visibility);
        Dispatching.Until(() => FocusManager.GetFocusedElement(window) is FrameworkElement { DataContext: ServiceVariableRow { Name: "preacher" } });

        h.Prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
        Assert.False(window.IsVisible);
    });

    [Fact]
    public void SVC_003_the_services_window_lists_the_service_templates_on_its_second_tab() => OnUiThread(h =>
    {
        var window = new ServicesWindow(h.ViewModel) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        Find<TabControl>(window, "Tabs").SelectedItem = Find<TabItem>(window, "TemplatesTab");
        Dispatching.Until(() => TryFind<ListBox>(window, "TemplateList") is { IsLoaded: true });

        var list = Find<ListBox>(window, "TemplateList");
        Assert.Single(list.Items);
        Assert.Same(h.ViewModel.SelectedTemplate, list.SelectedItem);

        window.Close();
    });

    [Fact]
    public void SVC_031_SVC_036_the_service_editor_shows_the_fill_line_and_fill_buttons_for_a_selected_placeholder() => OnUiThread(h =>
    {
        var vm = h.Edit();
        var window = new ServiceEditorWindow(vm) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        vm.ItemIndex = 4; // the sample's "Response song" Placeholder
        Dispatching.Until(() => TryFind<Button>(window, "AddButton") is { Content: "Fill" });

        Assert.Equal("Fill from the Catalog", Find<TextBlock>(window, "SearchHeadingText").Text);
        Assert.False(Find<ComboBox>(window, "CategoryBox").IsEnabled);
        Assert.False(Find<ComboBox>(window, "TagBox").IsEnabled); // CAT-008
        Assert.Equal(Visibility.Visible, Find<Button>(window, "NewShowFillButton").Visibility); // SVC-036
        Assert.NotNull(window.FindName("NewShowItem"));

        vm.ItemIndex = 0;
        Dispatching.Until(() => Find<Button>(window, "NewShowFillButton").Visibility == Visibility.Collapsed);

        h.Prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Fact]
    public void ACT_002_ACT_015_the_service_editor_actions_tab_lists_the_service_and_items_and_edits_the_sample_action() => OnUiThread(h =>
    {
        var vm = h.Edit();
        var window = new ServiceEditorWindow(vm) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        Find<TabItem>(window, "ActionsTab").IsSelected = true;
        Dispatching.Until(() => TryFind<ItemsControl>(window, "ActionRows") is { Items.Count: 1 } rows &&
                                rows.ItemContainerGenerator.ContainerFromIndex(0) is ContentPresenter { IsLoaded: true });

        var owners = Find<ListBox>(window, "OwnerList");
        Assert.Equal(13, owners.Items.Count); // the Service, then its 12 items
        Assert.Equal(0, owners.SelectedIndex);
        Assert.Equal("Service Actions", Find<TextBlock>(window, "HeadingText").Text);
        var row = (ContentPresenter)Find<ItemsControl>(window, "ActionRows").ItemContainerGenerator.ContainerFromIndex(0);
        Assert.Equal("Timer expired", ((EditorChoice<ActionTrigger>)Find<ComboBox>(row, "TriggerBox").SelectedItem).Name);
        Assert.Equal("ServiceStart", Find<ComboBox>(row, "TriggerTimerBox").SelectedItem); // TMR-012
        Assert.Equal(Visibility.Visible, Find<ComboBox>(row, "ItemBox").Visibility); // Go to item (ACT-023)
        Assert.Equal(Visibility.Collapsed, Find<ComboBox>(row, "SlideBox").Visibility);

        Find<Button>(window, "AddActionButton").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Equal(2, vm.Service.Actions.Length);
        Dispatching.Until(() => Find<ItemsControl>(window, "ActionRows").Items.Count == 2);
        Assert.True(vm.CanUndo);

        h.Prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    private static void OnUiThread(Action<ServicesHarness> test) => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        using var h = new ServicesHarness();
        test(h);
    });

    private static T Find<T>(DependencyObject root, string name)
        where T : FrameworkElement => TryFind<T>(root, name) ?? throw new InvalidOperationException($"No {typeof(T).Name} {name}");

    private static T? TryFind<T>(DependencyObject root, string name)
        where T : FrameworkElement
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if ((child is T element && element.Name == name ? element : TryFind<T>(child, name)) is { } found) return found;
        }
        return null;
    }
}
