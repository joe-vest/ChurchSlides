using ChurchSlides.Domain.Time;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine.Timers;
using static ChurchSlides.Engine.CommandOrigin;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>
/// What the Output and the two Previews are told to show (C2.2 decision 2). Logs read "Show S2 Black 300" (slide,
/// screen, transition in ms) and "Prepare S3 S1" (next, previous).
/// </summary>
public class OutputDriverTests
{
    private static readonly DateOnly Day = new(2026, 12, 6);

    private sealed class FakeSurface : IOutputSurface
    {
        public readonly List<string> Log = [];
        public readonly List<TimerValues> Timers = [];

        public void ShowTimers(TimerValues timers) => Timers.Add(timers);

        public void Show(RenderModel? slide, ScreenState screen, Transition transition) =>
            Log.Add($"Show {Slide(slide)} {screen} {(int)transition.Duration.TotalMilliseconds}");

        public void Prepare(RenderModel? next, RenderModel? previous) => Log.Add($"Prepare {Slide(next)} {Slide(previous)}");

        public string[] Take()
        {
            var taken = Log.ToArray();
            Log.Clear();
            return taken;
        }
    }

    // Item 100: slides 1, 2, 3 | item 101: slides 4, 5
    private sealed class Rig : IDisposable
    {
        public readonly TestLibrary Lib = new TestLibrary().With(Template(), Show(10, 1, 2, 3), Show(11, 4, 5), Service(1, Day, Ref(100, 10), Ref(101, 11)));
        public readonly FakeSurface Output = new(), Current = new(), Next = new();
        public readonly PresentationSession Session;
        public readonly OutputDriver Driver;
        public LibrarySettings Settings;

        public Rig(LibrarySettings? settings = null)
        {
            Settings = settings ?? TestLibrary.Settings();
            var loaded = LoadedLibrary.Load(Lib.Library);
            Session = new PresentationSession(loaded.FindService(I<Service>(1))!, loaded.FindShow, () => Settings.Timers, e => throw e, new SystemClock());
            Driver = new OutputDriver(Session, new SlideModels(loaded), () => Settings, Output, Current, Next);
        }

        public Rig Clear()
        {
            Output.Take();
            Current.Take();
            Next.Take();
            return this;
        }

        public Rig Live()
        {
            Session.StartPresenting(ServiceMode.Live, Operator);
            return Clear();
        }

        public void Dispose()
        {
            Driver.Dispose();
            Lib.Dispose();
        }
    }

    [Fact]
    public void TMR_004_TMR_010_timer_values_reach_all_three_surfaces_at_the_start_and_on_each_change_without_a_swap()
    {
        using var rig = new Rig();
        FakeSurface[] surfaces = [rig.Output, rig.Current, rig.Next];
        Assert.All(surfaces, s => Assert.Single(s.Timers));

        rig.Settings = rig.Settings with { Timers = [TimerListEditing.NewTimer("Loop")] };
        rig.Session.Refresh(rig.Session.State.Service);
        rig.Live();
        foreach (var s in surfaces) s.Timers.Clear();

        rig.Session.StartTimer("Loop", Operator);

        Assert.All(surfaces, s => Assert.Equal(TimerState.Running, Assert.Single(s.Timers).Find("loop")!.State));
        Assert.All(surfaces, s => Assert.Empty(s.Log));

        rig.Driver.Dispose();
        rig.Session.StopTimer("Loop", Operator);
        Assert.All(surfaces, s => Assert.Single(s.Timers));
    }

    [Fact]
    public void LIVE_018_not_presenting_everything_is_black_from_the_start()
    {
        using var rig = new Rig();

        Assert.Equal(["Show black Normal 0", "Prepare S1 black"], rig.Output.Take());
        Assert.Equal(["Show black Normal 0"], rig.Current.Take());
        Assert.Equal(["Show black Normal 0"], rig.Next.Take());
    }

    [Fact]
    public void LIVE_009_go_live_fades_up_the_first_slide_and_the_previews_cut()
    {
        using var rig = new Rig().Clear();

        rig.Session.StartPresenting(ServiceMode.Live, Operator);

        Assert.Equal(["Show S1 Normal 300", "Prepare S2 black"], rig.Output.Take());
        Assert.Equal(["Show S1 Normal 0"], rig.Current.Take());
        Assert.Equal(["Show S2 Normal 0"], rig.Next.Take());
    }

    [Fact]
    public void LIVE_009_the_selected_slide_is_prepared_and_shown_at_go_live()
    {
        using var rig = new Rig().Clear();

        rig.Session.Select(I<ServiceItem>(100), I<Slide>(2), Operator);
        Assert.Equal(["Prepare S2 black"], rig.Output.Take());
        Assert.Empty(rig.Current.Take()); // still black

        rig.Session.StartPresenting(ServiceMode.Rehearse, Operator);
        Assert.Equal(["Show S2 Normal 300", "Prepare S3 S1"], rig.Output.Take());
    }

    [Fact]
    public void LIVE_005_next_crosses_items_and_prepares_both_neighbours()
    {
        using var rig = new Rig().Live();

        rig.Session.Next(Operator);
        rig.Session.Next(Operator);
        rig.Session.Next(Operator);

        Assert.Equal(
            ["Show S2 Normal 300", "Prepare S3 S1", "Show S3 Normal 300", "Prepare S4 S2", "Show S4 Normal 300", "Prepare S5 S3"],
            rig.Output.Take());
        Assert.Equal(["Show S3 Normal 0", "Show S4 Normal 0", "Show S5 Normal 0"], rig.Next.Take());
    }

    [Theory]
    [InlineData(ScreenState.Black)]
    [InlineData(ScreenState.Clear)]
    [InlineData(ScreenState.Logo)]
    public void LIVE_014_screen_states_pass_through_and_survive_next(ScreenState screen)
    {
        using var rig = new Rig().Live();

        rig.Session.ToggleScreen(screen, Operator);
        rig.Session.Next(Operator);

        Assert.Equal([$"Show S1 {screen} 300", $"Show S2 {screen} 300", "Prepare S3 S1"], rig.Output.Take());
        Assert.Equal([$"Show S1 {screen} 0", $"Show S2 {screen} 0"], rig.Current.Take());
    }

    [Fact]
    public void LIVE_008_the_next_preview_ignores_screen_state()
    {
        using var rig = new Rig().Live();

        rig.Session.ToggleScreen(ScreenState.Black, Operator);
        rig.Session.ToggleScreen(ScreenState.Black, Operator);

        Assert.Empty(rig.Next.Take());
        Assert.Equal(["Show S1 Black 300", "Show S1 Normal 300"], rig.Output.Take());
    }

    [Theory]
    [InlineData(50, 100)]
    [InlineData(100, 100)]
    [InlineData(650, 650)]
    [InlineData(1000, 1000)]
    [InlineData(5000, 1000)]
    public void LIVE_030_the_crossfade_is_clamped_to_100_1000_ms(int setting, int used)
    {
        using var rig = new Rig(Settings(TransitionKind.Crossfade, setting)).Clear();

        rig.Session.StartPresenting(ServiceMode.Live, Operator);

        Assert.Equal($"Show S1 Normal {used}", rig.Output.Take()[0]);
    }

    [Fact]
    public void LIVE_033_the_cut_setting_cuts_everything()
    {
        using var rig = new Rig(Settings(TransitionKind.Cut, 500)).Clear();

        rig.Session.StartPresenting(ServiceMode.Live, Operator);
        rig.Session.ToggleScreen(ScreenState.Logo, Operator);
        rig.Session.StopPresenting(Operator);

        Assert.Equal(["Show S1 Normal 0", "Show S1 Logo 0", "Show black Normal 0"], rig.Output.Take().Where(l => l.StartsWith("Show", StringComparison.Ordinal)));
    }

    [Fact]
    public void LIVE_032_stop_presenting_fades_to_black()
    {
        using var rig = new Rig().Live();

        rig.Session.StopPresenting(Operator);

        Assert.Equal(["Show black Normal 300", "Prepare S1 black"], rig.Output.Take()); // S1 is selected again
        Assert.Equal(["Show black Normal 0"], rig.Current.Take());
        Assert.Equal(["Show black Normal 0"], rig.Next.Take());
    }

    [Fact]
    public void LIVE_041_a_removed_current_slide_sends_nothing_and_the_next_preview_moves_on()
    {
        using var rig = new Rig().Live();
        var service = rig.Session.State.Service;

        rig.Session.Refresh(service with { Items = [service.Items[1]] });

        Assert.DoesNotContain(rig.Output.Log, l => l.StartsWith("Show", StringComparison.Ordinal));
        Assert.Empty(rig.Current.Take());
        Assert.Equal(["Show S4 Normal 0"], rig.Next.Take());
    }

    [Fact]
    public void LIVE_040_a_refresh_that_keeps_the_current_slide_sends_nothing_and_refresh_current_cuts()
    {
        using var rig = new Rig().Live();

        rig.Session.Refresh(rig.Session.State.Service);
        Assert.Empty(rig.Output.Take());
        Assert.Empty(rig.Current.Take());

        rig.Driver.RefreshCurrent();
        Assert.Equal(["Show S1 Normal 0", "Prepare S2 black"], rig.Output.Take());
        Assert.Equal(["Show S1 Normal 0"], rig.Current.Take());
        Assert.Equal(["Show S2 Normal 0"], rig.Next.Take());
    }

    [Fact]
    public void LIVE_018_after_dispose_the_driver_no_longer_listens()
    {
        using var rig = new Rig().Live();

        rig.Driver.Dispose();
        rig.Session.Next(Operator);

        Assert.Empty(rig.Output.Take());
    }
}
