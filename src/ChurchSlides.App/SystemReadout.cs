using System.Diagnostics;
using System.Globalization;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Rendering;

namespace ChurchSlides.App;

/// <summary>
/// The status bar readout, once a second: working set (PLT-005), CPU and the last fade's dropped frames (C2.2
/// decision 9). Kept for every later gate. Use on the UI thread.
/// </summary>
public sealed class SystemReadout : ObservableObject, IDisposable
{
    private readonly FrameCounter frames;
    private readonly DispatcherTimer timer;
    private readonly Stopwatch wall = Stopwatch.StartNew();
    private readonly Process process = Process.GetCurrentProcess();
    private TimeSpan lastCpu;
    private TimeSpan lastWall;
    private string text = "";

    public SystemReadout(FrameCounter frames)
    {
        this.frames = frames;
        lastCpu = process.TotalProcessorTime;
        timer = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) => Tick(), Dispatcher.CurrentDispatcher);
        timer.Start();
        Tick();
    }

    /// <summary>Each second's working set in bytes, for the presenting summary (C9.2 decision 1).</summary>
    public event Action<long>? Sampled;

    public string Text
    {
        get => text;
        private set => SetProperty(ref text, value);
    }

    public static string Format(long workingSetBytes, double cpuPercent, FadeFrames? fade)
    {
        var last = fade is { } f
            ? string.Create(CultureInfo.InvariantCulture, $"{f.Dropped} of {f.Frames + f.Dropped} frames dropped (longest {f.LongestMs:F0} ms)")
            : "none yet";
        return string.Create(CultureInfo.InvariantCulture, $"Working set {workingSetBytes >> 20} MB · CPU {cpuPercent:F0}% · Last fade: {last}");
    }

    public void Dispose()
    {
        timer.Stop();
        process.Dispose();
    }

    private void Tick()
    {
        process.Refresh();
        var cpu = process.TotalProcessorTime;
        var now = wall.Elapsed;
        var elapsed = (now - lastWall).TotalMilliseconds;
        var percent = elapsed > 0 ? (cpu - lastCpu).TotalMilliseconds / elapsed / Environment.ProcessorCount * 100 : 0;
        (lastCpu, lastWall) = (cpu, now);
        Text = Format(process.WorkingSet64, percent, frames.LastFade);
        Sampled?.Invoke(process.WorkingSet64);
    }
}
