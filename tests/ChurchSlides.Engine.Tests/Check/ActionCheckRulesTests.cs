using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Check;
using static ChurchSlides.Engine.Tests.Check.CheckFixture;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests.Check;

public class ActionCheckRulesTests
{
    private static readonly LibrarySettings WithTimer = Settings() with
    {
        Timers = [new CountdownTimer { Name = "Start", Type = TimerType.CountdownDuration, Duration = TimeSpan.FromMinutes(5) }],
    };

    private static IReadOnlyList<CheckWarning> Targets(Service service, params Show[] shows) =>
        Run(Input(service, WithTimer, shows), CheckRules.ActionTarget);

    [Fact]
    public void ACT_041_GoToSlide_to_a_deleted_slide_on_a_Slide()
    {
        var song = WithSlideActions(Song(10, 1, 2), 1, OnDisplayed(GoTo(9)));

        var w = Assert.Single(Targets(Service(1, Day, Ref(100, 10)), song));

        Assert.Equal("1. Show 10, slide 1 (S1): an Action goes to a slide that no longer exists.", w.Message);
        Assert.Equal((I<ServiceItem>(100), I<Slide>(1)), (w.ItemId!.Value, w.SlideId!.Value));
    }

    [Fact]
    public void ACT_041_GoToSlide_to_an_existing_slide_is_quiet()
    {
        var song = WithSlideActions(Song(10, 1, 2), 1, OnDisplayed(GoTo(2)), OnDisplayed(GoTo(1, item: 101)));

        Assert.Empty(Targets(Service(1, Day, Ref(100, 10), Ref(101, 10)), song));
    }

    [Fact]
    public void ACT_041_GoToItem_to_a_removed_Show_on_a_Service_Item()
    {
        var item = Ref(100, 10) with
        {
            Actions = [new TriggeredAction { Trigger = new ShowEnded(), Commands = [new GoToItem { ItemId = I<ServiceItem>(555) }] }],
        };

        var w = Assert.Single(Targets(Service(1, Day, item), Song(10, 1)));

        Assert.Equal("1. Show 10: an Action goes to a Show that isn't in the Service.", w.Message);
        Assert.Equal(I<ServiceItem>(100), w.ItemId);
        Assert.Null(w.SlideId);
    }

    [Fact]
    public void ACT_041_Start_Timer_with_an_unknown_name_on_a_Show()
    {
        var song = Song(10, 1) with
        {
            Actions =
            [
                new TriggeredAction { Trigger = new ShowStarted(), Commands = [new StartTimer { TimerName = "Nope" }, new StartTimer { TimerName = "start" }] },
            ],
        };

        var w = Assert.Single(Targets(Service(1, Day, Ref(100, 10)), song));

        Assert.Equal("1. Show 10: an Action starts Timer Nope, which isn't defined.", w.Message);
        Assert.Equal($"{I<ServiceItem>(100)}/show>timer:nope", w.Target);
    }

    [Fact]
    public void ACT_041_TimerExpired_trigger_with_an_unknown_name_on_the_Service()
    {
        var service = Service(1, Day, Ref(100, 10)) with
        {
            Actions = [new TriggeredAction { Trigger = new TimerExpired { TimerName = "Gone" }, Commands = [new Black()] }],
        };

        var w = Assert.Single(Targets(service, Song(10, 1)));

        Assert.Equal("Service: an Action waits for Timer Gone, which isn't defined.", w.Message);
        Assert.Null(w.ItemId);
    }

    [Fact]
    public void ACT_040_two_slides_that_go_to_each_other_with_no_delay()
    {
        var song = WithSlideActions(WithSlideActions(Song(10, 1, 2, 3), 2, OnDisplayed(GoTo(3))), 3, OnDisplayed(GoTo(2)));

        var w = Assert.Single(Run(Input(Service(1, Day, Ref(100, 10)), song), CheckRules.ActionCycle));

        Assert.Equal("1. Show 10, slide 2 (S2): Actions with no delay change slides in a loop (2 slides), which the loop guard would stop.", w.Message);
        Assert.Equal($"{I<ServiceItem>(100)}/{I<Slide>(2)},{I<ServiceItem>(100)}/{I<Slide>(3)}", w.Target);
        Assert.Equal(I<Slide>(2), w.SlideId);
    }

    [Fact]
    public void ACT_040_a_loop_across_two_Shows_is_found()
    {
        var a = WithSlideActions(Song(10, 1), 1, OnDisplayed(new NextItem()));
        var b = WithSlideActions(Song(11, 2), 2, OnDisplayed(new PreviousItem()));

        Assert.Single(Run(Input(Service(1, Day, Ref(100, 10), Ref(101, 11)), a, b), CheckRules.ActionCycle));
    }

    [Fact]
    public void ACT_040_Next_slide_with_no_delay_on_every_slide_stops_at_the_end()
    {
        var item = Ref(100, 10) with
        {
            Actions = [OnDisplayed(new NextSlide())],
        };

        Assert.Empty(Run(Input(Service(1, Day, item, Ref(101, 11)), Song(10, 1, 2, 3), Song(11, 4, 5)), CheckRules.ActionCycle));
    }

    [Fact]
    public void ACT_040_a_Show_started_jump_to_a_slide_that_has_no_Action_is_no_cycle()
    {
        var song = WithSlideActions(Song(10, 1, 2), 2, OnDisplayed(GoTo(1))) with
        {
            Actions = [new TriggeredAction { Trigger = new ShowStarted(), Commands = [GoTo(2)] }],
        };

        Assert.Empty(Run(Input(Service(1, Day, Ref(100, 10)), song), CheckRules.ActionCycle));
    }

    [Fact]
    public void ACT_040_a_delayed_Action_in_a_loop_is_not_reported()
    {
        var song = WithSlideActions(WithSlideActions(Song(10, 1, 2), 1, OnDisplayed(GoTo(2))), 2, OnDisplayed(GoTo(1), delaySeconds: 5));

        Assert.Empty(Run(Input(Service(1, Day, Ref(100, 10)), song), CheckRules.ActionCycle));
    }

    [Fact]
    public void ACT_040_only_the_first_move_of_an_Action_counts()
    {
        var action = new TriggeredAction { Trigger = new SlideDisplayed(), Commands = [new Black(), GoTo(2), GoTo(1)] };
        var song = WithSlideActions(WithSlideActions(Song(10, 1, 2), 1, action), 2, OnDisplayed(GoTo(1)));

        Assert.Single(Run(Input(Service(1, Day, Ref(100, 10)), song), CheckRules.ActionCycle));
    }
}
