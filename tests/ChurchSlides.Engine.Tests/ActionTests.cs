using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine.Actions;
using ChurchSlides.Engine.Audio;
using ChurchSlides.Engine.Timers;
using static ChurchSlides.Engine.CommandOrigin;
using Kind = ChurchSlides.Engine.PresentationEventKind;

namespace ChurchSlides.Engine.Tests;

/// <summary>
/// Actions as the session runs them (C5.2a), on a clock the test moves. Item IDs are 100+n and logged as n, slide IDs
/// are unique across the Service. The log merges states ("= item:slide", with the screen when not Normal and "paused n"
/// while an item's Actions are paused), events, and the player's plays and stops, in the order they happened.
/// </summary>
public class ActionTests
{
    private static Id<T> I<T>(int n) => new(new Guid(n, 0, 0, new byte[8]));

    private static int N<T>(Id<T> id) => BitConverter.ToInt32(id.Value.ToByteArray(), 0);

    private static Id<ServiceItem> It(int n) => I<ServiceItem>(100 + n);

    private static Id<Slide> S(int n) => I<Slide>(n);

    private static SlideRef R(int item, int slide) => new(It(item), S(slide));

    private static DateTimeOffset At(int hour, int minute, double second) =>
        new DateTimeOffset(2026, 12, 6, hour, minute, 0, TimeSpan.FromHours(-5)).AddSeconds(second);

    private static readonly DateTimeOffset Start = At(9, 58, 0);

    // ---- Building Actions ------------------------------------------------------------------------

    private static TriggeredAction When(ActionTrigger trigger, params Command[] commands) =>
        new() { Trigger = trigger, Commands = [.. commands] };

    private static TriggeredAction After(double seconds, ActionTrigger trigger, params Command[] commands) =>
        When(trigger, commands) with { Delay = TimeSpan.FromSeconds(seconds) };

    private static GoToSlide Go(int slide, int? item = null) => new() { Target = new SlideTarget(S(slide), item is { } i ? It(i) : null) };

    private static GoToItem GoItem(int item) => new() { ItemId = It(item) };

    private static TimerExpired Expired(string name) => new() { TimerName = name };

    private static AudioTrack Track(string file) => new() { MediaPath = LibraryRelativePath.Create($"media/audio/{file}") };

    private static Show ShowWith(int id, string title, params int[] slides) => new()
    {
        Id = I<Show>(10 + id),
        Title = title,
        Kind = ShowKind.Song,
        CategoryId = I<Category>(1),
        CopyrightPlacement = CopyrightPlacement.None,
        Slides = [.. slides.Select(n => new Slide { Id = S(n), Label = $"S{n}" })],
    };

    private static Show WithSlide(Show show, int slide, params TriggeredAction[] actions) => show with
    {
        Slides = [.. show.Slides.Select(s => s.Id == S(slide) ? s with { Actions = [.. s.Actions, .. actions] } : s)],
    };

    private static Show WithShow(Show show, params TriggeredAction[] actions) => show with { Actions = [.. show.Actions, .. actions] };

    private static ShowReferenceItem Ref(int item, Show show, params TriggeredAction[] actions) =>
        new() { Id = It(item), ShowId = show.Id, Actions = [.. actions] };

    private static CountdownTimer Countdown(string name, int seconds) =>
        TimerListEditing.NewTimer(name) with { Duration = TimeSpan.FromSeconds(seconds), AutoStartOnDisplay = false };

    // Plain material: A (1, 2, 3), B (4, 5), announcements (6, 7, 8), Welcome (9).
    private static readonly Show SongA = ShowWith(1, "Song A", 1, 2, 3);
    private static readonly Show SongB = ShowWith(2, "Song B", 4, 5);
    private static readonly Show Notices = ShowWith(3, "Notices", 6, 7, 8);
    private static readonly Show Welcome = ShowWith(4, "Welcome", 9);

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = Start;

        public void Advance(double seconds) => Now = Now.AddSeconds(seconds);
    }

    /// <summary>A player whose Play throws, as a broken driver might.</summary>
    private sealed class ThrowingPlayer : IAudioPlayer
    {
        public TimeSpan Position => TimeSpan.Zero;
        public bool IsPlaying => false;
        public event Action<AudioEndReason>? Ended { add { } remove { } }
        public AudioStartResult Play(LibraryRelativePath file, TimeSpan from, TimeSpan? until, double volume) => throw new InvalidOperationException("driver");
        public void Stop() { }
        public void FadeOut() { }
        public void SetVolume(double volume) { }
    }

    private sealed class Rig
    {
        public readonly FakeClock Clock = new();
        public readonly List<string> Log = [];
        public readonly List<PresentationEvent> Events = [];
        public readonly List<Exception> Errors = [];
        public readonly List<IReadOnlyList<PendingAction>> PendingChanges = [];
        public readonly FakeAudioPlayer Player;
        public readonly PresentationSession Session;
        public readonly Service Service;
        private readonly Dictionary<Id<Show>, Show> _shows;

        public Rig(Service service, Show[] shows, CountdownTimer[]? timers = null, IAudioPlayer? player = null)
        {
            Service = service;
            _shows = shows.ToDictionary(s => s.Id);
            Player = new FakeAudioPlayer(Log.Add);
            Session = new PresentationSession(
                service, id => _shows.GetValueOrDefault(id), () => timers ?? [], Errors.Add, Clock, player ?? Player);
            Session.StateChanged += s => Log.Add(Fmt(s));
            Session.EventRaised += e =>
            {
                Events.Add(e);
                var where = e.ItemId is { } item ? $" {N(item) - 100}" + (e.SlideId is { } slide ? $":{N(slide)}" : "") : "";
                Log.Add($"{e.Kind}{where}{(e.TimerName is { } name ? " " + name : "")}");
            };
            Session.PendingActionsChanged += PendingChanges.Add;
        }

        public PresentationState State => Session.State;

        public SlideRef Current => State.Current!.Value;

        public Rig Live(int? item = null, int? slide = null, ServiceMode mode = ServiceMode.Live)
        {
            if (item is { } i) Session.Select(It(i), slide is { } s ? S(s) : null, Operator);
            Session.StartPresenting(mode, Operator);
            return this;
        }

        public string[] Take()
        {
            var taken = Log.ToArray();
            Log.Clear();
            Events.Clear();
            return taken;
        }

        /// <summary>Moves the clock on in steps, ticking the Timers and running due Actions, as the App does.</summary>
        public void Pass(double seconds, double step = 1)
        {
            for (var n = 0; n < Math.Round(seconds / step); n++)
            {
                Clock.Advance(step);
                Session.TickTimers();
                Session.RunDueActions();
            }
        }

        public void GoTo(int item, int slide, CommandOrigin origin = Operator) => Session.GoToSlide(new SlideTarget(S(slide), It(item)), origin);

        private static string Fmt(PresentationState s)
        {
            var at = s.Current is { } c ? $"{N(c.ItemId) - 100}:{N(c.SlideId)}" : "none";
            var screen = s.Screen == ScreenState.Normal ? "" : $" {s.Screen}";
            var paused = s.ActionsPausedItemId is { } p ? $" paused {N(p) - 100}" : "";
            return $"= {at}{screen}{paused}";
        }
    }

    private static Service Of(ServiceItem[] items, params TriggeredAction[] actions) => new()
    {
        Id = I<Service>(1),
        Name = "Sunday",
        Date = new DateOnly(2026, 12, 6),
        Items = [.. items],
        Actions = [.. actions],
    };

    /// <summary>1: A, 2: B, 3: notices, 4: Welcome, with the given Shows standing in for the plain ones.</summary>
    private static Rig Standard(Show? a = null, Show? b = null, Show? notices = null, TriggeredAction[]? serviceActions = null,
        TriggeredAction[]? itemOneActions = null, CountdownTimer[]? timers = null)
    {
        Show[] shows = [a ?? SongA, b ?? SongB, notices ?? Notices, Welcome];
        var service = Of(
            [Ref(1, shows[0], itemOneActions ?? []), Ref(2, shows[1]), Ref(3, shows[2]), Ref(4, Welcome)],
            serviceActions ?? []);
        return new Rig(service, shows, timers);
    }

    // ---- ACT-010..016: triggers --------------------------------------------------------------------

    [Fact]
    public void ACT_010_service_started_runs_after_the_first_state_and_before_show_started()
    {
        var rig = Standard(serviceActions: [When(new ServiceStarted(), new Black())]);

        rig.Live();

        Assert.Equal(["= 1:1", "ServiceStarted", "= 1:1 Black", "ShowStarted 1", "SlideDisplayed 1:1"], rig.Take());
    }

    [Fact]
    public void ACT_011_ACT_012_show_started_and_ended_run_at_show_and_item_level_from_any_direction()
    {
        var a = WithShow(SongA, When(new ShowStarted(), new Clear()), When(new ShowEnded(), new Normal()));
        var rig = Standard(a, itemOneActions: [When(new ShowStarted(), new Black()), When(new ShowEnded(), new Logo())]);
        rig.Live(2);
        rig.Take();

        rig.Session.Previous(Operator); // into A at its last slide
        Assert.Equal(["ItemChanged 1:3", "SlideEnded 2:4", "ShowEnded 2", "= 1:3", "ShowStarted 1", "= 1:3 Black", "= 1:3 Clear", "SlideDisplayed 1:3"], rig.Take());

        rig.Session.NextItem(Operator);
        Assert.Equal(["ItemChanged 2:4", "SlideEnded 1:3", "ShowEnded 1", "= 1:3 Logo", "= 1:3", "= 2:4", "ShowStarted 2", "SlideDisplayed 2:4"], rig.Take());
    }

    [Fact]
    public void ACT_013_ACT_014_item_level_slide_triggers_fire_for_every_slide_of_the_item()
    {
        var rig = Standard(itemOneActions: [When(new SlideDisplayed(), new Black()), When(new SlideEnded(), new Normal())]);
        rig.Live();

        rig.Session.Next(Operator);
        rig.Session.Next(Operator);

        Assert.Equal(
            ["= 1:1", "ServiceStarted", "ShowStarted 1", "SlideDisplayed 1:1", "= 1:1 Black",
             "SlideEnded 1:1", "= 1:1", "= 1:2", "SlideDisplayed 1:2", "= 1:2 Black",
             "SlideEnded 1:2", "= 1:2", "= 1:3", "SlideDisplayed 1:3", "= 1:3 Black"],
            rig.Take());
    }

    [Fact]
    public void ACT_013_going_to_the_current_slide_fires_nothing()
    {
        var rig = Standard(WithSlide(SongA, 1, When(new SlideDisplayed(), new Black())));
        rig.Live();
        rig.Session.SetScreen(ScreenState.Normal, Operator);
        rig.Take();

        rig.GoTo(1, 1);
        rig.Session.GoToItem(It(1), Operator);

        Assert.Empty(rig.Take());
    }

    [Fact]
    public void ACT_015_a_slide_timer_expired_runs_only_while_that_slide_is_current_a_service_one_always()
    {
        var a = WithSlide(SongA, 2, When(Expired("Loop"), new Logo()));
        var rig = Standard(a,
            serviceActions: [When(new ServiceStarted(), new StartTimer { TimerName = "Loop" }), When(Expired("loop"), new Black())],
            timers: [Countdown("Loop", 3)]);
        rig.Live();
        rig.Take();

        rig.Pass(3); // on slide 1: only the Service's Action
        Assert.Equal(["TimerExpired Loop", "= 1:1 Black"], rig.Take());

        rig.Session.Next(Operator);
        rig.Session.SetScreen(ScreenState.Normal, Operator);
        rig.Session.StartTimer("Loop", Automation);
        rig.Take();
        rig.Pass(3); // on slide 2: Service first, then the slide (ACT-006)
        Assert.Equal(["TimerExpired Loop", "= 1:2 Black", "= 1:2 Logo"], rig.Take());
    }

    [Fact]
    public void ACT_016_audio_ended_runs_only_while_the_item_that_played_is_current_and_not_after_a_stop()
    {
        var a = WithShow(SongA with { Audio = Track("a.mp3") },
            When(new ShowStarted(), new StartAudio()), When(new AudioEnded(), new NextItem()));
        var rig = Standard(a);
        rig.Live();

        rig.Player.RunOut();
        rig.Session.ReportAudioEnded(AudioEndReason.ReachedEnd);
        Assert.Equal(R(2, 4), rig.Current);

        rig.Session.GoToItem(It(1), Automation); // plays again (ShowStarted), item 1 current
        rig.Session.StopAudio(Operator);
        rig.Session.ReportAudioEnded(AudioEndReason.ReachedEnd);
        Assert.Equal(R(1, 1), rig.Current);

        rig.Session.StartAudio(Operator);
        rig.Session.NextItem(Automation); // automation leaves; the song plays on (DEC-020)
        rig.Player.RunOut();
        rig.Session.ReportAudioEnded(AudioEndReason.ReachedEnd);
        Assert.Equal(R(2, 4), rig.Current); // not pulled on to item 3 (decision 7)
    }

    // ---- ACT-006: order across and within levels ---------------------------------------------------

    [Fact]
    public void ACT_006_actions_run_service_then_item_then_show_then_slide_in_list_order_within_a_level()
    {
        var a = WithSlide(WithShow(SongA, When(new ShowStarted(), new Logo())), 1,
            When(new SlideDisplayed(), new Normal()), When(new SlideDisplayed(), new Clear()));
        var rig = Standard(a,
            serviceActions: [When(new ServiceStarted(), new Black())],
            itemOneActions: [When(new ShowStarted(), new Clear()), When(new SlideDisplayed(), new Black())]);

        rig.Live();

        Assert.Equal(
            ["= 1:1", "ServiceStarted", "= 1:1 Black",
             "ShowStarted 1", "= 1:1 Clear", "= 1:1 Logo",
             "SlideDisplayed 1:1", "= 1:1 Black", "= 1:1", "= 1:1 Clear"],
            rig.Take());
    }

    // ---- ACT-005: steps finish their zero-delay Actions --------------------------------------------

    [Fact]
    public void ACT_005_slide_ended_black_is_on_before_the_new_slide_shows()
    {
        var rig = Standard(WithSlide(SongA, 1, When(new SlideEnded(), new Black())));
        rig.Live();
        rig.Take();

        rig.Session.Next(Operator);

        Assert.Equal(["SlideEnded 1:1", "= 1:1 Black", "= 1:2 Black", "SlideDisplayed 1:2"], rig.Take());
    }

    [Fact]
    public void ACT_005_AUD_022_show_ended_stop_audio_on_song_a_fades_it_and_song_b_cuts_the_fade()
    {
        var a = WithShow(SongA with { Audio = Track("a.mp3") }, When(new ShowStarted(), new StartAudio()), When(new ShowEnded(), new StopAudio()));
        var b = WithShow(SongB with { Audio = Track("b.mp3") }, When(new ShowStarted(), new StartAudio()));
        var rig = Standard(a, b);
        rig.Live();
        rig.Take();

        rig.Session.NextItem(Automation);

        Assert.Equal(
            ["ItemChanged 2:4", "SlideEnded 1:1", "ShowEnded 1", "fade", "= 2:4", "ShowStarted 2", "cut fading", "play media/audio/b.mp3 0-end", "SlideDisplayed 2:4"],
            rig.Take());
    }

    [Fact]
    public void ACT_005_a_move_inside_a_step_waits_for_the_move_and_the_rest_of_its_action_waits_with_it()
    {
        var rig = Standard(WithSlide(SongA, 2, When(new SlideDisplayed(), new Clear(), Go(3), new Logo())));
        rig.Live();
        rig.Take();

        rig.Session.Next(Operator);

        Assert.Equal(
            ["SlideEnded 1:1", "= 1:2", "SlideDisplayed 1:2", "= 1:2 Clear",
             "SlideEnded 1:2", "= 1:3 Clear", "SlideDisplayed 1:3", "= 1:3 Logo"],
            rig.Take());
    }

    // ---- ACT-020..033: commands do what the operator's do ------------------------------------------

    [Theory]
    [InlineData("next", 1, 2, 1, 3)]
    [InlineData("previous", 1, 2, 1, 1)]
    [InlineData("next item", 1, 2, 2, 4)]
    [InlineData("previous item", 2, 5, 1, 1)]
    [InlineData("go to slide", 1, 1, 3, 7)]
    [InlineData("go to item", 1, 1, 3, 6)]
    public void ACT_020_ACT_021_ACT_022_ACT_023_ACT_031_ACT_032_moves_go_where_the_operators_go(
        string command, int fromItem, int fromSlide, int item, int slide)
    {
        Command move = command switch
        {
            "next" => new NextSlide(),
            "previous" => new PreviousSlide(),
            "next item" => new NextItem(),
            "previous item" => new PreviousItem(),
            "go to slide" => Go(7, 3),
            _ => GoItem(3),
        };
        var rig = Standard(serviceActions: [When(new ServiceStarted(), move)]);

        rig.Live(fromItem, fromSlide);

        Assert.Equal(R(item, slide), rig.Current);
    }

    [Fact]
    public void ACT_026_ACT_027_ACT_028_ACT_033_LIVE_014_screen_commands_set_and_navigation_keeps_them()
    {
        var rig = Standard(
            WithSlide(SongA, 2, When(new SlideDisplayed(), new Black(), new Black())),
            serviceActions: [When(new ServiceStarted(), new Logo(), new NextSlide())]);

        rig.Live();
        Assert.Equal(ScreenState.Black, rig.State.Screen); // Logo, then Next kept it, then Black twice didn't toggle

        rig.Session.Next(Operator);
        Assert.Equal(ScreenState.Black, rig.State.Screen);
    }

    [Fact]
    public void ACT_029_ACT_030_TMR_012_start_and_stop_timer()
    {
        var rig = Standard(
            WithSlide(SongA, 2, When(new SlideDisplayed(), new StopTimer { TimerName = "Loop" })),
            serviceActions: [When(new ServiceStarted(), new StartTimer { TimerName = "Loop" })],
            timers: [Countdown("Loop", 300)]);

        rig.Live();
        Assert.Equal(TimerState.Running, rig.Session.Timers.Find("Loop")!.State);

        rig.Session.Next(Operator);
        Assert.Equal(TimerState.Stopped, rig.Session.Timers.Find("Loop")!.State);
    }

    [Fact]
    public void ACT_024_ACT_025_AUD_021_AUD_022_start_audio_only_at_the_first_slide_and_a_StopAudio_Action_fades()
    {
        var a = WithShow(SongA with { Audio = Track("a.mp3") }, When(new ShowStarted(), new StartAudio()));
        var b = WithShow(SongB, When(new ShowStarted(), new StopAudio()));
        var rig = Standard(a, b);
        rig.Live(1, 3); // entered at the last slide: no audio
        Assert.DoesNotContain(rig.Log, l => l.StartsWith("play", StringComparison.Ordinal));

        rig.Session.Previous(Operator);
        rig.Session.Previous(Operator);
        rig.Session.NextItem(Automation);
        rig.Session.PreviousItem(Automation); // entered at its first slide: plays
        Assert.Contains("play media/audio/a.mp3 0-end", rig.Take());

        rig.Session.NextItem(Automation); // B's ShowStarted fades A out
        Assert.Contains("fade", rig.Take());
    }

    [Fact]
    public void DEC_020_an_action_item_change_doesnt_stop_audio()
    {
        var a = WithSlide(WithShow(SongA with { Audio = Track("a.mp3") }, When(new ShowStarted(), new StartAudio())), 1,
            When(new SlideDisplayed(), new NextItem()));
        var rig = Standard(a);

        rig.Live();

        Assert.Equal(R(2, 4), rig.Current);
        Assert.DoesNotContain(rig.Log, l => l is "stop" or "fade");
        Assert.True(rig.Player.IsPlaying);
    }

    // ---- Decision 3: "within this Show" means the Action's own item --------------------------------

    [Fact]
    public void ACT_022_within_this_show_means_the_item_the_action_belongs_to_with_the_same_show_twice()
    {
        var a = WithSlide(SongA, 3, When(new SlideEnded(), Go(1)));
        var service = Of([Ref(1, a), Ref(2, a)]);
        var rig = new Rig(service, [a]).Live(1, 3);

        rig.Session.Next(Operator); // leaving item 1's slide 3 for item 2: its SlideEnded goes to item 1's slide 1

        Assert.Equal(R(1, 1), rig.Current);
    }

    [Fact]
    public void ACT_022_within_this_show_on_a_service_action_means_the_current_item()
    {
        var rig = Standard(serviceActions: [When(new ServiceStarted(), Go(5))]);

        rig.Live(2);

        Assert.Equal(R(2, 5), rig.Current);
    }

    // ---- Delays and cancellation (ACT-004, decisions 4 and 5) --------------------------------------

    [Fact]
    public void ACT_001_a_delayed_action_runs_at_its_due_time()
    {
        var rig = Standard(WithSlide(SongA, 1, After(8, new SlideDisplayed(), new NextSlide())));
        rig.Live();

        Assert.Equal(Start.AddSeconds(8), rig.Session.NextActionDue);
        rig.Clock.Advance(7.9);
        rig.Session.RunDueActions();
        Assert.Equal(R(1, 1), rig.Current);

        rig.Clock.Advance(0.1);
        rig.Session.RunDueActions();
        Assert.Equal(R(1, 2), rig.Current);
        Assert.Null(rig.Session.NextActionDue);
    }

    [Fact]
    public void ACT_004_a_slide_scoped_delay_is_cancelled_at_the_next_slide_change()
    {
        var rig = Standard(WithSlide(SongA, 1, After(8, new SlideDisplayed(), GoItem(4))));
        rig.Live();

        rig.Session.Next(Operator);
        rig.Pass(10);

        Assert.Equal(R(1, 2), rig.Current);
        Assert.Empty(rig.Session.PendingActions);
    }

    [Fact]
    public void ACT_004_a_show_scoped_delay_survives_slide_changes_and_is_cancelled_at_the_next_item_change()
    {
        var a = WithShow(SongA, After(5, new ShowStarted(), new Black()));
        var rig = Standard(a);
        rig.Live();

        rig.Session.Next(Operator);
        rig.Pass(5);
        Assert.Equal(ScreenState.Black, rig.State.Screen);

        rig.Session.SetScreen(ScreenState.Normal, Operator);
        rig.Session.GoToItem(It(1), Operator); // re-entered from slide 2: a slide change, not an item change
        rig.Session.NextItem(Operator);
        rig.Session.PreviousItem(Operator); // enters A again: a new delay
        rig.Session.NextItem(Operator); // leaves A: cancelled
        rig.Pass(10);
        Assert.Equal(ScreenState.Normal, rig.State.Screen);
    }

    [Fact]
    public void ACT_004_a_delay_started_during_a_move_belongs_to_the_slide_and_item_it_lands_on()
    {
        var a = WithShow(WithSlide(SongA, 1, After(2, new SlideEnded(), new Black())), After(4, new ShowEnded(), new Logo()));
        var rig = Standard(a);
        rig.Live();

        rig.Session.Next(Operator); // 1:1 ended: Black in 2 s, kept by the move that started it
        rig.Pass(2);
        Assert.Equal(ScreenState.Black, rig.State.Screen);

        rig.Session.NextItem(Operator); // A ended: Logo in 4 s, kept while item 2 stays current
        rig.Session.Next(Operator);
        rig.Pass(4);
        Assert.Equal(ScreenState.Logo, rig.State.Screen);

        rig.Session.SetScreen(ScreenState.Normal, Operator);
        rig.Session.PreviousItem(Operator);
        rig.Session.Next(Operator); // 1:1 ended: Black in 2 s
        rig.Session.Next(Operator); // the next slide change cancels it
        rig.Pass(3);
        Assert.Equal(ScreenState.Normal, rig.State.Screen);
    }

    [Fact]
    public void ACT_004_service_delays_survive_navigation_and_screen_and_refresh_cancel_nothing()
    {
        var rig = Standard(
            WithSlide(SongA, 1, After(5, new SlideDisplayed(), new Logo())),
            serviceActions: [After(5, new ServiceStarted(), GoItem(4))]);
        rig.Live();

        rig.Session.ToggleScreen(ScreenState.Black, Operator);
        rig.Session.ToggleScreen(ScreenState.Black, Operator);
        rig.Session.Refresh(rig.Service);
        Assert.Equal(2, rig.Session.PendingActions.Count);

        rig.Session.NextItem(Operator); // cancels the slide's, not the Service's
        Assert.Single(rig.Session.PendingActions);
        rig.Pass(5);
        Assert.Equal(R(4, 9), rig.Current);
    }

    [Fact]
    public void ACT_004_stop_presenting_cancels_every_pending_action()
    {
        var rig = Standard(
            WithShow(SongA, After(5, new ShowStarted(), new Black())),
            serviceActions: [After(5, new ServiceStarted(), GoItem(4))]);
        rig.Live();

        rig.Session.StopPresenting(Operator);
        Assert.Empty(rig.Session.PendingActions);
        Assert.Null(rig.Session.NextActionDue);

        rig.Session.StartPresenting(ServiceMode.Live, Operator); // new delays, from now
        rig.Pass(5);
        Assert.Equal(R(4, 9), rig.Current);
    }

    // ---- ACT-041, ACT-003, SAFE-006 ----------------------------------------------------------------

    [Fact]
    public void ACT_041_missing_slides_items_and_timers_do_nothing_and_the_rest_runs()
    {
        var rig = Standard(serviceActions:
        [
            When(new ServiceStarted(), Go(99), Go(99, 1), GoItem(99), new StartTimer { TimerName = "Nope" }, new StopTimer { TimerName = "Nope" }, new Black()),
        ]);

        rig.Live();

        Assert.Equal(R(1, 1), rig.Current);
        Assert.Equal(ScreenState.Black, rig.State.Screen);
        Assert.Empty(rig.Errors);
    }

    [Theory]
    [InlineData(ServiceMode.Live)]
    [InlineData(ServiceMode.Rehearse)]
    public void ACT_003_actions_run_the_same_in_rehearse_and_live(ServiceMode mode)
    {
        var rig = Standard(WithSlide(SongA, 1, After(3, new SlideDisplayed(), new NextSlide())), serviceActions: [When(new ServiceStarted(), new Black())]);

        rig.Live(mode: mode);
        rig.Pass(3);

        Assert.Equal(ScreenState.Black, rig.State.Screen);
        Assert.Equal(R(1, 2), rig.Current);
    }

    [Fact]
    public void SAFE_006_a_throwing_command_is_reported_and_the_rest_of_the_action_runs()
    {
        var a = SongA with { Audio = Track("a.mp3") };
        var service = Of([Ref(1, a)], When(new ServiceStarted(), new StartAudio(), new Black()));
        var rig = new Rig(service, [a], player: new ThrowingPlayer());

        rig.Live();

        Assert.IsType<InvalidOperationException>(Assert.Single(rig.Errors));
        Assert.Equal(ScreenState.Black, rig.State.Screen);
    }

    // ---- ACT-040: loop guard -----------------------------------------------------------------------

    /// <summary>A: ShowStarted → Next item; B: ShowStarted → Previous item. Loop: ServiceStarted starts it, expiry → Black.</summary>
    private static Rig Cycle() => Standard(
        WithShow(SongA, When(new ShowStarted(), new NextItem())),
        WithShow(SongB, When(new ShowStarted(), new PreviousItem())),
        serviceActions: [When(new ServiceStarted(), new StartTimer { TimerName = "Loop" }), When(Expired("Loop"), new Black())],
        timers: [Countdown("Loop", 5)]);

    [Fact]
    public void ACT_040_a_zero_delay_cycle_stops_at_the_21st_change_and_pauses_only_the_current_item()
    {
        var rig = Cycle();

        rig.Live();

        Assert.Equal(21, rig.Events.Count(e => e.Kind == Kind.SlideDisplayed)); // the first slide, then 20 changes
        Assert.Equal(R(1, 1), rig.Current);
        Assert.Equal(It(1), rig.State.ActionsPausedItemId);
        Assert.Empty(rig.Errors);

        rig.Take();
        rig.Pass(5); // Service-level Actions still run
        Assert.Equal(["TimerExpired Loop", "= 1:1 Black paused 1"], rig.Take());
    }

    [Fact]
    public void ACT_040_the_pause_ends_when_the_item_changes_and_the_guard_starts_again()
    {
        var rig = Cycle().Live();
        rig.Take();

        rig.Session.NextItem(Operator);

        Assert.Equal("= 2:4", rig.Log[3]); // the new item's state clears the pause
        Assert.Equal(21, rig.Events.Count(e => e.Kind == Kind.SlideDisplayed)); // the operator's change, then 20
        Assert.Equal(R(2, 4), rig.Current);
        Assert.Equal(It(2), rig.State.ActionsPausedItemId);
    }

    [Fact]
    public void ACT_040_an_eight_second_loop_never_trips()
    {
        var rig = Standard(notices: AutoAdvancing(Notices, 8));
        rig.Live(3);

        rig.Pass(600);

        Assert.Null(rig.State.ActionsPausedItemId);
        Assert.Equal(R(3, 6 + (600 / 8 % 3)), rig.Current);
    }

    [Fact]
    public void ACT_040_operator_input_empties_the_window()
    {
        var rig = Standard(notices: AutoAdvancing(Notices, 0.01));
        rig.Live(3);

        rig.Pass(0.15, 0.01); // 15 changes
        rig.Session.ToggleScreen(ScreenState.Black, Operator);
        rig.Session.ToggleScreen(ScreenState.Black, Operator);
        rig.Pass(0.2, 0.01); // 20 more, within the same second
        Assert.Null(rig.State.ActionsPausedItemId);

        rig.Pass(0.01, 0.01); // the 21st since the operator's key
        Assert.Equal(It(3), rig.State.ActionsPausedItemId);
        Assert.Empty(rig.Session.PendingActions);
    }

    /// <summary>Each slide goes on after <paramref name="seconds"/>; the last goes back to the first.</summary>
    private static Show AutoAdvancing(Show show, double seconds)
    {
        var last = show.Slides[^1].Id;
        return show with
        {
            Slides = [.. show.Slides.Select(s => s with
            {
                Actions = [After(seconds, new SlideDisplayed(), s.Id == last ? new GoToSlide { Target = new SlideTarget(show.Slides[0].Id) } : new NextSlide())],
            })],
        };
    }

    // ---- ACT-043: pending Actions ------------------------------------------------------------------

    [Fact]
    public void ACT_043_pending_actions_are_listed_soonest_first_with_their_first_command()
    {
        var rig = Standard(
            WithShow(WithSlide(SongA, 1, After(5, new SlideDisplayed(), new NextSlide())), After(3, new ShowStarted(), new Black(), new NextSlide())),
            serviceActions: [After(90, new ServiceStarted(), GoItem(4)), After(60, new ServiceStarted(), Go(9, 4)), After(70, new ServiceStarted(), new StartTimer { TimerName = "Loop" })]);

        rig.Live();

        Assert.Equal(
            [
                new PendingAction("Black", Start.AddSeconds(3)),
                new PendingAction("Next slide", Start.AddSeconds(5)),
                new PendingAction("Go to slide 1. S9", Start.AddSeconds(60)),
                new PendingAction("Start Timer Loop", Start.AddSeconds(70)),
                new PendingAction("Go to Show 4. Welcome", Start.AddSeconds(90)),
            ],
            rig.Session.PendingActions);
        Assert.Equal(rig.Session.PendingActions, rig.PendingChanges[^1]);

        rig.Pass(3); // Black runs, then its Next slide cancels the slide's own pending Next slide
        Assert.Equal(R(1, 2), rig.Current);
        Assert.Equal(["Go to slide 1. S9", "Start Timer Loop", "Go to Show 4. Welcome"], rig.Session.PendingActions.Select(p => p.Description));
    }

    // ---- AS-04: pre-service loop with countdown ----------------------------------------------------

    [Fact]
    public void AS_04_announcements_loop_every_8_seconds_and_the_countdown_jumps_to_welcome_at_ten()
    {
        var serviceStart = TimerListEditing.NewTimer("ServiceStart") with
        {
            Type = TimerType.CountdownToClockTime,
            Duration = null,
            TargetClockTime = new TimeOnly(10, 0),
        };
        var notices = AutoAdvancing(Notices, 8);
        var service = Of([Ref(1, notices), Ref(2, Welcome)], When(Expired("ServiceStart"), GoItem(2)));
        var rig = new Rig(service, [notices, Welcome], [serviceStart]);
        rig.Live();
        rig.Session.StartTimer("ServiceStart", Operator); // in the App the announcement slides start it (TMR-013)

        var visited = new List<int> { N(rig.Current.SlideId) };
        for (var s = 1; s <= 120; s++)
        {
            rig.Pass(1);
            if (N(rig.Current.SlideId) != visited[^1]) visited.Add(N(rig.Current.SlideId));
            var warning = rig.Session.Timers.Find("ServiceStart")!.IsWarning;
            Assert.Equal(s >= 60, warning);
            if (s < 120) Assert.Equal(It(1), rig.Current.ItemId);
        }

        Assert.Equal([6, 7, 8, 6, 7, 8, 6, 7, 8, 6, 7, 8, 6, 7, 8, 9], visited);
        Assert.Equal(R(2, 9), rig.Current);
        Assert.Null(rig.State.ActionsPausedItemId);
        Assert.Empty(rig.Session.PendingActions);
    }
}
