using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using QRCoder;

namespace ChurchSlides.App;

/// <summary>
/// Phone Remote (C8.1 decision 9): the QR code and the address as text, opened from Home's 📱 Remote button. It can
/// stay open beside Home. The address is chosen when the window opens, and the window closes when the remote stops.
/// </summary>
public sealed class PhoneRemoteWindow : Window
{
    public const string NoNetworkText = "No network found.";
    public const string ScanText = "Scan with each phone once.";

    private readonly IRemoteSwitch remote;

    public PhoneRemoteWindow(IRemoteSwitch remote)
    {
        this.remote = remote;
        Title = "Phone Remote";
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        FontSize = 14;

        var panel = new StackPanel { Margin = new Thickness(20) };
        if (remote.PhoneUrl is { } url)
        {
            panel.Children.Add(new Image { Source = QrCode(url), Width = 300, Height = 300 });
            panel.Children.Add(new TextBlock { Text = ScanText, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 4) });
            panel.Children.Add(new TextBox
            {
                Text = url,
                IsReadOnly = true,
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Foreground = new SolidColorBrush(Color.FromRgb(0x5F, 0x63, 0x68)),
                HorizontalAlignment = HorizontalAlignment.Center,
                MaxWidth = 300,
                TextWrapping = TextWrapping.Wrap,
            });
        }
        else
        {
            panel.Children.Add(new TextBlock { Text = NoNetworkText, Margin = new Thickness(0, 0, 0, 4) });
        }

        Content = panel;
        remote.StatusChanged += OnStatus;
        Closed += (_, _) => remote.StatusChanged -= OnStatus;
    }

    private void OnStatus()
    {
        if (remote.Status.State != RemoteRunState.Running)
            Close();
    }

    private static BitmapImage QrCode(string url)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data).GetGraphic(8);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = new MemoryStream(png);
        image.EndInit();
        image.Freeze();
        return image;
    }
}
