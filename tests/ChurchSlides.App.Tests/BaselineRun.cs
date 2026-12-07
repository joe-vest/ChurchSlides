using System.Diagnostics;
using System.Windows.Threading;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;
using Xunit.Abstractions;

namespace ChurchSlides.App.Tests;

/// <summary>Runs only when <c>CHURCHSLIDES_BASELINE</c> is set: its value is the minutes to present.</summary>
public sealed class BaselineFactAttribute : FactAttribute
{
    public BaselineFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("CHURCHSLIDES_BASELINE") is null)
            Skip = "Development-PC baseline: set CHURCHSLIDES_BASELINE to the minutes to present (C9.2 decision 5).";
    }
}

/// <summary>
/// C9.2 decision 5, the development-PC baseline: the real object graph and a real Output window of 1440×900 (the church
/// projector's size) at the top left of the main display, the sample Library's Sunday Service (about AS-01's size, with
/// the countdown Timer first) presented Live, one move every 4 s, back to the start at the end. Writes the presenting
/// summary (PLT-005, PLT-006, PLT-007, LIVE-031) to the test output. The working set is the test host's.
/// </summary>
public sealed class BaselineRun(ITestOutputHelper output) : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-baseline-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    [BaselineFact]
    public void PLT_005_PLT_006_development_PC_baseline_at_1440x900() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var minutes = double.Parse(Environment.GetEnvironmentVariable("CHURCHSLIDES_BASELINE")!, System.Globalization.CultureInfo.InvariantCulture);
        var library = Path.Combine(root, "Library");
        Assert.Empty(SampleLibrary.Write(new FolderLibrary(library)));
        var logFile = Path.Combine(root, "Local", "logs", "app.log");
        DisplayInfo[] displays =
        [
            new(@"\\.\MAIN", new PixelRect(0, 0, 1920, 1080), IsPrimary: true, RefreshHz: 60),
            new(@"\\.\PROJECTOR", new PixelRect(0, 0, 1440, 900), IsPrimary: false, RefreshHz: 60),
        ];

        var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), library, new SystemClock(), displays, new FileLog(logFile));
        var window = new OutputWindow(composition.OutputStage, composition.Placement);
        window.Show();
        var readout = new SystemReadout(composition.Frames);
        readout.Sampled += composition.ReportWorkingSet;
        var session = composition.Session!;

        session.StartPresenting(ServiceMode.Live, CommandOrigin.Operator);
        var clock = Stopwatch.StartNew();
        var moves = 0;
        while (clock.Elapsed < TimeSpan.FromMinutes(minutes))
        {
            Dispatching.For(4000);
            if (session.State.NextSlide is null)
                session.GoToItem(session.State.Service.Items[0].Id, CommandOrigin.Operator);
            else
                session.Next(CommandOrigin.Operator);
            moves++;
        }
        Dispatching.For(1000);
        session.StopPresenting(CommandOrigin.Operator);

        readout.Dispose();
        window.AllowClose = true;
        window.Close();
        composition.Dispose();
        var lines = File.ReadAllLines(logFile);
        output.WriteLine($"{moves} moves at {composition.Placement.Size.Width}x{composition.Placement.Size.Height}");
        foreach (var line in lines.Where(l => l.Contains(" Presenting ", StringComparison.Ordinal) || l.Contains("Output swap", StringComparison.Ordinal) || l.Contains("Timer redraw", StringComparison.Ordinal)))
            output.WriteLine(line);
        File.WriteAllLines(Path.Combine(Path.GetTempPath(), "churchslides-baseline.log"), lines);
        Assert.Contains(lines, l => l.Contains(" Presenting ", StringComparison.Ordinal));
    });
}
