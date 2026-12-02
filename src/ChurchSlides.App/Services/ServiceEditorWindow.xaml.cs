using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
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
            CommitTyping();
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

    /// <summary>Edit slides… chose what to open (decisions 10, 11); the editors list opens it.</summary>
    public event Action<SlideEditOpening>? SlideEditRequested;

    /// <summary>For the editors list: whether this window edits the Service.</summary>
    public bool Edits(Id<Service> id) => vm.ServiceId == id;

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        CommitTyping();
        if (!vm.ConfirmClose())
            e.Cancel = true;
    }

    /// <summary>Takes a name or Variable value still being typed (one undo step), then runs the action.</summary>
    private void Do(Action action)
    {
        CommitTyping();
        action();
    }

    private void CommitTyping()
    {
        BindingOperations.GetBindingExpression(NameBox, TextBox.TextProperty)?.UpdateSource();
        CommitValue(Keyboard.FocusedElement as DependencyObject);
    }

    /// <summary>The Variable value box holding the focus, if any, commits now (C3.2 decision 6). An editable drop-down's own text box has the focus.</summary>
    private static void CommitValue(DependencyObject? focused)
    {
        for (var e = focused; e is not null; e = VisualTreeHelper.GetParent(e))
        {
            if (e is FrameworkElement { DataContext: not ServiceVariableRow }) return;
            var expression = e switch
            {
                ComboBox combo => BindingOperations.GetBindingExpression(combo, ComboBox.TextProperty),
                TextBox box => BindingOperations.GetBindingExpression(box, TextBox.TextProperty),
                _ => null,
            };
            if (expression is not null)
            {
                expression.UpdateSource();
                return;
            }
        }
    }

    /// <summary>Enter in a one-line box or a closed drop-down commits and moves on, as Tab does (decision 6).</summary>
    private void OnValueKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None || sender is ComboBox { IsDropDownOpen: true }) return;
        e.Handled = true;
        (Keyboard.FocusedElement as UIElement)?.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
    }

    private void OnRemoveVariable(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ServiceVariableRow row }) Do(() => vm.RemoveVariable(row.Name));
    }

    private void OnAddTimer(object sender, RoutedEventArgs e) => Do(vm.Timers.Add);

    private void OnDefineTimer(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ServiceTimerRow row }) Do(() => vm.Timers.Define(row.Name));
    }

    private void OnRemoveTimer(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ServiceTimerRow row }) Do(() => vm.Timers.Remove(row.Name));
    }

    /// <summary>Enter in a Timer's time field commits it, as leaving the field does.</summary>
    private void OnTimerFieldKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox box) return;
        BindingOperations.GetBindingExpression(box, TextBox.TextProperty)?.UpdateSource();
        e.Handled = true;
    }

    /// <summary>Opening the Variables tab puts the caret in the first not-filled value (decision 9).</summary>
    private void OnTabChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.OriginalSource != Tabs || !VariablesTab.IsSelected) return;
        Dispatcher.BeginInvoke(FocusFirstUnfilled, DispatcherPriority.Loaded);
    }

    private void FocusFirstUnfilled()
    {
        if (vm.FirstUnfilledIndex is var index and >= 0 &&
            VariableList.ItemContainerGenerator.ContainerFromIndex(index) is ContentPresenter row &&
            new[] { "ChoiceBox", "LineBox", "LongBox" }.Select(name => row.ContentTemplate.FindName(name, row)).OfType<Control>()
                .FirstOrDefault(c => c.IsVisible) is { } box)
        {
            box.Focus();
        }
    }

    private void OnNameKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        CommitTyping();
    }

    private void OnUndo(object sender, RoutedEventArgs e) => Do(vm.Undo);

    private void OnRedo(object sender, RoutedEventArgs e) => Do(vm.Redo);

    private void OnSave(object sender, RoutedEventArgs e) => Do(() => vm.Save());

    private void OnAdd(object sender, RoutedEventArgs e) => Do(vm.AddSelectedShow);

    private void OnRemove(object sender, RoutedEventArgs e) => Do(vm.RemoveItem);

    private void OnMoveUp(object sender, RoutedEventArgs e) => Do(vm.MoveItemUp);

    private void OnMoveDown(object sender, RoutedEventArgs e) => Do(vm.MoveItemDown);

    private void OnReset(object sender, RoutedEventArgs e) => Do(vm.ResetToCatalog);

    private void OnAddBlank(object sender, RoutedEventArgs e) => Do(vm.AddBlankSlide);

    private void OnAddPlaceholder(object sender, RoutedEventArgs e) => Do(vm.AddPlaceholder);

    private void OnEditPlaceholder(object sender, RoutedEventArgs e) => Do(vm.EditPlaceholder);

    private void OnClear(object sender, RoutedEventArgs e) => Do(vm.ClearToPlaceholder);

    private void OnSaveAsTemplate(object sender, RoutedEventArgs e) => Do(vm.SaveAsServiceTemplate);

    /// <summary>Clicking a Placeholder puts the caret in the search box, ready to type (SVC-031). Arrow keys keep the list focus.</summary>
    private void OnItemClicked(object sender, MouseButtonEventArgs e)
    {
        if (ListReorder.RowAt(ItemList, e.OriginalSource) is null) return;
        Dispatcher.BeginInvoke(() =>
        {
            if (vm.IsFilling) SearchView.FocusBox();
        }, DispatcherPriority.Input);
    }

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
        var isPlaceholder = vm.SelectedItem is PlaceholderItem;
        EditPlaceholderItem.Visibility = isPlaceholder ? Visibility.Visible : Visibility.Collapsed;
        ClearItem.Visibility = vm.IsFilled ? Visibility.Visible : Visibility.Collapsed;
        ClearItem.IsEnabled = vm.CanClear;
        ClearItem.ToolTip = vm.ClearToolTip ?? "Gives the slot back as an empty Placeholder";
        EditSlidesItem.Visibility = isPlaceholder ? Visibility.Collapsed : Visibility.Visible;
        EditSlidesItem.IsEnabled = vm.CanEditSlides;
        ResetItem.IsEnabled = vm.CanReset; // SVC-028: references only
        RevertItem.Visibility = vm.IsCopy ? Visibility.Visible : Visibility.Collapsed; // SVC-024: Show Copies only
        RevertItem.IsEnabled = vm.CanRevert;
        RevertItem.ToolTip = vm.RevertToolTip ?? "Your changes for this Service will be lost";
        RemoveItem.IsEnabled = vm.CanRemove;
        RemoveItem.ToolTip = vm.CanRemove ? null : ServiceEditorViewModel.CopyOpenReason;
    }

    private void OnEditSlides(object sender, RoutedEventArgs e) => EditSlides(0);

    private void OnRevert(object sender, RoutedEventArgs e) => Do(vm.RevertToCatalog);

    private void OnEditSlide(object sender, RoutedEventArgs e) => EditSlides(Math.Max(0, menuSlide));

    /// <summary>Double-click a slide: Edit slides… at that slide (decision 10).</summary>
    private void OnSlideDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ListReorder.RowAt(SlideList, e.OriginalSource) is not { } row) return;
        e.Handled = true;
        EditSlides(SlideList.ItemContainerGenerator.IndexFromContainer(row));
    }

    /// <summary>Edit slides… at a slide, for the operator window's Edit… (LIVE-042).</summary>
    public void EditSlidesAt(int slideIndex) => EditSlides(slideIndex);

    private void EditSlides(int slideIndex)
    {
        CommitTyping();
        if (vm.EditSlides(slideIndex) is { } opening) SlideEditRequested?.Invoke(opening);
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
