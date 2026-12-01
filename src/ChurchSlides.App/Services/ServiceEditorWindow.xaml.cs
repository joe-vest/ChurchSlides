using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Services;

/// <summary>
/// The Service editor window (C2.5 decisions 6-9, sketch in docs/plans/C2.5.md). Thin: behavior is in
/// <see cref="ServiceEditorViewModel"/>. Right-click menus, Delete and Ctrl+Up/Down in the item list, drag and drop
/// with an insertion line, autosave on a timer and on losing focus, and the close prompt (SAFE-001).
/// </summary>
public partial class ServiceEditorWindow : Window
{
    /// <summary>The drag and drop format of an item being moved in the list: its index.</summary>
    private const string ItemFormat = "ChurchSlides.ServiceItemIndex";

    private readonly ServiceEditorViewModel vm;
    private readonly DispatcherTimer autosave;
    private int menuSlide = -1;

    public ServiceEditorWindow(ServiceEditorViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        DataContext = vm;

        _ = new ListReorder(ItemList, DropLayer, DropLine, ItemFormat, (from, gap) => vm.DropItem(from, gap));
        SearchView.Chosen += vm.AddSelectedShow;
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Undo, (_, _) => Do(vm.Undo)));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Redo, (_, _) => Do(vm.Redo)));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Save, (_, _) => Do(() => vm.Save())));

        autosave = new DispatcherTimer(TimeSpan.FromSeconds(5), DispatcherPriority.Background, (_, _) => vm.Tick(), Dispatcher);
        autosave.Start();
        Deactivated += (_, _) =>
        {
            CommitName();
            vm.Deactivated();
        };
        Loaded += (_, _) => SearchView.FocusBox();
        Closing += OnClosing;
        Closed += (_, _) =>
        {
            autosave.Stop();
            SearchView.Chosen -= vm.AddSelectedShow;
        };
    }

    public ServiceEditorViewModel ViewModel => vm;

    /// <summary>For the editors list: whether this window edits the Service.</summary>
    public bool Edits(Id<Service> id) => vm.ServiceId == id;

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        CommitName();
        if (!vm.ConfirmClose())
            e.Cancel = true;
    }

    /// <summary>Takes a name still being typed (one undo step), then runs the action.</summary>
    private void Do(Action action)
    {
        CommitName();
        action();
    }

    private void CommitName() => BindingOperations.GetBindingExpression(NameBox, TextBox.TextProperty)?.UpdateSource();

    private void OnNameKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        CommitName();
    }

    private void OnUndo(object sender, RoutedEventArgs e) => Do(vm.Undo);

    private void OnRedo(object sender, RoutedEventArgs e) => Do(vm.Redo);

    private void OnSave(object sender, RoutedEventArgs e) => Do(() => vm.Save());

    private void OnAdd(object sender, RoutedEventArgs e) => Do(vm.AddSelectedShow);

    private void OnRemove(object sender, RoutedEventArgs e) => Do(vm.RemoveItem);

    private void OnMoveUp(object sender, RoutedEventArgs e) => Do(vm.MoveItemUp);

    private void OnMoveDown(object sender, RoutedEventArgs e) => Do(vm.MoveItemDown);

    private void OnReset(object sender, RoutedEventArgs e) => Do(vm.ResetToCatalog);

    /// <summary>Delete removes; Ctrl+Up/Down moves, and the list keeps the focus so the keys can repeat (decision 7).</summary>
    private void OnItemListKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            Do(vm.RemoveItem);
        }
        else if (e.Key is Key.Up or Key.Down && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            Do(e.Key == Key.Up ? vm.MoveItemUp : vm.MoveItemDown);
        }
        else
        {
            return;
        }
        ItemList.UpdateLayout();
        (ItemList.ItemContainerGenerator.ContainerFromIndex(vm.ItemIndex) as ListBoxItem)?.Focus();
    }

    /// <summary>A right-click selects the item under the pointer, so the menu acts on it.</summary>
    private void OnItemRightClick(object sender, MouseButtonEventArgs e)
    {
        if (ListReorder.RowAt(ItemList, e.OriginalSource) is { } row) vm.ItemIndex = ItemList.ItemContainerGenerator.IndexFromContainer(row);
    }

    private void OnItemMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (!vm.HasSelection)
        {
            e.Handled = true;
            return;
        }
        ResetItem.IsEnabled = vm.CanReset; // SVC-028: references only
    }

    private void OnSlideRightClick(object sender, MouseButtonEventArgs e) =>
        menuSlide = ListReorder.RowAt(SlideList, e.OriginalSource) is { } row ? SlideList.ItemContainerGenerator.IndexFromContainer(row) : -1;

    /// <summary>Skip or Include, whichever applies; disabled with the reason for a song with audio cues (SVC-025).</summary>
    private void OnSlideMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (menuSlide < 0 || menuSlide >= vm.Slides.Count)
        {
            e.Handled = true;
            return;
        }
        SkipItem.Header = vm.Slides[menuSlide].IsSkipped ? "Include" : "Skip";
        SkipItem.IsEnabled = vm.CanSkip;
        SkipItem.ToolTip = vm.SkipToolTip ?? "Only in this Service; the Catalog is unchanged";
    }

    private void OnSkip(object sender, RoutedEventArgs e)
    {
        if (menuSlide >= 0 && menuSlide < vm.Slides.Count) Do(() => vm.SetSkipped(menuSlide, !vm.Slides[menuSlide].IsSkipped));
    }
}
