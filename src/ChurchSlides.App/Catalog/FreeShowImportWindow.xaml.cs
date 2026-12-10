using System.Windows;
using System.Windows.Input;

namespace ChurchSlides.App.Catalog;

/// <summary>
/// Import from FreeShow (C10.8 decision 11): modal over the Catalog, open for one batch after another. It can't close
/// while reading or importing (an import isn't cancelled midway, decision 10). Space ticks the selected row.
/// </summary>
public partial class FreeShowImportWindow : Window
{
    public FreeShowImportWindow(FreeShowImportViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        Loaded += (_, _) => ChooseButton.Focus();
        Closing += (_, e) => e.Cancel = vm.IsBusy;
        ShowList.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Space || ShowList.SelectedItem is not FreeShowImportRow row) return;
            row.IsTicked = !row.IsTicked;
            e.Handled = true;
        };
    }
}
