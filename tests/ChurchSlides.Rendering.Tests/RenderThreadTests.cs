using System.Windows.Threading;

namespace ChurchSlides.Rendering.Tests;

/// <summary>The render thread's guard (SAFE-006, C9.1 decision 7).</summary>
public sealed class RenderThreadTests
{
    [Fact]
    public async Task SAFE_006_an_exception_on_the_render_thread_is_logged_and_it_keeps_rendering()
    {
        var failures = new List<Exception>();
        using var logged = new ManualResetEventSlim();
        using var thread = new RenderThread(e =>
        {
            lock (failures) failures.Add(e);
            logged.Set();
        });

        // Work queued on the thread's dispatcher outside InvokeAsync (as WPF itself does): unguarded, it ends the process.
        await thread.InvokeAsync(() => Dispatcher.CurrentDispatcher.BeginInvoke(() => throw new InvalidOperationException("render fault")));

        Assert.True(logged.Wait(5000));
        lock (failures)
            Assert.IsType<InvalidOperationException>(Assert.Single(failures));
        Assert.False(thread.HasStopped);
        Assert.Equal(42, await thread.InvokeAsync(() => 42));
    }
}
