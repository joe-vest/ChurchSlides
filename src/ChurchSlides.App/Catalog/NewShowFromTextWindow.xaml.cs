using System.Windows;

namespace ChurchSlides.App.Catalog;

/// <summary>New Show from text (C10.7 decision 9): modal over the Catalog; closes once Create has made the Show.</summary>
public partial class NewShowFromTextWindow : Window
{
    public NewShowFromTextWindow(NewShowFromTextViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        vm.Created += Close;
        Closed += (_, _) => vm.Created -= Close;
        Loaded += (_, _) => WordsBox.Focus();
    }
}
