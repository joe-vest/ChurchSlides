using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using static ChurchSlides.Engine.CommandOrigin;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Which projectors are blank (PRJ-003, PRJ-004; C11.5 decisions 15 to 18).</summary>
public sealed class ProjectorDriverTests : IDisposable
{
    private readonly TestLibrary lib = new TestLibrary().With(Template(), Show(10, 1, 2), Service(1, new DateOnly(2026, 12, 6), Ref(100, 10)));
    private readonly PresentationSession session;
    private readonly ProjectorDriver driver = new();
    private readonly FakeProjector front = new("COM7");
    private readonly FakeProjector rear = new("COM8");

    public ProjectorDriverTests()
    {
        session = NewSession();
        foreach (var projector in new[] { front, rear })
        {
            projector.Set(ProjectorState.On);
            projector.StatusChanged += Update;
        }
        driver.Follow(session);
        Update();
    }

    public void Dispose() => lib.Dispose();

    private void Update() => driver.Update([front, rear]);

    private PresentationSession NewSession()
    {
        var loaded = LoadedLibrary.Load(lib.Library);
        return new PresentationSession(loaded.FindService(I<Service>(1))!, loaded.FindShow, () => loaded.Settings.Timers, e => throw e, new SystemClock());
    }

    private void Start(ServiceMode mode = ServiceMode.Live) => session.StartPresenting(mode, Operator);

    private void Screen(ScreenState screen) => session.SetScreen(screen, Operator);

    [Theory]
    [InlineData(ServiceMode.Live)]
    [InlineData(ServiceMode.Rehearse)]
    public void PRJ_003_Black_blanks_both_and_going_off_shows_the_picture(ServiceMode mode)
    {
        Start(mode);
        Assert.Empty(front.Asked);

        Screen(ScreenState.Black);
        Assert.True(driver.IsBlack);
        Assert.Equal([["Blank"], ["Blank"]], [front.Take(), rear.Take()]);

        session.Next(Operator); // moving on under Black asks for nothing
        Assert.Empty(front.Asked);

        Screen(ScreenState.Normal);
        Assert.Equal([["Picture"], ["Picture"]], [front.Take(), rear.Take()]);
    }

    [Fact]
    public void PRJ_003_Black_from_an_Action_blanks_too()
    {
        Start();

        session.ToggleScreen(ScreenState.Black, CommandOrigin.Automation);
        Assert.Equal(["Blank"], front.Take());
        session.SetScreen(ScreenState.Normal, CommandOrigin.Automation);
        Assert.Equal(["Picture"], front.Take());
    }

    [Fact]
    public void PRJ_003_Clear_and_Logo_do_not_blank_and_end_the_blank_of_Black()
    {
        Start();
        Screen(ScreenState.Clear);
        Screen(ScreenState.Logo);
        Assert.Empty(front.Asked);

        Screen(ScreenState.Black);
        Screen(ScreenState.Logo);
        Assert.Equal(["Blank", "Picture"], front.Take());
    }

    [Fact]
    public void PRJ_003_stopping_and_closing_the_Service_end_the_blank_of_Black_but_not_a_projectors_own()
    {
        driver.SetOwnBlank(rear, true);
        rear.Set(ProjectorState.Blank);
        Start();
        Screen(ScreenState.Black);
        front.Take();
        rear.Take();

        session.StopPresenting(Operator);
        Assert.Equal(["Picture"], front.Take());
        Assert.Equal(["Blank"], rear.Take());

        Start();
        Screen(ScreenState.Black);
        front.Take();
        driver.Follow(null);
        Assert.Equal(["Picture"], front.Take());
        Assert.False(driver.IsBlack);

        Screen(ScreenState.Normal);
        Screen(ScreenState.Black);
        Assert.Empty(front.Asked); // the session left behind isn't followed
    }

    [Fact]
    public void PRJ_004_a_projectors_own_blank_works_while_not_presenting_and_survives_Black()
    {
        driver.SetOwnBlank(rear, true);
        Assert.Equal(["Blank"], rear.Take());
        Assert.Empty(front.Asked);
        rear.Set(ProjectorState.Blank);

        Start();
        Screen(ScreenState.Black);
        Screen(ScreenState.Normal);

        Assert.Equal(["Blank", "Picture"], front.Take());
        Assert.Equal(["Blank", "Blank"], rear.Take());
        Assert.True(driver.HasOwnBlank(rear));

        driver.SetOwnBlank(rear, false);
        Assert.Equal(["Picture"], rear.Take());
    }

    [Fact]
    public void PRJ_004_the_own_blank_does_nothing_while_Black_is_on()
    {
        Start();
        Screen(ScreenState.Black);
        front.Take();

        driver.SetOwnBlank(front, true);

        Assert.Empty(front.Asked);
        Assert.False(driver.HasOwnBlank(front));
    }

    [Fact]
    public void PRJ_004_a_blank_found_at_the_start_or_made_with_the_remote_counts_as_its_own()
    {
        rear.Set(ProjectorState.Blank);
        Assert.True(driver.HasOwnBlank(rear));

        rear.Set(ProjectorState.On);
        Assert.False(driver.HasOwnBlank(rear));
        Assert.Empty(rear.Asked); // shown, never undone (decision 6)
    }

    [Fact]
    public void PRJ_003_a_late_answer_to_Black_is_not_taken_for_its_own_blank()
    {
        Start();
        Screen(ScreenState.Black);
        Screen(ScreenState.Normal);
        front.SetWhileChanging(ProjectorState.Blank); // the first Black came through; the picture is still wanted
        Assert.False(driver.HasOwnBlank(front));

        Screen(ScreenState.Black);
        front.Take();
        Screen(ScreenState.Normal);
        Assert.Equal(["Picture"], front.Take());
    }

    [Fact]
    public void PRJ_004_a_blank_that_failed_can_be_tried_again_and_a_lost_line_keeps_it()
    {
        driver.SetOwnBlank(front, true);
        front.Set(new ProjectorStatus(ProjectorState.Problem, "The projector didn't blank", ProjectorState.On));
        Assert.False(driver.HasOwnBlank(front));

        driver.SetOwnBlank(front, true);
        front.Set(ProjectorState.Blank);
        front.Set(new ProjectorStatus(ProjectorState.Problem, "The projector doesn't answer on COM7"));
        Assert.True(driver.HasOwnBlank(front));
    }

    [Fact]
    public void PRJ_003_a_projector_turned_on_while_Black_is_on_is_blanked()
    {
        front.Set(ProjectorState.Off);
        rear.Set(ProjectorState.Off);
        Start();
        Screen(ScreenState.Black);
        front.Take();
        rear.Take();

        driver.SetPower(front, true);
        Assert.Equal(["On", "Blank"], front.Take()); // kept by the connection while it warms up

        rear.Set(ProjectorState.WarmingUp); // by its own remote
        rear.Set(ProjectorState.On);
        Assert.Equal(["Blank"], rear.Take());

        rear.Set(ProjectorState.Blank);
        rear.Set(ProjectorState.On); // the remote brings the picture back during Black: not undone
        Assert.Empty(rear.Asked);
    }

    [Fact]
    public void PRJ_004_turning_off_clears_its_own_blank()
    {
        driver.SetOwnBlank(front, true);
        front.Set(ProjectorState.Blank);

        driver.SetPower(front, false);
        front.Set(ProjectorState.CoolingDown);

        Assert.False(driver.HasOwnBlank(front));
        Assert.Equal(["Blank", "Off"], front.Take());
    }

    [Fact]
    public void PRJ_003_a_projector_connected_or_taken_away_while_Black_is_on_follows_it()
    {
        Start();
        Screen(ScreenState.Black);
        front.Take();
        var added = new FakeProjector("COM9");

        driver.Update([rear, added]);

        Assert.Equal(["Blank"], added.Take());
        Assert.Equal(["Picture"], front.Take());
    }

    [Fact]
    public void PRJ_005_a_failing_projector_leaves_what_the_Output_is_told_unchanged()
    {
        Assert.Equal(Run(withProjectors: false), Run(withProjectors: true));

        List<string> Run(bool withProjectors)
        {
            var log = new List<string>();
            var loaded = LoadedLibrary.Load(lib.Library);
            var own = NewSession();
            using var output = new OutputDriver(own, new SlideModels(loaded), () => loaded.Settings, new LogSurface(log), new LogSurface([]), new LogSurface([]));
            var projectors = new ProjectorDriver();
            var broken = new FakeProjector();
            if (withProjectors)
            {
                projectors.Follow(own);
                projectors.Update([broken]);
            }
            own.StartPresenting(ServiceMode.Live, Operator);
            own.SetScreen(ScreenState.Black, Operator);
            broken.Set(new ProjectorStatus(ProjectorState.Problem, "The projector doesn't answer on COM7"));
            if (withProjectors)
                projectors.Update([broken]);
            own.Next(Operator);
            own.SetScreen(ScreenState.Normal, Operator);
            return log;
        }
    }

    private sealed class LogSurface(List<string> log) : IOutputSurface
    {
        public void Show(Domain.Resolution.RenderModel? slide, ScreenState screen, Transition transition) => log.Add($"{Slide(slide)} {screen}");

        public void Prepare(Domain.Resolution.RenderModel? next, Domain.Resolution.RenderModel? previous) { }

        public void ShowTimers(Timers.TimerValues timers) { }
    }
}
