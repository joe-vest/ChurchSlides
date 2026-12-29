using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ChurchSlides.App.Settings;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Rendering.Tests;

namespace ChurchSlides.App.Tests.Settings;

/// <summary>Smoke test of the Settings window (XAML, bindings) on the sample Library (C2.6b).</summary>
public sealed class SettingsWindowTests
{
    [Fact]
    public void LIB_001_SLD_004_TMR_001_the_settings_window_opens_on_the_sample_library_switches_tabs_and_closes() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        using var h = new SettingsHarness();
        var window = new SettingsWindow(h.Vm) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        Assert.Equal("Settings", window.Title);
        Assert.NotNull(Find<Image>(window, "LogoPreview").Source); // the sample logo, decoded small
        Assert.Equal(Visibility.Collapsed, Find<Border>(window, "ElsewhereBar").Visibility);

        h.Vm.Canvas = CanvasAspect.Ratio4x3; // the radio buttons and the warning follow
        Dispatching.Until(() => window.Title == "Settings ●");
        Assert.True(Find<Button>(window, "SaveButton").IsEnabled);
        h.Vm.Canvas = CanvasAspect.Ratio16x10;

        var tabs = Find<TabControl>(window, "Tabs");
        tabs.SelectedIndex = 1; // Variables (VAR-009)
        Dispatching.Until(() => TryFind<ListBox>(window, "VariableList") is { Items.Count: 3 });
        h.Vm.SelectedVariable = "preacher";
        Dispatching.Until(() => Find<TextBox>(window, "ChoicesBox").Text.StartsWith("Pastor Sam", StringComparison.Ordinal));
        tabs.SelectedIndex = 2; // Timers (TMR-001, C5.1c decision 3)
        Dispatching.Until(() => TryFind<ItemsControl>(window, "TimerList") is { Items.Count: 2 });
        h.Prompts.TimerNames.Enqueue("Thirty");
        h.Vm.Timers.Add();
        Dispatching.Until(() => TryFind<ItemsControl>(window, "TimerList") is { Items.Count: 3 });
        h.Vm.Timers.Remove("Thirty");
        tabs.SelectedIndex = 3;
        Dispatching.Until(() => ((TabItem)tabs.SelectedItem).IsSelected);

        window.Close();
        Assert.False(window.IsVisible);
    });

    [Theory]
    [InlineData(760.0)] // the opening width
    [InlineData(620.0)] // the narrowest it can be made
    public void CCLI_020_the_ccli_report_dates_and_export_button_show_in_full_at_the_opening_and_the_narrowest_width(double width) => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        using var h = new SettingsHarness();
        h.Vm.CcliReport.From = new DateTime(2026, 12, 28); // the widest dates: two-digit month and day
        h.Vm.CcliReport.To = new DateTime(2026, 12, 31);
        var window = new SettingsWindow(h.Vm) { Left = -20000, Top = -20000, ShowActivated = false, Width = width };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        var row = Find<FrameworkElement>(window, "CcliReportRow");
        LayoutChecks.EveryTextShowsInFull(row, 2);
        LayoutChecks.EveryButtonShowsInFull(row, 3); // the two calendar buttons and Export CSV…

        window.Close();
    });

    [Fact]
    public void PRJ_001_the_projectors_tab_shows_both_rows_in_full_at_the_narrowest_width() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        using var h = new SettingsHarness();
        var window = new SettingsWindow(h.Vm) { Left = -20000, Top = -20000, ShowActivated = false, Width = 620 };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        Find<TabControl>(window, "Tabs").SelectedItem = window.FindName("ProjectorsTab");
        Dispatching.Until(() => TryFind<ItemsControl>(window, "ProjectorList") is { Items.Count: 2, IsLoaded: true });
        LayoutChecks.EveryButtonShowsInFull(Find<ItemsControl>(window, "ProjectorList"), 2); // Test, twice

        window.Close();
    });

    [Fact]
    public void LIB_012_the_clean_up_unused_media_window_opens_scans_and_closes() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var scan = new MediaScan([new(LibraryRelativePath.Create("media/images/old.jpg"), 2048)], [], 3);
        var vm = new UnusedMediaViewModel(() => scan, @"C:\Library", new NoRecycleBin(), _ => { });
        var window = new UnusedMediaWindow(vm) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();

        Dispatching.Until(() => TryFind<ListView>(window, "MediaList") is { Items.Count: 1 });
        Assert.Equal("Clean up unused media", window.Title);
        Assert.Equal("images/old.jpg", vm.Rows[0].Name);

        window.Close();
        Assert.False(window.IsVisible);
    });

    private sealed class NoRecycleBin : IRecycleBin
    {
        public bool IsAvailableFor(string folder) => false;

        public string? Move(string fullPath) => throw new InvalidOperationException("Nothing is moved in this test.");
    }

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
