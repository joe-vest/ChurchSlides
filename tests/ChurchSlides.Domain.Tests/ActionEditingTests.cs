using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>The Action editor's offers and editing rules (C5.2b, decisions 10-12).</summary>
public class ActionEditingTests
{
    private static IEnumerable<T> EveryKind<T>() =>
        typeof(T).GetCustomAttributes<JsonDerivedTypeAttribute>().Select(a => (T)Activator.CreateInstance(a.DerivedType)!);

    private static readonly TriggeredAction Advance = new() { Trigger = new SlideDisplayed(), Delay = TimeSpan.FromSeconds(8), Commands = [new NextSlide()] };

    private static readonly TriggeredAction Blackout = new() { Trigger = new SlideEnded(), Commands = [new Black(), new StopAudio()] };

    private static ImmutableArray<TriggeredAction> Two => [Advance, Blackout];

    /// <summary>Nothing changed: the very same list, so the editor records no undo step.</summary>
    private static void Unchanged(ImmutableArray<TriggeredAction> before, ImmutableArray<TriggeredAction> after) =>
        Assert.True(before == after, "a new list was made");

    // ---- Offers (ACT-010..016, decision 11) ----

    [Theory]
    [InlineData(ActionLevel.Slide)]
    [InlineData(ActionLevel.Show)]
    [InlineData(ActionLevel.ServiceItem)]
    [InlineData(ActionLevel.Service)]
    [InlineData(ActionLevel.ServiceTemplate)]
    public void ACT_010_to_016_the_triggers_offered_are_exactly_those_allowed_at_the_level(ActionLevel level)
    {
        var offered = ActionRules.TriggersFor(level).Select(t => t.GetType()).ToList();
        var allowed = EveryKind<ActionTrigger>().Where(t => ActionRules.IsAllowed(t, level)).Select(t => t.GetType()).ToList();

        Assert.Equal(allowed.Order(TypeOrder.Instance), offered.Order(TypeOrder.Instance));
        Assert.Equal(offered.Count, offered.Distinct().Count());
    }

    [Fact]
    public void ACT_010_to_016_each_level_offers_its_triggers_in_the_editors_order()
    {
        string Names(ActionLevel level) => string.Join(", ", ActionRules.TriggersFor(level).Select(ActionText.Name));

        Assert.Equal("Slide displayed, Slide ended, Timer expired", Names(ActionLevel.Slide));
        Assert.Equal("Show started, Show ended, Audio ended", Names(ActionLevel.Show));
        Assert.Equal("Show started, Show ended, Slide displayed, Slide ended", Names(ActionLevel.ServiceItem));
        Assert.Equal("Service started, Timer expired", Names(ActionLevel.Service));
    }

    [Theory]
    [InlineData(ActionLevel.Slide, false)]
    [InlineData(ActionLevel.Show, false)]
    [InlineData(ActionLevel.ServiceItem, true)]
    [InlineData(ActionLevel.Service, true)]
    [InlineData(ActionLevel.ServiceTemplate, true)]
    public void ACT_023_go_to_item_is_offered_only_on_a_service_and_its_items(ActionLevel level, bool offered)
    {
        var commands = ActionRules.CommandsFor(level);

        Assert.Equal(offered, commands.Any(c => c is GoToItem));
        Assert.Equal(offered ? 14 : 13, commands.Length);
        Assert.Contains(commands, c => c is NextItem);
        Assert.Contains(commands, c => c is PreviousItem);
        Assert.Contains(commands, c => c is GoToSlide);
    }

    // ---- Actions ----

    [Theory]
    [InlineData(ActionLevel.Slide, typeof(SlideDisplayed))]
    [InlineData(ActionLevel.Show, typeof(ShowStarted))]
    [InlineData(ActionLevel.ServiceItem, typeof(ShowStarted))]
    [InlineData(ActionLevel.Service, typeof(ServiceStarted))]
    public void ACT_001_add_makes_the_first_allowed_trigger_with_next_slide(ActionLevel level, Type trigger)
    {
        var added = ActionEditing.Add([Blackout], level);

        Assert.Equal(2, added.Length);
        Assert.Same(Blackout, added[0]);
        Assert.IsType(trigger, added[1].Trigger);
        Assert.Equal(TimeSpan.Zero, added[1].Delay);
        Assert.IsType<NextSlide>(Assert.Single(added[1].Commands));
    }

    [Fact]
    public void ACT_001_remove_and_move_change_the_list_and_out_of_range_changes_nothing()
    {
        Assert.Equal([Blackout], ActionEditing.Remove(Two, 0).ToArray());
        Assert.Equal([Blackout, Advance], ActionEditing.Move(Two, 0, 1).ToArray());

        var actions = Two;
        Unchanged(actions, ActionEditing.Remove(actions, 2));
        Unchanged(actions, ActionEditing.Move(actions, 1, 2));
        Unchanged(actions, ActionEditing.Move(actions, 1, 1));
    }

    [Fact]
    public void ACT_010_set_trigger_keeps_the_wait_and_commands()
    {
        var changed = ActionEditing.SetTrigger(Two, 0, new SlideEnded());

        Assert.IsType<SlideEnded>(changed[0].Trigger);
        Assert.Equal(Advance.Delay, changed[0].Delay);
        Assert.Equal(Advance.Commands, changed[0].Commands);
        Assert.Same(Blackout, changed[1]);
    }

    [Fact]
    public void ACT_010_the_same_trigger_or_value_changes_nothing()
    {
        var actions = Two;

        Unchanged(actions, ActionEditing.SetTrigger(actions, 0, new SlideDisplayed()));
        Unchanged(actions, ActionEditing.SetDelay(actions, 0, TimeSpan.FromSeconds(8)));
        Unchanged(actions, ActionEditing.SetCommand(actions, 1, 0, new Black()));
        Unchanged(actions, ActionEditing.SetTimerName(actions, 0, "ServiceStart")); // not a Timer trigger
    }

    [Fact]
    public void TMR_012_set_timer_name_names_the_timer_of_a_timer_expired_trigger()
    {
        ImmutableArray<TriggeredAction> actions = [new() { Trigger = new TimerExpired { TimerName = "ServiceStart" }, Commands = [new NextItem()] }];

        var changed = ActionEditing.SetTimerName(actions, 0, "FiveMinutes");

        Assert.Equal("FiveMinutes", Assert.IsType<TimerExpired>(changed[0].Trigger).TimerName);
        Unchanged(actions, ActionEditing.SetTimerName(actions, 0, "ServiceStart"));
    }

    [Fact]
    public void TMR_012_add_gives_a_timer_trigger_the_timer_name()
    {
        var added = ActionEditing.Add([], ActionLevel.Service, "ServiceStart");

        Assert.IsType<ServiceStarted>(added[0].Trigger); // the first allowed trigger is not a Timer one
        var timer = ActionEditing.SetTrigger(added, 0, new TimerExpired { TimerName = "ServiceStart" });
        Assert.Equal("ServiceStart", Assert.IsType<TimerExpired>(timer[0].Trigger).TimerName);
    }

    [Fact]
    public void ACT_004_set_delay_takes_0_up_to_a_day_and_refuses_the_rest()
    {
        var actions = Two;

        Assert.Equal(TimeSpan.Zero, ActionEditing.SetDelay(actions, 0, TimeSpan.Zero)[0].Delay);
        Assert.Equal(TimeSpan.FromSeconds(2.5), ActionEditing.SetDelay(actions, 1, TimeSpan.FromSeconds(2.5))[1].Delay);
        Unchanged(actions, ActionEditing.SetDelay(actions, 0, TimeSpan.FromSeconds(-1)));
        Unchanged(actions, ActionEditing.SetDelay(actions, 0, TimeSpan.FromDays(1) + TimeSpan.FromSeconds(1)));
    }

    // ---- Commands ----

    [Fact]
    public void ACT_001_commands_are_added_removed_moved_and_replaced_in_order()
    {
        var actions = Two;

        var added = ActionEditing.AddCommand(actions, 1, new Logo());
        Assert.Equal<Command>([new Black(), new StopAudio(), new Logo()], added[1].Commands);

        var moved = ActionEditing.MoveCommand(added, 1, 2, 0);
        Assert.Equal<Command>([new Logo(), new Black(), new StopAudio()], moved[1].Commands);

        var removed = ActionEditing.RemoveCommand(moved, 1, 1);
        Assert.Equal<Command>([new Logo(), new StopAudio()], removed[1].Commands);

        var target = new GoToSlide { Target = new SlideTarget(I<Slide>(3)) };
        var set = ActionEditing.SetCommand(removed, 1, 1, target);
        Assert.Equal<Command>([new Logo(), target], set[1].Commands);

        Assert.Same(Advance, set[0]);
        Unchanged(set, ActionEditing.RemoveCommand(set, 1, 5));
        Unchanged(set, ActionEditing.MoveCommand(set, 1, 0, 2));
        Unchanged(set, ActionEditing.AddCommand(set, 4, new Logo()));
    }

    // ---- Auto-advance (decision 12) ----

    [Fact]
    public void ACT_001_auto_advance_adds_slide_displayed_wait_next_slide()
    {
        var slide = SlideOf(1, Box(Rich(Run("Coffee")))) with { Actions = [Blackout] };

        var advancing = ActionEditing.AutoAdvance(slide, 8);

        Assert.Equal(2, advancing.Actions.Length);
        Assert.True(ActionEditing.IsAutoAdvance(advancing.Actions[1]));
        Assert.Equal(8, ActionEditing.AutoAdvanceSeconds(advancing));
        Assert.True(ActionEditing.HasOtherActions(advancing));
        Assert.Null(ActionEditing.AutoAdvanceSeconds(slide));
    }

    [Fact]
    public void ACT_001_auto_advance_on_a_slide_that_has_one_changes_its_wait()
    {
        var slide = ActionEditing.AutoAdvance(SlideOf(1, Box(Rich(Run("Coffee")))), 8);

        var changed = ActionEditing.AutoAdvance(slide, 2.5);

        Assert.Equal(TimeSpan.FromSeconds(2.5), Assert.Single(changed.Actions).Delay);
        Assert.Same(changed, ActionEditing.AutoAdvance(changed, 2.5));
        Assert.False(ActionEditing.HasOtherActions(changed));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(double.NaN)]
    [InlineData(86401)]
    public void ACT_004_auto_advance_refuses_a_wait_that_is_not_above_zero_or_over_a_day(double seconds)
    {
        var slide = SlideOf(1, Box(Rich(Run("Coffee"))));

        Assert.Same(slide, ActionEditing.AutoAdvance(slide, seconds));
    }

    [Fact]
    public void ACT_001_no_auto_advance_removes_only_the_shortcuts_action()
    {
        var zeroWait = Advance with { Delay = TimeSpan.Zero }; // not the shortcut's: it has no wait
        var slide = SlideOf(1, Box(Rich(Run("Coffee")))) with { Actions = [Blackout, Advance, zeroWait] };

        var removed = ActionEditing.RemoveAutoAdvance(slide);

        Assert.Equal([Blackout, zeroWait], removed.Actions.ToArray());
        Assert.Same(removed, ActionEditing.RemoveAutoAdvance(removed));
    }

    // ---- Typed waits (decision 4) ----

    [Theory]
    [InlineData("8", 8)]
    [InlineData(" 2.5 ", 2.5)]
    [InlineData("0", 0)]
    [InlineData("8s", 8)]
    [InlineData("8 s", 8)]
    [InlineData("90", 90)]
    [InlineData("86400", 86400)]
    public void ACT_004_a_wait_is_typed_in_seconds_with_decimals(string text, double seconds) =>
        Assert.Equal(TimeSpan.FromSeconds(seconds), ActionEditing.ParseDelay(text));

    [Theory]
    [InlineData("")]
    [InlineData("soon")]
    [InlineData("-1")]
    [InlineData("1:30")]
    [InlineData("86401")]
    [InlineData(null)]
    public void ACT_004_a_wait_that_is_not_seconds_is_refused(string? text) => Assert.Null(ActionEditing.ParseDelay(text));

    [Fact]
    public void ACT_004_a_wait_shows_as_plain_seconds()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("2.5", ActionEditing.FormatDelay(TimeSpan.FromSeconds(2.5)));
            Assert.Equal("8", ActionEditing.FormatDelay(TimeSpan.FromSeconds(8)));
            Assert.Equal(TimeSpan.FromSeconds(2.5), ActionEditing.ParseDelay("2,5")); // the PC's own decimal comma too
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    private sealed class TypeOrder : IComparer<Type>
    {
        public static readonly TypeOrder Instance = new();

        public int Compare(Type? x, Type? y) => string.CompareOrdinal(x?.Name, y?.Name);
    }
}
