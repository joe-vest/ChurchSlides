using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>The Timers a Service defines (C5.1a).</summary>
public class ServiceTimersTests
{
    private static TokenRun Timer(string name) => Tok(new TimerToken { Name = name });

    private static Show ShowWith(int n, params string[] timers) =>
        ShowOf([.. timers.Select((t, i) => SlideOf(i + 1, Box(Rich(Timer(t)))))]) with { Id = I<Show>(n) };

    private static ShowReferenceItem Ref(int item, int show) => new() { Id = I<ServiceItem>(item), ShowId = I<Show>(show) };

    // Item 1: Loop, ghost | item 2: loop again | item 3: Sermon
    private static readonly Show[] Shows = [ShowWith(1, "loop", "Ghost"), ShowWith(2, "LOOP"), ShowWith(3, "Sermon")];

    private static Show? Find(Id<Show> id) => Shows.FirstOrDefault(s => s.Id == id);

    private static Service Of(params CountdownTimer[] timers) => new()
    {
        Id = I<Service>(1),
        Name = "Sunday",
        Date = new DateOnly(2026, 12, 6),
        Items = [Ref(1, 1), Ref(2, 2), Ref(3, 3)],
        Timers = [.. timers],
    };

    private static Service WithOne() => Of(ServiceTimers.NewTimer("Loop"));

    [Fact]
    public void TMR_001_rows_list_the_defined_timers_then_the_undefined_ones_used_with_where()
    {
        var rows = ServiceTimers.Rows(Of(ServiceTimers.NewTimer("Spare"), ServiceTimers.NewTimer("Loop")), Find);

        Assert.Equal(["Spare", "Loop", "Ghost", "Sermon"], rows.Select(r => r.Name));
        Assert.Equal([true, true, false, false], rows.Select(r => r.IsDefined));
        Assert.False(rows[0].IsUsed);
        Assert.Equal([I<ServiceItem>(1), I<ServiceItem>(2)], rows[1].UsedIn.ToArray());
        Assert.Equal([I<ServiceItem>(3)], rows[3].UsedIn.ToArray());
    }

    [Fact]
    public void TMR_006_TMR_013_a_new_timer_is_a_five_minute_countdown_with_a_red_warning_that_starts_when_displayed()
    {
        var timer = Assert.Single(ServiceTimers.Define(Of(), "Sermon").Timers);

        Assert.Equal(
            new CountdownTimer
            {
                Name = "Sermon",
                Type = TimerType.CountdownDuration,
                Duration = TimeSpan.FromMinutes(5),
                EndBehavior = TimerEndBehavior.HoldAtZero,
                WarningThresholdSeconds = 60,
                WarningColorHex = "#FF0000",
                AutoStartOnDisplay = true,
            },
            timer);
    }

    [Theory]
    [InlineData("Service Start")]
    [InlineData("")]
    [InlineData("a-b")]
    public void TMR_001_add_refuses_an_invalid_name(string name)
    {
        var service = Of();

        var result = ServiceTimers.Add(service, name);

        Assert.Equal(ServiceTimers.BadNameReason, result.RefusedReason);
        Assert.Same(service, result.Service);
    }

    [Fact]
    public void TMR_001_add_refuses_a_name_taken_ignoring_case()
    {
        var service = WithOne();

        var result = ServiceTimers.Add(service, "LOOP");

        Assert.Equal(ServiceTimers.DuplicateReason("Loop"), result.RefusedReason);
        Assert.Same(service, result.Service);
        Assert.Same(service, ServiceTimers.Define(service, "loop"));
    }

    [Fact]
    public void TMR_001_add_trims_and_appends()
    {
        var result = ServiceTimers.Add(WithOne(), " Sermon ");

        Assert.True(result.Succeeded);
        Assert.Equal(["Loop", "Sermon"], result.Service.Timers.Select(t => t.Name));
    }

    [Fact]
    public void TMR_001_remove_is_refused_while_a_slide_uses_the_timer()
    {
        var service = Of(ServiceTimers.NewTimer("Loop"), ServiceTimers.NewTimer("Spare"));

        Assert.Same(service, ServiceTimers.Remove(service, "loop", Find));
        Assert.Same(service, ServiceTimers.Remove(service, "nobody", Find));
        Assert.Equal(["Loop"], ServiceTimers.Remove(service, "spare", Find).Timers.Select(t => t.Name));
    }

    [Fact]
    public void TMR_002_changing_the_type_keeps_the_other_value_and_fills_a_missing_one()
    {
        var clock = ServiceTimers.SetType(WithOne(), "loop", TimerType.CountdownToClockTime);

        Assert.Equal(new TimeOnly(10, 0), clock.Timers[0].TargetClockTime);
        Assert.Equal(TimeSpan.FromMinutes(5), clock.Timers[0].Duration);

        var targeted = ServiceTimers.SetTarget(clock, "Loop", new TimeOnly(18, 30));
        var back = ServiceTimers.SetType(targeted, "Loop", TimerType.CountdownDuration);

        Assert.Equal(new TimeOnly(18, 30), back.Timers[0].TargetClockTime);
        Assert.Equal(TimeSpan.FromMinutes(5), back.Timers[0].Duration);
    }

    [Fact]
    public void TMR_005_TMR_006_TMR_013_each_setter_changes_its_value()
    {
        var service = ServiceTimers.SetDuration(WithOne(), "Loop", TimeSpan.FromMinutes(2));
        service = ServiceTimers.SetEndBehavior(service, "Loop", TimerEndBehavior.ContinueNegative);
        service = ServiceTimers.SetWarning(service, "Loop", 30, null);
        service = ServiceTimers.SetAutoStart(service, "Loop", false);

        var timer = service.Timers[0];
        Assert.Equal(TimeSpan.FromMinutes(2), timer.Duration);
        Assert.Equal(TimerEndBehavior.ContinueNegative, timer.EndBehavior);
        Assert.Equal(30, timer.WarningThresholdSeconds);
        Assert.Null(timer.WarningColorHex);
        Assert.False(timer.AutoStartOnDisplay);
    }

    [Fact]
    public void TMR_001_a_setter_that_changes_nothing_returns_the_same_service()
    {
        var service = WithOne();

        Assert.Same(service, ServiceTimers.SetDuration(service, "Loop", TimeSpan.FromMinutes(5)));
        Assert.Same(service, ServiceTimers.SetWarning(service, "Loop", 60, "#FF0000"));
        Assert.Same(service, ServiceTimers.SetAutoStart(service, "nobody", false));
    }

    [Fact]
    public void TMR_013_a_slides_timer_names_are_listed_once_each()
    {
        var slide = SlideOf(1, Box(Rich(Timer("Loop"))), Box(Rich(Timer("loop")), id: 2), Box(Rich(Timer("Other")), id: 3));

        Assert.Equal(["Loop", "Other"], ServiceTimers.NamesOn(slide));
    }

    [Fact]
    public void TMR_010_a_resolved_timer_run_carries_the_width_to_reserve()
    {
        var show = ShowWith(1, "Loop");

        var model = SlideResolver.Resolve(show.Slides[0], Ctx(show, Set([Tpl(1)], libraryDefault: I<Template>(1)), WithOne()));

        Assert.Equal("0:00", Assert.IsType<RenderTimerRun>(model.TextBoxes[0].Paragraphs[0].Runs[0]).Reserve);
    }
}
