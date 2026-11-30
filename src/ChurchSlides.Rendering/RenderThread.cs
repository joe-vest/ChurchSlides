using System.Windows.Threading;

namespace ChurchSlides.Rendering;

/// <summary>
/// One STA thread with its own dispatcher (ARCH 4.1), so slides render to bitmaps off the UI
/// thread and hotkeys and Cues aren't delayed. Below-normal priority: on a 2-core CPU it must not
/// compete with the UI thread, which ticks the crossfade.
/// </summary>
public sealed class RenderThread : IDisposable
{
    private readonly Dispatcher dispatcher;

    public RenderThread()
    {
        var ready = new TaskCompletionSource<Dispatcher>();
        var thread = new Thread(() =>
        {
            ready.SetResult(Dispatcher.CurrentDispatcher);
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
