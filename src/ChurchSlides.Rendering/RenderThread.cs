using System.Windows.Threading;

namespace ChurchSlides.Rendering;

/// <summary>
/// One STA thread with its own dispatcher (ARCH 4.1), so slides render to bitmaps off the UI
/// thread and hotkeys and Cues aren't delayed. Below-normal priority: on a 2-core CPU it must not
/// compete with the UI thread, which ticks the crossfade. An exception escaping work on its dispatcher is reported and
/// marked handled, so it keeps rendering (SAFE-006, C9.1 decision 7); work given through <see cref="InvokeAsync{T}"/>
/// fails its own task instead.
/// </summary>
public sealed class RenderThread : IDisposable
{
    private readonly Dispatcher dispatcher;

    /// <param name="failed">Called on the render thread with an exception nothing else caught.</param>
    public RenderThread(Action<Exception>? failed = null)
    {
        var ready = new TaskCompletionSource<Dispatcher>();
        var thread = new Thread(() =>
        {
            var current = Dispatcher.CurrentDispatcher;
            current.UnhandledException += (_, e) =>
            {
                e.Handled = true; // on this thread an unhandled exception would end the process
                try
                {
                    failed?.Invoke(e.Exception);
                }
                catch (Exception)
                {
                    // Nowhere left to report it.
                }
            };
            ready.SetResult(current);
            Dispatcher.Run();
        })
        {
            Name = "Render",
            IsBackground = true,
            Priority = ThreadPriority.BelowNormal,
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        dispatcher = ready.Task.Result;
    }

    public Task<T> InvokeAsync<T>(Func<T> work) => dispatcher.InvokeAsync(work).Task;

    /// <summary>True once <see cref="Dispose"/> has stopped the thread's dispatcher.</summary>
    public bool HasStopped => dispatcher.HasShutdownFinished;

    public void Dispose() => dispatcher.InvokeShutdown();
}
