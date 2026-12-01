using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChurchSlides.App.Services;

/// <summary>The Services window (C2.5 decision 3): one at a time, usable while presenting. Double-click or Enter edits.</summary>
public partial class ServicesWindow : Window
{
    private readonly ServicesViewModel vm;

    public ServicesWindow(ServicesViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        DataContext = vm;
        Loaded += (_, _) =>
        {
            if (List.ItemContainerGenerator.ContainerFromItem(vm.Selected) is ListBoxItem row) row.Focus();
            else List.Focus();
        };
    }

    public ServicesViewModel ViewModel => vm;

    private void OnListKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        vm.EditCommand.Execute(null);
    }

    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(List, source) is ListBoxItem)
            vm.EditCommand.Execute(null);
    }
}
