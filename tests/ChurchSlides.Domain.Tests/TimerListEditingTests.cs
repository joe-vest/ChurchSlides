using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>The Library's Timers (C5.1c decisions 1, 3 and 4).</summary>
public class TimerListEditingTests
{
    private static TokenRun Timer(string name) => Tok(new TimerToken { Name = name });

    private static Show ShowWith(int n, string title, params string[] timers) =>
        ShowOf([.. timers.Select((t, i) => SlideOf(i + 1, Box(Rich(Timer(t)))))]) with { Id = I<Show>(n), Title = title };

    // Show 1 "Welcome": loop, Ghost | Show 2 "Countdown loop": LOOP | Show 3 "Sermon": Sermon
    private static readonly Show[] Shows = [ShowWith(1, "Welcome", "loop", "Ghost"), ShowWith(2, "Countdown loop", "LOOP"), ShowWith(3, "Sermon", "Sermon")];

    private static LibrarySettings Of(params CountdownTimer[] timers) => new() { Timers = [.. timers] };

    private static LibrarySettings WithOne() => Of(TimerListEditing.NewTimer("Loop"));

    [Fact]
    public void TMR_001_rows_list_the_library_timers_A_to_Z_with_the_shows_that_use_each()
    {
        var rows = TimerListEditing.Rows(Of(TimerListEditing.NewTimer("Spare"), TimerListEditing.NewTimer("Loop")), Shows);

        Assert.Equal(["Loop", "Spare"], rows.Select(r => r.Name));
        Assert.Equal([I<Show>(1), I<Show>(2)], rows[0].UsedIn.ToArray());
        Assert.True(rows[0].IsUsed);
        Assert.False(rows[1].IsUsed);
        Assert.Equal("Loop", rows[0].Timer.Name);
    }

    [Fact]
    public void TMR_006_TMR_013_a_new_timer_is_a_five_minute_countdown_with_a_red_warning_that_starts_when_displayed()
    {
        var timer = Assert.Single(TimerListEditing.Add(Of(), "Sermon").Settings.Timers);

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
        var settings = Of();

        var result = TimerListEditing.Add(settings, name);

        Assert.Equal(TimerListEditing.BadNameReason, result.RefusedReason);
        Assert.Same(settings, result.Settings);
    }

    [Fact]
    public void TMR_001_add_refuses_a_name_taken_ignoring_case()
    {
        var settings = WithOne();

        var result = TimerListEditing.Add(settings, "LOOP");

        Assert.Equal(TimerListEditing.DuplicateReason("Loop"), result.RefusedReason);
        Assert.Same(settings, result.Settings);
    }

    [Fact]
    public void TMR_001_add_trims_and_appends()
    {
        var result = TimerListEditing.Add(WithOne(), " Sermon ");

        Assert.True(result.Succeeded);
        Assert.Equal(["Loop", "Sermon"], result.Settings.Timers.Select(t => t.Name));
    }

    [Fact]
    public void TMR_001_remove_drops_a_timer_even_when_shows_use_it()
    {
        var settings = Of(TimerListEditing.NewTimer("Loop"), TimerListEditing.NewTimer("Spare"));

        Assert.Equal(["Spare"], TimerListEditing.Remove(settings, "loop").Timers.Select(t => t.Name));
        Assert.Same(settings, TimerListEditing.Remove(settings, "nobody"));
    }

    [Fact]
    public void TMR_002_changing_the_type_keeps_the_other_value_and_fills_a_missing_one()
    {
        var clock = TimerListEditing.SetType(WithOne(), "loop", TimerType.CountdownToClockTime);

        Assert.Equal(new TimeOnly(10, 0), clock.Timers[0].TargetClockTime);
        Assert.Equal(TimeSpan.FromMinutes(5), clock.Timers[0].Duration);

        var targeted = TimerListEditing.SetTarget(clock, "Loop", new TimeOnly(18, 30));
        var back = TimerListEditing.SetType(targeted, "Loop", TimerType.CountdownDuration);

        Assert.Equal(new TimeOnly(18, 30), back.Timers[0].TargetClockTime);
        Assert.Equal(TimeSpan.FromMinutes(5), back.Timers[0].Duration);
    }

    [Fact]
    public void TMR_005_TMR_006_TMR_013_each_setter_changes_its_value()
    {
        var settings = TimerListEditing.SetDuration(WithOne(), "Loop", TimeSpan.FromMinutes(2));
        settings = TimerListEditing.SetEndBehavior(settings, "Loop", TimerEndBehavior.ContinueNegative);
        settings = TimerListEditing.SetWarning(settings, "Loop", 30, null);
        settings = TimerListEditing.SetAutoStart(settings, "Loop", false);

        var timer = settings.Timers[0];
        Assert.Equal(TimeSpan.FromMinutes(2), timer.Duration);
        Assert.Equal(TimerEndBehavior.ContinueNegative, timer.EndBehavior);
        Assert.Equal(30, timer.WarningThresholdSeconds);
        Assert.Null(timer.WarningColorHex);
        Assert.False(timer.AutoStartOnDisplay);
    }

    [Fact]
    public void TMR_001_a_setter_that_changes_nothing_returns_the_same_settings()
    {
        var settings = WithOne();

        Assert.Same(settings, TimerListEditing.SetDuration(settings, "Loop", TimeSpan.FromMinutes(5)));
        Assert.Same(settings, TimerListEditing.SetWarning(settings, "Loop", 60, "#FF0000"));
        Assert.Same(settings, TimerListEditing.SetAutoStart(settings, "nobody", false));
    }

    [Fact]
    public void TMR_001_find_matches_ignoring_case()
    {
        Assert.Equal("Loop", TimerListEditing.Find(WithOne(), "LOOP")?.Name);
        Assert.Null(TimerListEditing.Find(WithOne(), "Other"));
    }

    [Fact]
    public void TMR_013_a_slides_timer_names_are_listed_once_each()
    {
        var slide = SlideOf(1, Box(Rich(Timer("Loop"))), Box(Rich(Timer("loop")), id: 2), Box(Rich(Timer("Other")), id: 3));

        Assert.Equal(["Loop", "Other"], TimerListEditing.NamesOn(slide));
    }

    [Fact]
    public void TMR_010_a_resolved_timer_run_carries_the_width_to_reserve()
    {
        var show = ShowWith(1, "Loop", "Loop");

        var model = SlideResolver.Resolve(show.Slides[0], Ctx(show, Set([Tpl(1)], libraryDefault: I<Template>(1)), ServiceWith(), WithOne()));

        Assert.Equal("0:00", Assert.IsType<RenderTimerRun>(model.TextBoxes[0].Paragraphs[0].Runs[0]).Reserve);
    }

    [Fact]
    public void LIB_001_library_json_has_timers_only_when_the_list_has_some()
    {
        var empty = VersionedFile.Serialize(new LibrarySettings());
        var one = VersionedFile.Serialize(WithOne());

        Assert.DoesNotContain("timers", empty, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(VersionedFile.Deserialize<LibrarySettings>(empty).Value!.Timers);
        Assert.Equal(WithOne().Timers.ToArray(), VersionedFile.Deserialize<LibrarySettings>(one).Value!.Timers.ToArray());
    }
}
