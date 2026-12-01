using System.Windows;

namespace ChurchSlides.App.Catalog;

/// <summary>The Categories dialog (C2.4 decision 8).</summary>
public partial class CategoriesWindow : Window
{
    public CategoriesWindow(CategoriesViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }
}
