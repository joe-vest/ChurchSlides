using System.Windows;
using System.Windows.Input;

namespace ChurchSlides.App.Editing;

/// <summary>The Insert Scripture dialog (C7.3 decision 7): closes with true only when Insert made the slides.</summary>
public partial class InsertScriptureWindow : Window
{
    private readonly InsertScriptureViewModel vm;

    public InsertScriptureWindow(InsertScriptureViewModel vm)
    {
        InitializeComponent();
        DataContext = this.vm = vm;
        Loaded += (_, _) => Keyboard.Focus(ReferenceBox);
    }

    private void OnInsert(object sender, RoutedEventArgs e)
    {
        if (vm.Insert()) DialogResult = true;
        else Keyboard.Focus(ReferenceBox);
    }
}
