using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChurchSlides.App.Templates;

/// <summary>The Templates window (C3.1 decision 2): one at a time, usable while presenting. Double-click or Enter edits.</summary>
public partial class TemplatesWindow : Window
{
    public TemplatesWindow(TemplatesViewModel vm)
    {
        InitializeComponent();
        ViewModel = vm;
        DataContext = vm;
    }

    public TemplatesViewModel ViewModel { get; }

    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(List, source) is ListBoxItem)
            ViewModel.EditCommand.Execute(null);
    }

    private void OnListKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || !ViewModel.EditCommand.CanExecute(null)) return;
        e.Handled = true;
        ViewModel.EditCommand.Execute(null);
    }
}
