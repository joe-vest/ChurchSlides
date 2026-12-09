using System.Windows;

namespace ChurchSlides.App.Settings;

/// <summary>
/// Clean up unused media (LIB-012, C10.6 decision 5): a small window owned by Settings, not modal, so the operator
/// window keeps working. Thin: behavior is in <see cref="UnusedMediaViewModel"/>. Scans when it opens.
/// </summary>
public partial class UnusedMediaWindow : Window
{
    public UnusedMediaWindow(UnusedMediaViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        Loaded += async (_, _) => await vm.ScanAsync();
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
