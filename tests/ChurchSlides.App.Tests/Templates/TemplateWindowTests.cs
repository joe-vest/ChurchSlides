using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Templates;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Templates;

/// <summary>Smoke tests of the Templates window and the Template editor window (XAML, bindings, the preview) (C3.1b).</summary>
public sealed class TemplateWindowTests : IDisposable
{
    private static readonly DisplayInfo OneDisplay = new(@"\\.\DISPLAY1", new PixelRect(0, 0, 640, 400), IsPrimary: true, RefreshHz: 60);

    private readonly string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "churchslides-templatewindow-" + Guid.NewGuid().ToString("N"));

    public TemplateWindowTests() => Assert.Empty(SampleLibrary.Write(new FolderLibrary(System.IO.Path.Combine(root, "Library"))));

    public void Dispose()
    {
        for (var attempt = 0; attempt < 20 && Directory.Exists(root); attempt++)
        {
            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (IOException)
            {
                Thread.Sleep(50);
            }
        }
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    [Fact]
    public void TPL_002_the_templates_window_opens_lists_the_templates_and_closes() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        using var h = new TemplatesHarness();
        var window = new TemplatesWindow(h.ViewModel) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        Assert.Equal(4, Find<ListBox>(window).Items.Count);

        window.Close();
    });

    [Fact]
    public void TPL_001_the_editor_window_opens_draws_the_preview_and_box_outlines_and_closes_after_asking() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(System.IO.Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(System.IO.Path.Combine(root, "Local")), System.IO.Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var hymns = composition.Loaded.Templates.Single(t => t.Name == "Hymns").Id;
        var fake = new FakeTemplatePrompts();
        var vm = new TemplateEditorViewModel(composition.EditTemplate(hymns, out _)!, composition.Templates(_ => true), composition.Loaded, fake, composition.InstalledFonts);
        var window = new TemplateEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu)
        {
            Left = -20000,
            Top = -20000,
            ShowActivated = false,
        };
        window.Show();

        Dispatching.Until(() => window.FindName("Picture") is Image { Source: not null });
        var overlay = (Canvas)window.FindName("Overlay");
        Assert.Equal(2, overlay.Children.OfType<Rectangle>().Count(r => r.Fill == Brushes.Transparent)); // the outlines
        Assert.Equal(0, ((ListBox)window.FindName("BoxList")).SelectedIndex);

        // SLD-021c: the size buttons step the box default.
        var size = vm.FontSize;
        ((ButtonBase)window.FindName("LargerButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.True(vm.FontSize > size);
        vm.Undo();

        vm.X = 20;
        Assert.True(vm.IsDirty);
        fake.Close.Enqueue(CloseChoice.Cancel);
        window.Close();
        Assert.True(window.IsVisible); // cancelled
        fake.Close.Enqueue(CloseChoice.Discard);
        window.Close();
        Assert.False(window.IsVisible);
    });

    [Fact]
    public void TPL_001_the_header_is_one_row_with_the_background_and_undo_redo_save_and_no_title_text() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(System.IO.Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(System.IO.Path.Combine(root, "Local")), System.IO.Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var hymns = composition.Loaded.Templates.Single(t => t.Name == "Hymns").Id;
        var vm = new TemplateEditorViewModel(composition.EditTemplate(hymns, out _)!, composition.Templates(_ => true), composition.Loaded, new FakeTemplatePrompts(), composition.InstalledFonts);
        var window = new TemplateEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        window.UpdateLayout();

        Assert.DoesNotContain(LayoutChecks.Descendants<TextBlock>(window), t => t.Text == vm.Title); // the title bar has it
        double Middle(string content)
        {
            var button = LayoutChecks.Descendants<Button>(window).Single(b => b.Content as string == content);
            var bounds = button.TransformToAncestor(window).TransformBounds(new Rect(button.RenderSize));
            return (bounds.Top + bounds.Bottom) / 2;
        }
        var row = Middle("Choose image…");
        foreach (var content in new[] { "Undo", "Redo", "Save" })
            Assert.Equal(row, Middle(content), 1.0);

        window.Close();
    });

    [Fact]
    public void SLD_023_align_vertical_and_line_spacing_are_symbols_in_one_row_with_no_template_entry() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(System.IO.Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(System.IO.Path.Combine(root, "Local")), System.IO.Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var hymns = composition.Loaded.Templates.Single(t => t.Name == "Hymns").Id;
        var fake = new FakeTemplatePrompts();
        var vm = new TemplateEditorViewModel(composition.EditTemplate(hymns, out _)!, composition.Templates(_ => true), composition.Loaded, fake, composition.InstalledFonts);
        var window = new TemplateEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        vm.SelectedBoxIndex = vm.Boxes.ToList().FindIndex(b => !b.IsPicture);
        window.UpdateLayout();

        var drops = new[] { "HAlignDrop", "VAlignDrop", "SpacingDrop" }.Select(n => (SymbolDropDown)window.FindName(n)).ToList();
        Assert.Single(drops.Select(d => d.TransformToAncestor(window).Transform(new Point(0, 0)).Y).Distinct());
        Assert.DoesNotContain(LayoutChecks.Descendants<TextBlock>(window), t => t.Text is "Align" or "Vertical" or "Line spacing");

        var vertical = drops[1];
        Assert.Equal(BoxSettingChoices.IconOf(vm.VAlign), vertical.ShownIcon);
        vertical.IsChecked = true;
        var items = vertical.Menu.Items.OfType<MenuItem>().ToList();
        Assert.Equal(["Top", "Middle", "Bottom"], items.Select(i => (string)i.Tag));
        items[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(VerticalAlign.Top, vm.VAlign);
        Assert.Equal("Icon.AlignTop", vertical.ShownIcon);

        fake.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Fact]
    public void TPL_001_CCLI_004_the_box_commands_are_symbols_and_a_right_click_menu_and_delete_removes_the_selected_box() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(System.IO.Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(System.IO.Path.Combine(root, "Local")), System.IO.Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var hymns = composition.Loaded.Templates.Single(t => t.Name == "Hymns").Id;
        var fake = new FakeTemplatePrompts();
        var vm = new TemplateEditorViewModel(composition.EditTemplate(hymns, out _)!, composition.Templates(_ => true), composition.Loaded, fake, composition.InstalledFonts);
        var window = new TemplateEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        // C11.3 decisions 10, 11: Add box and Add picture… are symbols; Rename…, Remove and Copyright box are on the menu only.
        Assert.Equal("Add box", ((Button)window.FindName("AddBoxButton")).ToolTip);
        Assert.DoesNotContain(LayoutChecks.Descendants<Button>(window), b => b.Content is "Add box" or "Add picture…" or "Rename…" or "Remove");
        Assert.DoesNotContain(LayoutChecks.Descendants<CheckBox>(window), c => c.Content is "Copyright box");
        Assert.Equal(["Rename…", "Remove", "Copyright box"], window.BoxMenu.Items.OfType<MenuItem>().Select(i => (string)i.Header));
        var overlay = (Canvas)window.FindName("Overlay");
        Assert.Equal(8, overlay.Children.OfType<Rectangle>().Count(r => r.Tag is BoxHandle));

        var count = vm.Boxes.Count;
        ((Button)window.FindName("AddBoxButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Equal(count + 1, vm.Boxes.Count);
        var added = vm.SelectedBoxIndex;

        // The menu's Copyright box asks with the count, as the check box did (C11.2 decision 7).
        vm.SelectedBoxIndex = vm.Boxes.ToList().FindIndex(b => b.Name == "Body");
        var copyright = window.BoxMenu.Items.OfType<MenuItem>().Single(i => Equals(i.Tag, "Copyright"));
        fake.Confirms.Enqueue(false);
        copyright.IsChecked = true;
        copyright.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Contains("use the box \"Body\"", Assert.Single(fake.Confirmations), StringComparison.Ordinal);
        Assert.False(vm.IsCopyrightBox);

        // Decision 12: Delete removes the selected box (the new one, which no slide uses, goes at once).
        vm.SelectedBoxIndex = added;
        window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window)!, 0, Key.Delete) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        Assert.Equal(count, vm.Boxes.Count);

        fake.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Fact]
    public void SLD_033_a_template_picture_is_listed_outlined_and_drawn_in_the_preview() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(System.IO.Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(System.IO.Path.Combine(root, "Local")), System.IO.Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var hymns = composition.Loaded.Templates.Single(t => t.Name == "Hymns").Id;
        var fake = new FakeTemplatePrompts();
        var vm = new TemplateEditorViewModel(composition.EditTemplate(hymns, out _)!, composition.Templates(_ => true), composition.Loaded, fake, composition.InstalledFonts);
        var window = new TemplateEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.FindName("Picture") is Image { Source: not null });

        fake.Pictures.Enqueue(TestImages.Png(System.IO.Path.Combine(root, "Pictures", "logo-wide.png"), 400, 200));
        vm.AddPicture();

        var overlay = (Canvas)window.FindName("Overlay");
        Assert.Equal(3, overlay.Children.OfType<Rectangle>().Count(r => r.Fill == Brushes.Transparent)); // the outlines
        Assert.Equal(8, overlay.Children.OfType<Rectangle>().Count(r => r.Tag is BoxHandle)); // on the picture
        Assert.Equal(2, ((ListBox)window.FindName("BoxList")).SelectedIndex);
        Assert.True(((FrameworkElement)window.FindName("PictureFitBox")).IsVisible);
        Assert.False(((FrameworkElement)window.FindName("FontBox")).IsVisible);

        fake.Close.Enqueue(CloseChoice.Discard);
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
