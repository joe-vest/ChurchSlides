using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using ChurchSlides.Rendering;

namespace ChurchSlides.App;

/// <summary>
/// The Output (LIVE-001, LIVE-002): borderless and topmost at the display's exact pixels, or a resizable window on the
/// primary display. It hosts the <see cref="OutputStage"/>, is shown only while presenting (F20), and can't be closed by
/// itself (Alt+F4 does nothing; decision 10): it closes with the app. Not owned by any other window (ARCH 4.2).
/// </summary>
public sealed class OutputWindow : Window
{
    private OutputPlacement placement;
    private IntPtr handle;

    public OutputWindow(OutputStage stage, OutputPlacement placement)
    {
        this.placement = placement;
        Title = "ChurchSlides Output";
        Background = Brushes.Black;
        Content = stage;
        ShowActivated = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Apply();

        SourceInitialized += (_, _) =>
        {
            handle = new WindowInteropHelper(this).Handle;
            PlaceExactly();
        };
        Loaded += (_, _) => PlaceExactly();
    }

    /// <summary>Set when the app exits, so the window may close.</summary>
    public bool AllowClose { get; set; }

    /// <summary>Moves the window after a display change (ARCH 7.5).</summary>
    public void Place(OutputPlacement newPlacement)
    {
        placement = newPlacement;
        Apply();
        PlaceExactly();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = !AllowClose;
        base.OnClosing(e);
    }

    private void Apply()
    {
        var full = placement.FullScreen;
        WindowStyle = full ? WindowStyle.None : WindowStyle.SingleBorderWindow;
        ResizeMode = full ? ResizeMode.NoResize : ResizeMode.CanResize;
        Topmost = full;
        ShowInTaskbar = !full;
        Cursor = full ? Cursors.None : null;

        // A first guess in DIPs (pixels at 100%), so the window doesn't appear elsewhere first; SetWindowPos makes it exact.
        var b = placement.Bounds;
        Left = b.X;
        Top = b.Y;
        Width = b.Width;
        Height = b.Height;
    }

    private void PlaceExactly()
    {
        if (handle == IntPtr.Zero)
            return;
        var b = placement.Bounds;
        Native.SetWindowPos(handle, placement.FullScreen ? Native.HWND_TOPMOST : Native.HWND_NOTOPMOST,
            b.X, b.Y, b.Width, b.Height, Native.SWP_NOACTIVATE | Native.SWP_FRAMECHANGED);
    }
}
