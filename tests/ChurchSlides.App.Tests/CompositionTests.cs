using System.Windows.Threading;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests;

/// <summary>
/// Smoke test of the hand-wired app (C2.2 decision 3): the real object graph against a temp sample Library, a fake
/// clock and one fake display. Catches wiring and disposal mistakes the unit tests don't.
/// </summary>
public sealed class CompositionTests : IDisposable
{
    private static readonly DisplayInfo OneDisplay = new(@"\\.\DISPLAY1", new PixelRect(0, 0, 640, 400), IsPrimary: true, RefreshHz: 60);

    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-app-" + Guid.NewGuid().ToString("N"));
    private string LibraryFolder => Path.Combine(root, "Library");
    private string LocalFolder => Path.Combine(root, "Local");

    public CompositionTests() => Assert.Empty(SampleLibrary.Write(new FolderLibrary(LibraryFolder)));

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    private static void OnUiThread(Action test) => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        test();
    });

    private Composition Build(FakeClock clock) =>
        new(new LocalDataPaths(LocalFolder), LibraryFolder, clock, [OneDisplay], new FileLog(Path.Combine(LocalFolder, "logs", "app.log")));

    private Dictionary<string, DateTime> LibraryFiles() =>
        Directory.GetFiles(LibraryFolder, "*", SearchOption.AllDirectories).ToDictionary(f => f, File.GetLastWriteTimeUtc);

    [Fact]
    public void LIVE_009_presents_the_sample_service_end_to_end_and_shuts_down_cleanly() => OnUiThread(() =>
    {
        var before = LibraryFiles();
        var clock = new FakeClock();
        var composition = Build(clock);

        var session = Assert.IsType<PresentationSession>(composition.Session); // the newest Service opens at startup
        Assert.Equal(SampleLibrary.ServiceId, session.State.Service.Id);
        Assert.True(composition.OutputStage.Showing.IsBlack); // not presenting (LIVE-018)
        Assert.False(composition.Placement.FullScreen); // one display: windowed (LIVE-002)

        session.StartPresenting(ServiceMode.Live, CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        var first = composition.OutputStage.Showing.Slide;
        session.Next(CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide != first);
        Assert.NotNull(composition.NextPreview.Showing.Slide);
        session.StopPresenting(CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.IsBlack);

        var renderThread = composition.RenderThread;
        composition.Dispose();
        Dispatching.Until(() => renderThread.HasStopped);

        var state = new FolderLibrary(LibraryFolder).ServiceStates.Load(SampleLibrary.ServiceId);
        Assert.Equal(ServiceMode.Live, state.State.Mode); // MODE-005
        var after = LibraryFiles();
        var written = after.Where(f => !before.TryGetValue(f.Key, out var t) || t != f.Value).Select(f => f.Key).ToList();
        var stateFile = Assert.Single(written);
        Assert.Contains("service-state", stateFile);
    });

    [Fact]
    public void LIB_007_the_watcher_runs_while_open_and_stops_on_dispose() => OnUiThread(() =>
    {
        var clock = new FakeClock();
        var composition = Build(clock);
        var updates = 0;
        composition.Watcher.Updated += _ => Interlocked.Increment(ref updates);
        var settingsFile = Path.Combine(LibraryFolder, "library.json");

        File.SetLastWriteTimeUtc(settingsFile, DateTime.UtcNow.AddMinutes(1));
        File.AppendAllText(settingsFile, " ");
        Dispatching.Until(() =>
        {
            clock.Now = clock.Now.AddSeconds(1); // the debouncer's quiet period runs on the clock
            return Volatile.Read(ref updates) > 0;
        });

        composition.Dispose();
        var seen = Volatile.Read(ref updates);
        File.AppendAllText(settingsFile, " ");
        for (var i = 0; i < 10; i++)
        {
            clock.Now = clock.Now.AddSeconds(1);
            Dispatching.For(50);
        }
        Assert.Equal(seen, Volatile.Read(ref updates));
    });

    [Fact]
    public void LIVE_040_a_library_change_to_the_presented_show_reaches_the_output() => OnUiThread(() =>
    {
        var clock = new FakeClock();
        using var composition = Build(clock);
        var session = composition.Session!;
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        var before = composition.OutputStage.Showing.Slide;

        // Another PC changes the transition setting: every cached model is dropped and the current slide re-sent with a Cut.
        var library = new FolderLibrary(LibraryFolder);
        var settings = library.Settings.Load();
        Assert.Equal(SaveOutcome.Saved, library.Settings.Save(settings.Result.Value! with { Transition = TransitionKind.Cut }, settings.Stamp).Outcome);
        Dispatching.Until(() =>
        {
            clock.Now = clock.Now.AddSeconds(1);
            return composition.Loaded.Settings.Transition == TransitionKind.Cut;
        });

        Dispatching.Until(() => composition.OutputStage.Showing.Slide is { } now && !ReferenceEquals(now, before));
        Assert.True(session.State.IsPresenting);
    });

    [Fact]
    public void LIVE_002_a_second_display_appearing_moves_the_output_full_screen_at_its_size() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var placements = new List<OutputPlacement>();
        composition.PlacementChanged += placements.Add;
        var projector = new DisplayInfo(@"\\.\DISPLAY2", new PixelRect(640, 0, 800, 600), IsPrimary: false, RefreshHz: 75);

        composition.SetDisplays([OneDisplay, projector]);

        var placement = Assert.Single(placements);
        Assert.True(placement.FullScreen);
        Assert.Equal(new PixelSize(800, 600), composition.OutputStage.Window.Output);
        Assert.Same(composition.OutputStage.Window, composition.NextPreview.Window);
        composition.SetDisplays([OneDisplay, projector]);
        Assert.Single(placements); // nothing changed, nothing re-done
    });
}
