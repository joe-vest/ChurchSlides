using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.Projectors.Tests;

/// <summary>One projector's rules (PRJ-002, PRJ-005; C11.5 decisions 2 to 9), stepped by hand on a fake clock.</summary>
public sealed class ProjectorLinkTests
{
    private readonly FakeClock clock = new();
    private readonly FakeProjector projector;
    private readonly ProjectorLink link;
    private readonly List<ProjectorState> states = [];
    private readonly List<string> log = [];
    private TimeSpan wait;

    public ProjectorLinkTests()
    {
        projector = new FakeProjector(clock);
        link = new ProjectorLink("COM7", () => projector, clock, log.Add);
        link.StatusChanged += () => states.Add(link.Status.State);
    }

    private ProjectorState State => link.Status.State;

    /// <summary>Works, as the link's thread does, until there is something to wait for.</summary>
    private void Work()
    {
        for (var i = 0; (wait = link.Step()) <= TimeSpan.Zero; i++)
            Assert.True(i < 50, "The link never waits.");
    }

    /// <summary>Works through the next <paramref name="seconds"/>.</summary>
    private void Run(double seconds)
    {
        var end = clock.Now + TimeSpan.FromSeconds(seconds);
        Work();
        while (clock.Now + wait <= end)
        {
            clock.Now += wait;
            Work();
        }
        if (clock.Now < end)
            clock.Now = end;
    }

    private void Start(bool on)
    {
        projector.Power = on;
        Work();
        projector.Sent.Clear();
        states.Clear();
    }

    [Theory]
    [InlineData(false, false, ProjectorState.Off)]
    [InlineData(true, false, ProjectorState.On)]
    [InlineData(true, true, ProjectorState.Blank)]
    public void PRJ_002_the_first_answer_gives_the_state(bool on, bool blank, ProjectorState expected)
    {
        (projector.Power, projector.Blank, projector.Dribbles) = (on, blank, true);
        Assert.Equal(ProjectorState.Connecting, State);

        Work();

        Assert.Equal(expected, State);
        Assert.Empty(projector.Commands); // asking changes nothing
    }

    [Fact]
    public void PRJ_002_an_echoed_question_means_off_and_it_can_be_turned_on()
    {
        projector.EchoesWhenOff = true;
        Start(on: false);
        Assert.Equal(ProjectorState.Off, State);

        link.SetPower(true);
        Run(12);

        Assert.Equal(ProjectorState.On, State);
        Assert.Equal(["(PWR1)"], projector.Commands);
    }

    [Fact]
    public void PRJ_002_turning_on_warms_up_sends_nothing_for_10_seconds_then_asks_every_2()
    {
        Start(on: false);
        projector.PowerTakes = TimeSpan.FromSeconds(15);

        link.SetPower(true);
        Work();
        Assert.Equal(ProjectorState.WarmingUp, State);
        var sentAt = projector.Sent[0].At;
        Run(30);

        Assert.Equal(ProjectorState.On, State);
        Assert.Equal([ProjectorState.WarmingUp, ProjectorState.On], states);
        Assert.InRange(projector.Sent[1].At - sentAt, 10, 10.5);
        Assert.InRange(projector.Sent[2].At - projector.Sent[1].At, 2, 2.5);
        Assert.Equal(["(PWR1)"], projector.Commands);
    }

    [Fact]
    public void PRJ_002_turning_off_cools_down()
    {
        Start(on: true);
        projector.PowerTakes = TimeSpan.FromSeconds(5);

        link.SetPower(false);
        Run(12);

        Assert.Equal([ProjectorState.CoolingDown, ProjectorState.Off], states);
    }

    [Fact]
    public void PRJ_002_silence_while_cooling_down_is_no_problem()
    {
        Start(on: true);

        link.SetPower(false);
        Work();
        projector.IsSilent = true;
        Run(40);
        Assert.Equal(ProjectorState.CoolingDown, State);
        projector.IsSilent = false;
        Run(5);

        Assert.Equal([ProjectorState.CoolingDown, ProjectorState.Off], states);
    }

    [Fact]
    public void PRJ_002_a_refused_command_is_tried_once_more_after_the_waiting_time()
    {
        Start(on: false);
        projector.Refusals = 1;

        link.SetPower(true);
        Work();
        Assert.Equal(ProjectorState.WarmingUp, State);
        Run(25);

        Assert.Equal(ProjectorState.On, State);
        Assert.Equal(["(PWR1)", "(PWR1)"], projector.Commands);
        Assert.InRange(projector.Sent[1].At - projector.Sent[0].At, 10, 10.5);
    }

    [Fact]
    public void PRJ_002_a_command_refused_twice_is_a_problem_until_the_next_one()
    {
        Start(on: false);
        projector.Refusals = 2;

        link.SetPower(true);
        Run(60);

        Assert.Equal(ProjectorState.Problem, State);
        Assert.Equal("The projector refused to turn on", link.Status.Problem);
        Assert.Equal(2, projector.Commands.Count());

        link.SetPower(true);
        Run(25);
        Assert.Equal(ProjectorState.On, State);
    }

    [Fact]
    public void PRJ_002_60_seconds_without_the_new_state_is_a_problem()
    {
        Start(on: false);
        projector.IgnoresCommands = true;

        link.SetPower(true);
        Run(58);
        Assert.Equal(ProjectorState.WarmingUp, State);
        Run(5);
        Assert.Equal(ProjectorState.Problem, State);
        Assert.Equal("The projector didn't turn on", link.Status.Problem);
        Run(60);
        Assert.Equal(ProjectorState.Problem, State); // it doesn't go away by itself

        projector.Power = true; // someone used its remote
        Run(11);
        Assert.Equal(ProjectorState.On, State);
    }

    [Fact]
    public void PRJ_002_the_state_is_asked_every_10_seconds_and_a_change_by_its_own_remote_is_shown_not_undone()
    {
        Start(on: true);
        link.SetBlank(true);
        Work();
        Assert.Equal(ProjectorState.Blank, State);
        projector.Sent.Clear();

        projector.Blank = false;
        Run(11);
        Assert.Equal(ProjectorState.On, State);
        projector.Power = false;
        Run(10);
        Assert.Equal(ProjectorState.Off, State);
        Run(60);

        Assert.Empty(projector.Commands);
        Assert.InRange(projector.Sent.Count(s => s.Frame == "(PWR?)"), 7, 9);
    }

    [Fact]
    public void PRJ_004_blank_is_black_and_show_picture_brings_it_back()
    {
        Start(on: true);

        link.SetBlank(true);
        Work();
        Assert.Equal(ProjectorState.Blank, State);
        link.SetBlank(false);
        Work();

        Assert.Equal(ProjectorState.On, State);
        Assert.Equal(["(BSS3)", "(BLK1)", "(BLK0)"], projector.Commands);
    }

    [Fact]
    public void PRJ_003_only_the_last_wish_is_sent()
    {
        Start(on: true);

        link.SetBlank(true);
        link.SetBlank(false);
        link.SetBlank(true);
        Work();

        Assert.Equal(["(BSS3)", "(BLK1)"], projector.Commands);

        projector.Sent.Clear();
        link.SetBlank(false);
        link.SetBlank(true);
        Work();
        Assert.Empty(projector.Commands);
        Assert.Equal(ProjectorState.Blank, State);
    }

    [Fact]
    public void PRJ_003_Black_on_off_and_on_quickly_leaves_the_projector_following_Black()
    {
        Start(on: true);
        var service = new Service { Id = Id<Service>.New(), Name = "Sunday", Date = new DateOnly(2026, 12, 27) };
        var session = new PresentationSession(service, _ => null, () => [], e => throw e, clock);
        var driver = new ProjectorDriver();
        driver.Follow(session);
        driver.Update([link]);
        link.StatusChanged += () => driver.Update([link]);
        session.StartPresenting(ServiceMode.Live, CommandOrigin.Operator);

        void Black() => session.ToggleScreen(ScreenState.Black, CommandOrigin.Operator);
        Black();
        Black();
        Black();
        Work();
        Assert.Equal(["(BSS3)", "(BLK1)"], projector.Commands);

        Black();
        Work();
        Assert.Equal(ProjectorState.On, State);
        Assert.False(driver.HasOwnBlank(link));

        Black();
        Work();
        session.StopPresenting(CommandOrigin.Operator);
        Work();
        Assert.Equal(ProjectorState.On, State);
    }

    [Fact]
    public void PRJ_003_a_blank_asked_for_while_warming_up_comes_after_it_and_one_for_a_projector_that_is_off_is_dropped()
    {
        Start(on: false);
        link.SetBlank(true);
        Run(11);
        Assert.Empty(projector.Commands);

        link.SetPower(true);
        Work();
        link.SetBlank(true);
        Run(15);

        Assert.Equal(ProjectorState.Blank, State);
        Assert.Equal(["(PWR1)", "(BSS3)", "(BLK1)"], projector.Commands);
    }

    [Fact]
    public void PRJ_004_a_blank_that_does_not_happen_is_tried_once_more_then_a_problem()
    {
        Start(on: true);
        projector.IgnoresCommands = true;

        link.SetBlank(true);
        Run(30);

        Assert.Equal(ProjectorState.Problem, State);
        Assert.Equal("The projector didn't blank", link.Status.Problem);
        Assert.Equal(2, projector.Commands.Count(c => c == "(BLK1)"));
        Assert.Equal(ProjectorState.On, link.Status.Known); // it answers, so Blank can be tried again (C11.5b)
        Assert.False(link.IsBlankChanging);
    }

    [Fact]
    public void PRJ_004_a_blank_is_changing_until_the_projector_says_so_and_through_a_test()
    {
        Start(on: true);
        Assert.False(link.IsBlankChanging);

        link.SetBlank(true);
        Assert.True(link.IsBlankChanging);
        Work();
        Assert.False(link.IsBlankChanging);
        link.SetBlank(false);
        Work();

        link.Test();
        Run(2);
        Assert.Equal(ProjectorState.Blank, State);
        Assert.True(link.IsBlankChanging);
        Run(3);
        Assert.Equal(ProjectorState.On, State);
        Assert.False(link.IsBlankChanging);
    }

    [Fact]
    public void PRJ_001_test_blanks_a_projector_that_is_on_for_3_seconds()
    {
        Start(on: true);

        link.Test();
        Work();
        Assert.Equal(ProjectorState.Blank, State);
        Run(2);
        Assert.Equal(ProjectorState.Blank, State);
        Run(1.5);

        Assert.Equal(ProjectorState.On, State);
        Assert.Equal([ProjectorState.Blank, ProjectorState.On], states);
    }

    [Fact]
    public void PRJ_001_test_only_asks_a_projector_that_is_off()
    {
        Start(on: false);

        link.Test();
        Work();

        Assert.Equal(["(PWR?)"], projector.Sent.Select(s => s.Frame));
    }

    [Fact]
    public void PRJ_003_a_blank_asked_for_during_a_test_stays()
    {
        Start(on: true);
        link.Test();
        Work();

        link.SetBlank(true);
        Run(15);

        Assert.Equal(ProjectorState.Blank, State);
    }

    [Fact]
    public void PRJ_005_a_port_that_cannot_be_opened_is_a_problem_with_a_reason_and_is_tried_less_and_less_often()
    {
        projector.OpenFails = new UnauthorizedAccessException();
        Work();
        Assert.Equal(new ProjectorStatus(ProjectorState.Problem, "COM7 is in use by another program"), link.Status);
        Assert.Equal(5, wait.TotalSeconds);
        clock.Now += wait;
        projector.OpenFails = new FileNotFoundException();
        Work();
        Assert.Equal("This computer has no COM7. Is the adapter connected?", link.Status.Problem);
        Assert.Equal(10, wait.TotalSeconds);
        clock.Now += wait;
        projector.OpenFails = new IOException();
        Work();
        Assert.Equal("COM7 doesn't connect. Is the projector's adapter on?", link.Status.Problem);
        Assert.Equal(30, wait.TotalSeconds);
        clock.Now += wait;
        Work();
        Assert.Equal(30, wait.TotalSeconds);

        projector.OpenFails = null;
        clock.Now += wait;
        Work();
        Assert.Equal(ProjectorState.Off, State);
    }

    [Fact]
    public void PRJ_005_a_dropped_line_reconnects_and_the_blank_still_wanted_is_sent()
    {
        Start(on: true);
        projector.IsUnplugged = true;
        link.SetBlank(true);
        link.SetPower(false);
        Work();
        Assert.Equal(ProjectorState.Problem, State);
        Assert.False(projector.IsOpen);

        projector.IsUnplugged = false;
        Run(6);

        Assert.Equal(ProjectorState.Blank, State); // a late Turn off could darken a service: it is dropped
        Assert.DoesNotContain("(PWR0)", projector.Commands);
    }

    [Fact]
    public void PRJ_005_a_projector_that_never_answers_is_a_problem_and_test_tries_again_at_once()
    {
        projector.IsSilent = true;
        Run(6);
        Assert.Equal(new ProjectorStatus(ProjectorState.Problem, "The projector doesn't answer on COM7"), link.Status);
        Assert.Null(link.Status.Known);

        projector.IsSilent = false;
        link.Test();
        Work();
        Assert.Equal(ProjectorState.Off, State);
    }

    [Fact]
    public void PRJ_005_a_clock_set_back_does_not_hold_up_reconnecting_or_asking()
    {
        projector.OpenFails = new IOException();
        Work();
        projector.OpenFails = null;
        clock.Now -= TimeSpan.FromHours(1); // Windows corrected the time

        Run(31);
        Assert.Equal(ProjectorState.Off, State);

        projector.Power = true;
        clock.Now -= TimeSpan.FromHours(1);
        Run(11);
        Assert.Equal(ProjectorState.On, State);
    }

    [Fact]
    public void PRJ_005_only_changes_are_logged()
    {
        projector.OpenFails = new IOException();
        Run(300);

        Assert.Single(log);
        Assert.Contains("COM7", log[0]);
    }
}
