using ChurchSlides.Storage.Samples;
using System.Windows.Threading;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Tests;

/// <summary>Fault injection on the UI thread (SAFE-006, C9.1 decision 7): the guard logs, the Output stays, Home says so.</summary>
public sealed class ErrorGuardTests : IDisposable
{
    private static readonly DisplayInfo OneDisplay = new(@"\.\DISPLAY1", new PixelRect(0, 0, 640, 400), IsPrimary: true, RefreshHz: 60);

    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-guard-" + Guid.NewGuid().ToString("N"));
    private readonly FakeClock clock = new();
    private string LibraryFolder => Path.Combine(root, "Library");
    private string LocalFolder => Path.Combine(root, "Local");
    private string LogFile => Path.Combine(LocalFolder, "logs", "app.log");

    public ErrorGuardTests() => Assert.Empty(SampleSetup.Write(new FolderLibrary(LibraryFolder), Path.Combine(LocalFolder, "cache", "bibles"), SampleLibrary.Write));

    public void Dispose()
    {
        for (var attempt = 0; attempt < 20 && Directory.Exists(root); attempt++)
        {
            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (IOException)
            {
                Thread.Sleep(50);
            }
        }
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 10, 42, 5, TimeSpan.Zero);
    }

    private sealed class NoPrompts : IOperatorPrompts
    {
        public bool ConfirmCloseWhileLive() => false;
    }

    private void OnUiThread(Action<Composition, FileLog> test) => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(LogFile);
        using var composition = new Composition(new LocalDataPaths(LocalFolder), LibraryFolder, clock, [OneDisplay], log);
        test(composition, log);
    });

    /// <summary>A command that throws, as a button or an editor's would, queued on the UI thread.</summary>
    private static void ThrowOnUiThread(string message)
    {
        Dispatcher.CurrentDispatcher.BeginInvoke(() => throw new InvalidOperationException(message));
        Dispatching.For(50);
    }

    [Fact]
    public void SAFE_006_a_throwing_editor_command_is_logged_and_the_Output_keeps_its_frame() => OnUiThread((composition, log) =>
    {
        using var guard = new ErrorGuard(Dispatcher.CurrentDispatcher, log);
        var session = composition.Session!;
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        var shown = composition.OutputStage.Showing.Slide;

        ThrowOnUiThread("editor fault");

        Assert.Contains("editor fault", File.ReadAllText(LogFile));
        Assert.Same(shown, composition.OutputStage.Showing.Slide);
        Assert.True(session.State.IsPresenting);
        session.Next(CommandOrigin.Operator); // and presenting goes on
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is { } now && !ReferenceEquals(now, shown));
    });

    [Fact]
    public void SAFE_006_error_notice_shows_for_60_s() => OnUiThread((composition, log) =>
    {
        using var guard = new ErrorGuard(Dispatcher.CurrentDispatcher, log);
        using var vm = new OperatorViewModel(composition, log, new NoPrompts(), errors: guard);
        const string Notice = "Something went wrong and was written to the log at 10:42. Presenting goes on.";
        Assert.DoesNotContain(Notice, vm.Notices);

        ThrowOnUiThread("command fault");
        Assert.Contains(Notice, vm.Notices);

        clock.Now += TimeSpan.FromSeconds(59);
        composition.OnSecond();
        Assert.Contains(Notice, vm.Notices);

        clock.Now += TimeSpan.FromSeconds(1);
        composition.OnSecond();
        Assert.DoesNotContain(Notice, vm.Notices);
    });
}
