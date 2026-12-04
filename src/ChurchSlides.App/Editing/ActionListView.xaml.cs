using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The Actions tab (C5.2 decision 10), shared by the Show editor and the Service editor. Thin: each button calls its
/// row's view-model. A typed wait is committed first, so it lands on its own Action before the rows change.
/// </summary>
public partial class ActionListView : UserControl
{
    public ActionListView() => InitializeComponent();

    private static T Row<T>(object sender) => (T)((FrameworkElement)sender).DataContext;

    private void OnAddAction(object sender, RoutedEventArgs e) => Do(() => ((ActionListViewModel)((FrameworkElement)sender).DataContext).Add());

    private void OnActionUp(object sender, RoutedEventArgs e) => Do(Row<ActionRowViewModel>(sender).MoveUp);

    private void OnActionDown(object sender, RoutedEventArgs e) => Do(Row<ActionRowViewModel>(sender).MoveDown);

    private void OnRemoveAction(object sender, RoutedEventArgs e) => Do(Row<ActionRowViewModel>(sender).Remove);

    private void OnAddCommand(object sender, RoutedEventArgs e) => Do(Row<ActionRowViewModel>(sender).AddCommand);

    private void OnCommandUp(object sender, RoutedEventArgs e) => Do(Row<CommandRowViewModel>(sender).MoveUp);

    private void OnCommandDown(object sender, RoutedEventArgs e) => Do(Row<CommandRowViewModel>(sender).MoveDown);

    private void OnRemoveCommand(object sender, RoutedEventArgs e) => Do(Row<CommandRowViewModel>(sender).Remove);

    /// <summary>Enter commits the wait; leaving the field commits too.</summary>
    private void OnDelayKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox box) return;
        e.Handled = true;
        Commit(box);
    }

    /// <summary>The buttons don't take the focus, so a wait still being typed is committed by hand first.</summary>
    private void Do(Action action)
    {
        if (Keyboard.FocusedElement is TextBox box && IsAncestorOf(box)) Commit(box);
        action();
    }

    private static void Commit(TextBox box) => BindingOperations.GetBindingExpression(box, TextBox.TextProperty)?.UpdateSource();
}
