using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine.Timers;
using static ChurchSlides.Engine.CommandOrigin;
using static ChurchSlides.Engine.Tests.TestLibrary;
using Kind = ChurchSlides.Engine.PresentationEventKind;

namespace ChurchSlides.Engine.Tests;

/// <summary>The Library's Timers as the session runs them, on a clock the test moves (C5.1a, C5.1c).</summary>
public class TimerTests
{
    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = At(9, 58, 0);

        public void Advance(double seconds) => Now = Now.AddSeconds(seconds);
    }

    private static DateTimeOffset At(int hour, int minute, double second) =>
        new DateTimeOffset(2026, 12, 6, hour, minute, 0, TimeSpan.FromHours(-5)).AddSeconds(second);

    private static CountdownTimer Countdown(string name = "Loop", int seconds = 300) =>
        TimerListEditing.NewTimer(name) with { Duration = TimeSpan.FromSeconds(seconds) };

    private static CountdownTimer ClockTimer(string name = "Start", int hour = 10, int minute = 0) => TimerListEditing.NewTimer(name) with
    {
        Type = TimerType.CountdownToClockTime,
        Duration = null,
        TargetClockTime = new TimeOnly(hour, minute),
    };

    // Item 100: slide 1 (no Timer), slides 2 and 3 show Loop | item 101: slide 4 shows Start
    private static readonly Show Announcements = TestLibrary.Show(10, 1) with
    {
        Slides = [Slide(1, "Welcome"), Slide(2, "{{timer:Loop}}"), Slide(3, "{{timer:loop}}")],
    };

    private static readonly Show Countdowns = TestLibrary.Show(11) with { Slides = [Slide(4, "{{timer:Start}}")] };

    private static readonly SlideRef WelcomeSlide = new(I<ServiceItem>(100), I<Slide>(1));

    private sealed class Rig
    {
        public readonly FakeClock Clock = new();
        public readonly List<string> Log = [];
        public readonly List<string> Expired = [];
        public int Changes;
        public readonly PresentationSession Session;
        public LibrarySettings Settings;

        public Rig(params CountdownTimer[] timers)
        {
            Settings = new LibrarySettings { Timers = [.. timers] };
            var service = TestLibrary.Service(1, new DateOnly(2026, 12, 6), Ref(100, 10), Ref(101, 11));
            Show[] shows = [Announcements, Countdowns];
            Session = new PresentationSession(service, id => shows.FirstOrDefault(s => s.Id == id), () => Settings.Timers, e => throw e, Clock);
            Session.TimersChanged += _ => { Changes++; Log.Add("Timers"); };
            Session.StateChanged += _ => Log.Add("State");
            Session.EventRaised += e =>
            {
                Log.Add(e.Kind.ToString());
                if (e.Kind == Kind.TimerExpired) Expired.Add(e.TimerName!);
            };
        }

        public Rig Live(ServiceMode mode = ServiceMode.Live)
        {
            Session.StartPresenting(mode, Operator);
            Log.Clear();
            return this;
        }

        public void GoTo(int item, int slide) => Session.GoToSlide(new SlideTarget(I<Slide>(slide), I<ServiceItem>(item)), Operator);

        /// <summary>Moves the clock on and ticks, as the App does on each whole second.</summary>
        public void Pass(int seconds)
        {
            for (var n = 0; n < seconds; n++)
            {
                Clock.Advance(1);
                Session.TickTimers();
            }
        }

        public TimerDisplay Timer(string name = "Loop") => Session.Timers.Find(name)!;

        public string Text(string name = "Loop") => Timer(name).Text;

        public TimerState State(string name = "Loop") => Timer(name).State;
    }

    private static Rig Running(params CountdownTimer[] timers)
    {
        var rig = new Rig(timers).Live();
        rig.Session.StartTimer(timers[0].Name, Operator);
        return rig;
    }

    // ---- Counting ----

    [Fact]
    public void TMR_011_a_duration_timer_counts_from_its_start_rounded_down_to_the_second()
    {
        var rig = new Rig(Countdown()).Live();
        rig.Clock.Now = At(9, 58, 0.4);

        rig.Session.StartTimer("Loop", Operator);
        Assert.Equal("5:00", rig.Text());

        rig.Clock.Now = At(9, 58, 1);
        rig.Session.TickTimers();
        Assert.Equal("4:59", rig.Text());

        rig.Clock.Now = At(10, 2, 59.999);
        rig.Session.TickTimers();
        Assert.Equal("0:01", rig.Text());
        Assert.Empty(rig.Expired);

        rig.Clock.Now = At(10, 3, 0);
        rig.Session.TickTimers();
        Assert.Equal("0:00", rig.Text());
        Assert.Equal(["Loop"], rig.Expired);
    }

    [Fact]
    public void TMR_002_a_clock_timer_counts_to_its_target_time_today()
    {
        var rig = Running(ClockTimer());

        Assert.Equal("2:00", rig.Text("Start"));
        rig.Pass(119);
        Assert.Equal("0:01", rig.Text("Start"));
        Assert.Equal(TimerState.Running, rig.State("Start"));
        rig.Pass(1);
        Assert.Equal(TimerState.Expired, rig.State("Start"));
        Assert.Equal(["Start"], rig.Expired);
    }

    [Fact]
    public void TMR_011_a_whole_morning_of_late_ticks_skips_and_doubles_no_value()
    {
        var rig = new Rig(ClockTimer()).Live();
        rig.Clock.Now = At(8, 0, 0.7);
        rig.Session.StartTimer("Start", Operator);
        var seen = new List<string> { rig.Text("Start") };

        for (var second = 1; second <= 7200; second++)
        {
            rig.Clock.Now = At(8, 0, second + (second % 13) / 1000.0); // each tick wakes a few ms after its second
            rig.Session.TickTimers();
            seen.Add(rig.Text("Start"));
        }

        Assert.Equal(Enumerable.Range(0, 7201).Select(n => TimerFormat.Format(7200 - n)), seen);
        Assert.Equal(["Start"], rig.Expired);
    }

    [Fact]
    public void TMR_004_a_timer_keeps_running_across_slides_items_and_black_and_shows_one_value()
    {
        var rig = new Rig(Countdown()).Live();
        rig.GoTo(100, 2);

        rig.Pass(10);
        rig.GoTo(100, 3);
        Assert.Equal("4:50", rig.Text());
        rig.GoTo(101, 4);
        rig.Session.SetScreen(ScreenState.Black, Operator);
        rig.Pass(10);

        Assert.Equal("4:40", rig.Text());
        Assert.Equal(TimerState.Running, rig.State());
    }

    // ---- Expiry ----

    [Theory]
    [InlineData(TimerEndBehavior.HoldAtZero, "0:00")]
    [InlineData(TimerEndBehavior.ContinueNegative, "-0:05")]
    public void TMR_005_TMR_007_expiry_fires_once_per_start_under_either_end_behavior(TimerEndBehavior behavior, string later)
    {
        var rig = Running(Countdown(seconds: 3) with { EndBehavior = behavior });

        rig.Pass(8);

        Assert.Equal(TimerState.Expired, rig.State());
        Assert.Equal(later, rig.Text());
        Assert.Equal(["Loop"], rig.Expired);

        rig.Session.StartTimer("Loop", Operator);
        rig.Pass(4);
        Assert.Equal(["Loop", "Loop"], rig.Expired);
    }

    [Fact]
    public void TMR_005_continue_negative_goes_below_zero_a_second_after_zero()
    {
        var rig = Running(Countdown(seconds: 2) with { EndBehavior = TimerEndBehavior.ContinueNegative });
        var seen = new List<string>();

        for (var n = 0; n < 4; n++)
        {
            rig.Pass(1);
            seen.Add(rig.Text());
        }

        Assert.Equal(["0:01", "0:00", "-0:01", "-0:02"], seen);
    }

    [Fact]
    public void TMR_007_the_expired_event_comes_after_the_new_values_and_carries_only_the_name()
    {
        var rig = Running(Countdown(seconds: 1));
        PresentationEvent? raised = null;
        TimerState? atEvent = null;
        rig.Session.EventRaised += e => (raised, atEvent) = (e, rig.State());

        rig.Pass(1);

        Assert.Equal(new PresentationEvent(Kind.TimerExpired, null, null, Automation) { TimerName = "Loop" }, raised);
        Assert.Equal(TimerState.Expired, atEvent);
    }

    [Theory]
    [InlineData(TimerEndBehavior.HoldAtZero, "0:00")]
    [InlineData(TimerEndBehavior.ContinueNegative, "-5:00")]
    public void TMR_008_a_clock_timer_started_late_is_expired_at_once_and_fires_nothing(TimerEndBehavior behavior, string text)
    {
        var rig = new Rig(ClockTimer() with { EndBehavior = behavior }).Live();
        rig.Clock.Now = At(10, 5, 0);

        rig.Session.StartTimer("Start", Operator);
        Assert.Equal(TimerState.Expired, rig.State("Start"));
        Assert.Equal(text, rig.Text("Start"));

        rig.Pass(3);
        Assert.Empty(rig.Expired);
    }

    // ---- Commands ----

    [Fact]
    public void TMR_012_start_leaves_a_running_timer_alone_and_stop_resets_it()
    {
        var rig = Running(Countdown());
        rig.Pass(20);

        rig.Session.StartTimer("LOOP", Automation);
        Assert.Equal("4:40", rig.Text());

        rig.Session.StopTimer("loop", Automation);
        Assert.Equal(("5:00", TimerState.Stopped), (rig.Text(), rig.State()));

        rig.Pass(5);
        Assert.Equal("5:00", rig.Text());
    }

    [Fact]
    public void TMR_012_starting_an_expired_timer_restarts_it()
    {
        var rig = Running(Countdown(seconds: 2));
        rig.Pass(3);

        rig.Session.StartTimer("Loop", Operator);

        Assert.Equal(("0:02", TimerState.Running), (rig.Text(), rig.State()));
    }

    [Fact]
    public void ACT_041_unknown_timer_names_do_nothing()
    {
        var rig = new Rig(Countdown()).Live();

        rig.Session.StartTimer("nobody", Automation);
        rig.Session.StopTimer("nobody", Automation);

        Assert.Empty(rig.Log);
        Assert.Null(rig.Session.Timers.Find("nobody"));
    }

    [Fact]
    public void TMR_012_timers_do_not_start_while_not_presenting()
    {
        var rig = new Rig(Countdown());

        rig.Session.StartTimer("Loop", Operator);
        rig.Session.Select(I<ServiceItem>(100), I<Slide>(2), Operator);
        rig.Pass(3);

        Assert.Equal(("5:00", TimerState.Stopped), (rig.Text(), rig.State()));
    }

    // ---- Display ----

    [Fact]
    public void TMR_013_displaying_a_slide_starts_its_timer_before_slide_displayed()
    {
        var rig = new Rig(Countdown()).Live();
        Assert.Equal(TimerState.Stopped, rig.State());
        rig.Session.EventRaised += e =>
        {
            if (e.Kind == Kind.SlideDisplayed) Assert.Equal(TimerState.Running, rig.State());
        };

        rig.Session.Next(Operator);

        Assert.Equal(["SlideEnded", "State", "Timers", "SlideDisplayed"], rig.Log);
    }

    [Theory]
    [InlineData(ScreenState.Black)]
    [InlineData(ScreenState.Clear)]
    [InlineData(ScreenState.Logo)]
    public void TMR_013_a_move_under_black_clear_or_logo_starts_the_timer(ScreenState screen)
    {
        var rig = new Rig(Countdown()).Live();
        rig.Session.SetScreen(screen, Operator);

        rig.Session.Next(Operator);

        Assert.Equal(TimerState.Running, rig.State());
    }

    [Theory]
    [InlineData(ServiceMode.Live)]
    [InlineData(ServiceMode.Rehearse)]
    public void TMR_013_TMR_016_going_live_or_rehearsing_on_a_timer_slide_starts_it(ServiceMode mode)
    {
        var rig = new Rig(Countdown());
        rig.Session.Select(I<ServiceItem>(100), I<Slide>(2), Operator);

        rig.Session.StartPresenting(mode, Operator);
        rig.Pass(1);

        Assert.Equal(("4:59", TimerState.Running), (rig.Text(), rig.State()));
    }

    [Fact]
    public void TMR_013_a_timer_set_not_to_start_when_displayed_stays_stopped()
    {
        var rig = new Rig(Countdown() with { AutoStartOnDisplay = false }).Live();

        rig.Session.Next(Operator);

        Assert.Equal(TimerState.Stopped, rig.State());
    }

    [Fact]
    public void TMR_013_going_back_to_a_slide_neither_resets_a_running_timer_nor_restarts_an_expired_one()
    {
        var rig = new Rig(Countdown(seconds: 20)).Live();
        rig.Session.Next(Operator);
        rig.Pass(5);
        rig.Session.Previous(Operator);
        rig.Session.Next(Operator);
        Assert.Equal("0:15", rig.Text());

        rig.Pass(20);
        rig.Session.Previous(Operator);
        rig.Session.Next(Operator);

        Assert.Equal(TimerState.Expired, rig.State());
        Assert.Single(rig.Expired);
    }

    // ---- Values ----

    [Fact]
    public void TMR_014_a_stopped_timer_shows_its_duration_or_the_live_time_to_its_target()
    {
        var rig = new Rig(Countdown(), ClockTimer() with { AutoStartOnDisplay = false }).Live();

        rig.Pass(30);

        Assert.Equal("5:00", rig.Text());
        Assert.Equal(("1:30", TimerState.Stopped), (rig.Text("Start"), rig.State("Start")));
    }

    [Theory]
    [InlineData(TimerEndBehavior.HoldAtZero, "0:00")]
    [InlineData(TimerEndBehavior.ContinueNegative, "-1:00")]
    public void TMR_014_a_stopped_clock_timer_past_its_target_shows_what_an_expired_one_would(TimerEndBehavior behavior, string text)
    {
        var rig = new Rig(ClockTimer() with { EndBehavior = behavior }).Live();

        rig.Pass(180);

        Assert.Equal((text, TimerState.Stopped), (rig.Text("Start"), rig.State("Start")));
        Assert.True(rig.Timer("Start").IsWarning);
        Assert.Empty(rig.Expired);
    }

    [Fact]
    public void TMR_006_the_warning_shows_at_and_below_the_threshold_through_zero_and_negative()
    {
        var rig = Running(Countdown(seconds: 62) with { EndBehavior = TimerEndBehavior.ContinueNegative });

        rig.Pass(1);
        Assert.Equal(("1:01", false), (rig.Text(), rig.Timer().IsWarning));
        rig.Pass(1);
        Assert.Equal(("1:00", true), (rig.Text(), rig.Timer().IsWarning));
        rig.Pass(65);
        Assert.Equal(("-0:05", true), (rig.Text(), rig.Timer().IsWarning));
    }

    [Fact]
    public void TMR_006_a_timer_with_no_warning_color_never_warns()
    {
        var rig = Running(Countdown(seconds: 10) with { WarningColorHex = null });

        rig.Pass(12);

        Assert.False(rig.Timer().IsWarning);
    }

    [Fact]
    public void TMR_010_timers_changed_is_raised_only_when_something_changed_and_never_makes_a_new_state()
    {
        var rig = Running(Countdown(seconds: 2));
        rig.Log.Clear();
        rig.Changes = 0;

        rig.Session.TickTimers();
        rig.Clock.Advance(0.5);
        rig.Session.TickTimers();
        Assert.Equal(0, rig.Changes);

        rig.Pass(5);
        Assert.Equal(2, rig.Changes); // :01, then :00 and Expired; Hold at zero then stays
        Assert.DoesNotContain("State", rig.Log);
    }

    // ---- Presenting ----

    [Fact]
    public void TMR_016_MODE_002_rehearse_and_live_count_alike()
    {
        string[] Run(ServiceMode mode)
        {
            var rig = new Rig(Countdown(seconds: 3)).Live(mode);
            rig.Session.Next(Operator);
            var seen = new List<string>();
            for (var n = 0; n < 5; n++)
            {
                rig.Pass(1);
                seen.Add($"{rig.Text()} {rig.State()} {rig.Expired.Count}");
            }

            return [.. seen];
        }

        Assert.Equal(Run(ServiceMode.Live), Run(ServiceMode.Rehearse));
    }

    [Fact]
    public void TMR_017_stop_presenting_resets_every_timer_and_ticks_then_do_nothing()
    {
        var rig = Running(Countdown(), Countdown("Other", 2));
        rig.Session.StartTimer("Other", Operator);
        rig.Pass(10);

        rig.Session.StopPresenting(Operator);
        rig.Log.Clear();
        rig.Pass(10);

        Assert.Equal(("5:00", TimerState.Stopped), (rig.Text(), rig.State()));
        Assert.Equal(("0:02", TimerState.Stopped), (rig.Text("Other"), rig.State("Other")));
        Assert.Empty(rig.Log);
    }

    [Fact]
    public void TMR_017_a_new_session_starts_with_every_timer_stopped()
    {
        var rig = new Rig(Countdown(), ClockTimer());

        Assert.Equal(("5:00", TimerState.Stopped), (rig.Text(), rig.State()));
        Assert.Equal(("2:00", TimerState.Stopped), (rig.Text("Start"), rig.State("Start")));
    }

    [Fact]
    public void TMR_014_go_live_shows_a_clock_timers_time_as_of_now()
    {
        var rig = new Rig(ClockTimer());
        rig.Clock.Advance(60);
        rig.Session.Select(WelcomeSlide.ItemId, WelcomeSlide.SlideId, Operator);

        rig.Session.StartPresenting(ServiceMode.Live, Operator);

        Assert.Equal("1:00", rig.Text("Start"));
    }

    // ---- Settings saved while presenting (C5.1 decision 8, C5.1c decision 8, LIVE-040) ----

    /// <summary>A Settings save: the Library's Timers change, and the App refreshes the session (LIVE-040).</summary>
    private static void Edit(Rig rig, Func<LibrarySettings, LibrarySettings> change)
    {
        rig.Settings = change(rig.Settings);
        rig.Session.Refresh(rig.Session.State.Service);
    }

    [Fact]
    public void LIVE_040_a_running_timer_keeps_its_start_and_takes_the_new_duration()
    {
        var rig = Running(Countdown());
        rig.Pass(60);

        Edit(rig, s => TimerListEditing.SetDuration(s, "Loop", TimeSpan.FromMinutes(10)));

        Assert.Equal(("9:00", TimerState.Running), (rig.Text(), rig.State()));
    }

    [Fact]
    public void TMR_007_a_running_timer_edited_to_end_in_the_past_expires_once_at_the_next_tick()
    {
        var rig = Running(Countdown());
        rig.Pass(60);

        Edit(rig, s => TimerListEditing.SetDuration(s, "Loop", TimeSpan.FromSeconds(30)));
        Assert.Empty(rig.Expired);

        rig.Pass(3);
        Assert.Equal(["Loop"], rig.Expired);
    }

    [Fact]
    public void LIVE_040_a_running_timer_takes_a_new_type_and_target()
    {
        var rig = Running(Countdown());
        rig.Pass(30);

        Edit(rig, s => TimerListEditing.SetTarget(TimerListEditing.SetType(s, "Loop", TimerType.CountdownToClockTime), "Loop", new TimeOnly(10, 15)));

        Assert.Equal(("16:30", TimerState.Running), (rig.Text(), rig.State()));
    }

    [Fact]
    public void TMR_012_an_expired_timer_stays_expired_after_an_edit()
    {
        var rig = Running(Countdown(seconds: 2));
        rig.Pass(3);

        Edit(rig, s => TimerListEditing.SetDuration(s, "Loop", TimeSpan.FromMinutes(10)));
        rig.Pass(1);

        Assert.Equal(("0:00", TimerState.Expired), (rig.Text(), rig.State()));
        Assert.Single(rig.Expired);
    }

    [Fact]
    public void LIVE_040_removed_timers_drop_out_and_new_ones_start_stopped()
    {
        var rig = new Rig(Countdown("Other")).Live();
        rig.Session.StartTimer("Other", Operator);

        Edit(rig, s => s with { Timers = [Countdown()] });
        Assert.Null(rig.Session.Timers.Find("Other"));
        Assert.Equal(TimerState.Stopped, rig.State());

        Edit(rig, s => s with { Timers = [Countdown("Other")] });
        Assert.Equal(TimerState.Stopped, rig.State("Other"));
    }

    [Fact]
    public void SAFE_006_two_timers_with_one_name_in_a_hand_edited_file_count_as_the_first()
    {
        var rig = new Rig(Countdown(), Countdown("LOOP", 10)).Live();

        Assert.Equal("5:00", rig.Text());
    }
}
