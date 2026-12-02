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

        Assert.Equal(10, Find<ListBox>(window, "ItemList").Items.Count);
        vm.ItemIndex = 1;
        Dispatching.Until(() => Find<ListBox>(window, "SlideList").Items.Count == 4);
        Assert.Equal(10, Find<ListBox>(window, "List").Items.Count); // the Catalog search

        window.Close();
        Assert.False(window.IsVisible);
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
    public void TMR_001_the_service_editor_has_a_timers_tab_with_a_row_per_timer() => OnUiThread(h =>
    {
        var vm = h.Edit();
        h.Prompts.Texts.Enqueue("Countdown");
        vm.Timers.Add();
        var window = new ServiceEditorWindow(vm) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        var tab = Find<TabItem>(window, "TimersTab");
        Assert.Equal("Timers", tab.Header);
        tab.IsSelected = true;
        Dispatching.Until(() => TryFind<ItemsControl>(window, "TimerList") is { Items.Count: 1 } list &&
                                list.ItemContainerGenerator.ContainerFromIndex(0) is ContentPresenter { IsLoaded: true });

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
    public void SVC_031_the_service_editor_shows_the_fill_line_and_a_fill_button_for_a_selected_placeholder() => OnUiThread(h =>
    {
        var vm = h.Edit();
        var window = new ServiceEditorWindow(vm) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        vm.ItemIndex = 3; // the sample's "Response song" Placeholder
        Dispatching.Until(() => TryFind<Button>(window, "AddButton") is { Content: "Fill" });

        Assert.Equal("Fill from the Catalog", Find<TextBlock>(window, "SearchHeadingText").Text);
        Assert.False(Find<ComboBox>(window, "CategoryBox").IsEnabled);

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
