using System.Windows.Threading;

namespace ChurchSlides.App;

/// <summary>
/// The UI thread's last guard (SAFE-006, ARCH 4.2, C9.1 decision 7): an exception no command caught is logged and marked
/// handled, so the app stays open and the Output keeps its frame, and <see cref="Caught"/> lets Home show a notice.
/// Attached to a <see cref="Dispatcher"/>, not the <c>Application</c>, so tests can use it.
/// </summary>
public sealed class ErrorGuard : IDisposable
{
    private readonly Dispatcher dispatcher;
    private readonly FileLog log;

    public ErrorGuard(Dispatcher dispatcher, FileLog log)
    {
        this.dispatcher = dispatcher;
        this.log = log;
        dispatcher.UnhandledException += OnUnhandled;
    }

    /// <summary>An exception was caught and logged. Raised on the UI thread.</summary>
    public event Action? Caught;

    public void Dispose() => dispatcher.UnhandledException -= OnUnhandled;

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true; // never close the app or blank the Output
        log.Error("Unhandled exception", e.Exception);
        try
        {
            Caught?.Invoke();
        }
        catch (Exception notice)
        {
            log.Error("Error notice failed", notice);
        }
    }
}
