using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace ChurchSlides.App.Settings;

/// <summary>
/// The Settings window (C2.6 decision 2): one at a time, not modal, so the operator window keeps working. Thin:
/// behavior is in <see cref="SettingsViewModel"/>. Closing with changes asks Save / Discard / Cancel.
/// </summary>
public partial class SettingsWindow : Window
{
    private const int PreviewWidth = 96;

    private readonly SettingsViewModel vm;

    public SettingsWindow(SettingsViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        DataContext = vm;
        vm.PropertyChanged += OnChanged;
        Closing += OnClosing;
        Closed += (_, _) => vm.PropertyChanged -= OnChanged;
        ShowPreview();
    }

    public SettingsViewModel ViewModel => vm;

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        // The choices are taken when their box loses focus (cleaned as they are set), so typing isn't disturbed.
        ChoicesBox.GetBindingExpression(System.Windows.Controls.TextBox.TextProperty)?.UpdateSource();
        if (!vm.ConfirmClose()) e.Cancel = true;
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.LogoPreviewFile)) ShowPreview();
    }

    /// <summary>A small decoded copy (CLAUDE.md rule 6), read at once so the file isn't held open. A bad file shows nothing.</summary>
    private void ShowPreview()
    {
        LogoPreview.Source = null;
        if (vm.LogoPreviewFile is not { } file || !File.Exists(file)) return;
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(file);
            image.DecodePixelWidth = PreviewWidth;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            image.EndInit();
            image.Freeze();
            LogoPreview.Source = image;
        }
        catch (Exception e) when (e is IOException or NotSupportedException or UriFormatException or ArgumentException or InvalidOperationException)
        {
            // cosmetic: the file name is still shown
        }
    }
}

/// <summary>Radio buttons on an enum: checked when the value equals the parameter; checking one sets the parameter.</summary>
public sealed class EqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Equals(value, parameter);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? parameter : Binding.DoNothing;
}
