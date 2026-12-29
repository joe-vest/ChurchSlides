using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Threading;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.App.Settings;
using ChurchSlides.App.Templates;
using ChurchSlides.App.Tests.Settings;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests;

/// <summary>Real windows take focus and fill the screen for a moment: these run alone, after the others.</summary>
[CollectionDefinition(nameof(LeakTests), DisableParallelization = true)]
public sealed class LeakTestsCollection;

/// <summary>
/// PLT-005, C9.2 decision 4: what is closed or replaced is released. Each test keeps only weak references to what it
/// opened, forces a full collection, and checks what is still reachable. Windows open off screen where the test makes
/// them; the app's own openers show theirs where Windows puts them.
/// </summary>
/// <remarks>
/// Each window test lets the last <see cref="Spare"/> windows it closed stay reachable. The test thread's stack can hold
/// the window opened last. A UI Automation client in another process (any listening on the PC) can hold the one before:
/// it keeps a COM reference to a tab's item peer, which WPF holds strongly, and the peer reaches the window (F24, seen
/// in full runs for the Services window, released when the client lets go). WPF's binding engine also keeps the
/// collection views of a closed window's lists, so a list whose rows call back into the view-model must not reach the
/// window: the Show Editor's Cue rows and the Service Editor's Variable rows are one collection each, emptied when the
/// editor closes (F23; they once kept every closed editor). A leak keeps every closed window, so the older ones still
/// show it. The Show Editor gets <see cref="ShowEditorSpare"/>: since C11.3a such a client holds the last four, by the
/// same path. It stayed at four after 5, 10, 20 and 30 editors, and all were let go once a Catalog window had opened and
/// closed (F27).
/// </remarks>
[Collection(nameof(LeakTests))]
public sealed class LeakTests : IDisposable
{
    private const int Times = 10;
    private const int Spare = 2;
    private const int ShowEditorSpare = 4;
    private static readonly DisplayInfo OneDisplay = new(@"\\.\DISPLAY1", new PixelRect(0, 0, 640, 400), IsPrimary: true, RefreshHz: 60);

    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-leaks-" + Guid.NewGuid().ToString("N"));
    private string LibraryFolder => Path.Combine(root, "Library");

    public LeakTests() => Assert.Empty(SampleLibrary.Write(new FolderLibrary(LibraryFolder)));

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
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    private static void OnUiThread(Action test) => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        test();
    });

    private FileLog Log() => new(Path.Combine(root, "Local", "logs", "app.log"));

    private Composition Build() => new(new LocalDataPaths(Path.Combine(root, "Local")), LibraryFolder, new FakeClock(), [OneDisplay], Log());

    /// <summary>
    /// Runs the dispatcher so closed things finish tearing down, and collects, until every target but the last
    /// <paramref name="spare"/> is gone or time is up.
    /// </summary>
    private static void AssertReleased(IReadOnlyList<WeakReference> refs, string what, int spare = 0)
    {
        var checkedRefs = refs.Take(refs.Count - spare).ToList();
        for (var attempt = 0; attempt < 30 && checkedRefs.Any(r => r.IsAlive); attempt++)
        {
            Dispatching.For(100);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        var alive = Enumerable.Range(0, checkedRefs.Count).Where(i => checkedRefs[i].IsAlive).ToList();
        Assert.True(alive.Count == 0, $"{alive.Count} of {checkedRefs.Count} {what} still reachable: {string.Join(", ", alive)}");
    }

    /// <summary>
    /// Opens a window through <paramref name="open"/>, waits until it has loaded, lets <paramref name="use"/> work in it,
    /// closes it, and gives it back weakly.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] OpenAndClose(Func<IEnumerable<Window>> windows, Action open, Action<Window>? use = null)
    {
        var before = windows().ToHashSet();
        open();
        var window = Assert.Single(windows(), w => !before.Contains(w));
        Dispatching.Until(() => window.IsLoaded);
        Dispatching.For(20);
        if (use is not null)
        {
            use(window);
            Dispatching.For(20);
        }
        var refs = new[] { new WeakReference(window), new WeakReference(window.DataContext) };
        window.Close();
        Assert.DoesNotContain(window, windows());
        return refs;
    }

    private void EachWindow(Func<Composition, (Func<IEnumerable<Window>> Windows, Action Open, IDisposable Owner)> opener, string what,
        Action<Window>? use = null, int spare = Spare) => OnUiThread(() =>
    {
        using var composition = Build();
        var (windows, open, owner) = opener(composition);
        using (owner)
        {
            var refs = new List<WeakReference>();
            for (var i = 0; i < Times; i++)
                refs.AddRange(OpenAndClose(windows, open, use));
            AssertReleased(refs, what, 2 * spare);
        }
    });

    private static Window Owner() => new();

    [Fact]
    public void PLT_005_each_window_is_released_after_closing_Catalog() => EachWindow(c =>
    {
        var shows = new ShowEditors(c, Log());
        return (() => shows.Windows, shows.OpenCatalog, shows);
    }, "Catalog windows");

    [Fact]
    public void PLT_005_each_window_is_released_after_closing_Show_Editor() => EachWindow(c =>
    {
        var shows = new ShowEditors(c, Log());
        return (() => shows.Windows, () => shows.Open(SampleLibrary.AmazingGraceId, Owner()), shows);
    }, "Show Editors", spare: ShowEditorSpare);

    [Fact]
    public void PLT_005_each_window_is_released_after_closing_Services() => EachWindow(c =>
    {
        var services = new ServiceEditors(c, new ShowEditors(c, Log()));
        return (() => services.Windows, services.OpenServices, services);
    }, "Services windows");

    [Fact]
    public void PLT_005_each_window_is_released_after_closing_Service_Editor() => EachWindow(c =>
    {
        var services = new ServiceEditors(c, new ShowEditors(c, Log()));
        return (() => services.Windows, () => services.Open(SampleLibrary.ServiceId, Owner()), services);
    }, "Service Editors", w => ((ServiceEditorWindow)w).VariablesTab.IsSelected = true); // its rows are built only when shown

    [Fact]
    public void PLT_005_each_window_is_released_after_closing_Templates() => EachWindow(c =>
    {
        var templates = new TemplateEditors(c, Log());
        return (() => templates.Windows, templates.OpenTemplates, templates);
    }, "Templates windows");

    [Fact]
    public void PLT_005_each_window_is_released_after_closing_Template_Editor() => EachWindow(c =>
    {
        var templates = new TemplateEditors(c, Log());
        var id = c.Loaded.Templates[0].Id;
        return (() => templates.Windows, () => templates.Open(id, Owner()), templates);
    }, "Template Editors");

    /// <summary>Settings is opened by <c>App</c>: here on a view-model built as the app builds it, the harness's objects standing in for the app's.</summary>
    [Fact]
    public void PLT_005_each_window_is_released_after_closing_Settings() => OnUiThread(() =>
    {
        using var h = new SettingsHarness();
        var refs = new List<WeakReference>();
        for (var i = 0; i < Times; i++)
            refs.AddRange(OpenAndCloseSettings(h));
        AssertReleased(refs, "Settings windows", 2 * Spare);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] OpenAndCloseSettings(SettingsHarness h)
    {
        Window? opened = null;
        return OpenAndClose(() => opened is { IsVisible: true } ? [opened] : [], () =>
        {
            opened = new SettingsWindow(h.Create()) { Left = -20000, Top = -20000, ShowActivated = false };
            opened.Show();
        });
    }

    [Fact]
    public void PLT_005_each_window_is_released_after_closing_Phone_Remote() => OnUiThread(() =>
    {
        var remote = new FakeRemoteSwitch();
        remote.Set(new RemoteStatus(RemoteRunState.Running, 9123));
        var refs = new List<WeakReference>();
        for (var i = 0; i < Times; i++)
            refs.AddRange(OpenAndClosePhoneRemote(remote));
        AssertReleased(refs, "Phone Remote windows", 2 * Spare);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] OpenAndClosePhoneRemote(FakeRemoteSwitch remote)
    {
        Window? opened = null;
        return OpenAndClose(() => opened is { IsVisible: true } ? [opened] : [], () =>
        {
            opened = new PhoneRemoteWindow(remote) { Left = -20000, Top = -20000, ShowActivated = false };
            opened.Show();
        });
    }

    [Fact]
    public void PLT_005_switching_Services_releases_old_sessions() => OnUiThread(() =>
    {
        using var composition = Build();
        var refs = new List<WeakReference>();
        for (var i = 0; i < 20; i++)
            refs.Add(PresentThenSwitch(composition));
        AssertReleased(refs, "sessions");
    });

    /// <summary>Presents a little in the open session (recorders, driver and Actions all at work), stops, and opens the Service again.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference PresentThenSwitch(Composition composition)
    {
        var session = composition.Session!;
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        session.Next(CommandOrigin.Operator);
        composition.OnSecond();
        session.StopPresenting(CommandOrigin.Operator);
        composition.Open(SampleLibrary.ServiceId);
        Assert.NotSame(session, composition.Session);
        return new WeakReference(session);
    }

    [Fact]
    public void PLT_005_pre_render_window_stays_at_three() => OnUiThread(() =>
    {
        using var composition = Build();
        var session = composition.Session!;
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        var window = composition.OutputStage.Window;
        var moves = 0;
        for (; moves < 20 && session.State.NextSlide is not null; moves++)
        {
            session.Next(CommandOrigin.Operator);
            Dispatching.For(100); // two slides may render alike, so wait for the fade rather than a new frame
            Dispatching.Until(() => !composition.OutputStage.IsFading);
            Assert.InRange(window.HeldCount, 0, 3);
        }
        Assert.True(moves >= 5, $"only {moves} moves");

        session.GoToItem(session.State.Service.Items[0].Id, CommandOrigin.Operator); // a jump: its target is held too
        Assert.InRange(window.HeldCount, 0, 4);
    });

    [Fact]
    public void PLT_005_aspect_change_releases_old_thumbnails_and_window() => OnUiThread(() =>
    {
        using var composition = Build();
        var refs = new List<WeakReference>();
        foreach (var aspect in new[] { CanvasAspect.Ratio4x3, CanvasAspect.Ratio16x9, CanvasAspect.Ratio16x10, CanvasAspect.Ratio4x3 })
            refs.AddRange(ChangeAspect(composition, aspect));
        AssertReleased(refs, "thumbnails and pre-render windows");
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] ChangeAspect(Composition composition, CanvasAspect aspect)
    {
        var refs = new[] { new WeakReference(composition.Thumbnails), new WeakReference(composition.OutputStage.Window) };
        composition.Loaded.PutSettings(composition.Loaded.Settings with { Canvas = aspect });
        composition.ApplyChanges(new LibraryChanges(new HashSet<Id<Service>>(), new HashSet<Id<Show>>(), false, false, true));
        Assert.NotSame(refs[0].Target, composition.Thumbnails);
        return refs;
    }
}
