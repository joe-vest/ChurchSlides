using System.ComponentModel;
using System.Windows;
using ChurchSlides.Rendering;

namespace ChurchSlides.App;

/// <summary>
/// The operator window (C2.2 decision 7). Thin: behavior is in <see cref="OperatorViewModel"/>. Hosts the two Preview
/// stages (LIVE-003) and keeps the current item in view.
/// </summary>
public partial class MainWindow : Window
{
    private readonly OperatorViewModel vm;

    public MainWindow(OperatorViewModel vm, SystemReadout readout, OutputStage currentPreview, OutputStage nextPreview)
    {
        InitializeComponent();
        this.vm = vm;
        DataContext = vm;
        Readout.DataContext = readout;
        CurrentHost.Content = currentPreview;
        NextHost.Content = nextPreview;
        vm.PropertyChanged += OnChanged;
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OperatorViewModel.Position) && vm.Items.FirstOrDefault(i => i.IsCurrent) is { } current)
            ItemList.ScrollIntoView(current);
    }
}
