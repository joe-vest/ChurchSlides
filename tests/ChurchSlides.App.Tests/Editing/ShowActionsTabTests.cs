using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>
/// The Show editor's Actions tab (C5.2b, decisions 10-12) on the sample song, four slides. The sample Library's Timers
/// are ServiceStart and FiveMinutes.
/// </summary>
public sealed class ShowActionsTabTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-actions-" + Guid.NewGuid().ToString("N"));
    private readonly FakePrompts prompts = new();
    private readonly FolderLibrary library;
    private readonly FileDraftStore drafts;

    public ShowActionsTabTests()
    {
        library = new FolderLibrary(Path.Combine(root, "Library"));
        Assert.Empty(SampleLibrary.Write(library));
        drafts = new FileDraftStore(new LocalDataPaths(Path.Combine(root, "Local")));
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    private void Run(Action<ShowEditorViewModel> test) => Sta.Run(() =>
    {
        var loaded = LoadedLibrary.Load(library);
        var session = ShowEditSession.Open(library, drafts, SampleLibrary.AmazingGraceId, new FakeClock(), null, out var problem)
                      ?? throw new InvalidOperationException(problem);
        test(new ShowEditorViewModel(session, loaded, prompts));
    });

    private static string Names<T>(IEnumerable<EditorChoice<T>> choices) => string.Join(", ", choices.Select(c => c.Name));

    /// <summary>Slide 3's Actions, with one new Action.</summary>
    private static ActionRowViewModel AddOnSlide3(ShowEditorViewModel vm)
    {
        vm.ActionOwnerIndex = 3;
        vm.Actions.Add();
        return vm.Actions.Rows[^1];
    }

    [Fact]
    public void ACT_010_to_016_the_tab_lists_the_show_then_its_slides_and_offers_only_allowed_triggers() => Run(vm =>
    {
        Assert.Equal(["Show", "1. Verse 1", "2. Verse 2", "3. Verse 3", "4. Verse 4"], vm.ActionOwners.Select(o => o.Name));
        Assert.Equal(0, vm.ActionOwnerIndex);
        Assert.Equal(ActionLevel.Show, vm.Actions.Level);
        Assert.Equal("Show Actions", vm.Actions.Heading);
        Assert.Equal("Show started, Show ended, Audio ended", Names(vm.Actions.TriggerChoices));

        vm.ActionOwnerIndex = 3;

        Assert.Equal(ActionLevel.Slide, vm.Actions.Level);
        Assert.Equal("Slide 3 \"Verse 3\" Actions", vm.Actions.Heading);
        Assert.Equal("Slide displayed, Slide ended, Timer expired", Names(vm.Actions.TriggerChoices));
        Assert.True(vm.Actions.IsEmpty);
        Assert.Equal(0, vm.SlideIndex); // the slide being edited stays
    });

    [Fact]
    public void ACT_023_go_to_item_is_not_offered_in_the_show_editor() => Run(vm =>
    {
        Assert.DoesNotContain("Go to item", vm.Actions.CommandChoices.Select(c => c.Name));
        Assert.Contains("Next item", vm.Actions.CommandChoices.Select(c => c.Name));
        Assert.Contains("Previous item", vm.Actions.CommandChoices.Select(c => c.Name));
    });

    [Fact]
    public void ACT_001_add_action_is_one_undo_step_and_marks_the_slide() => Run(vm =>
    {
        var row = AddOnSlide3(vm);

        var action = Assert.Single(vm.Show.Slides[2].Actions);
        Assert.IsType<SlideDisplayed>(action.Trigger);
        Assert.Equal("Slide displayed", row.Trigger!.Name);
        Assert.Equal("0", row.DelayText);
        Assert.Equal("Next slide", Assert.Single(row.Commands).Kind!.Name);
        Assert.Equal("⚡", vm.Slides[2].ActionMark);
        Assert.Equal("⚡", vm.ActionOwners[3].Mark);
        Assert.Null(vm.Slides[1].ActionMark);

        vm.Undo();

        Assert.Empty(vm.Show.Slides[2].Actions);
        Assert.True(vm.Actions.IsEmpty);
        Assert.Null(vm.Slides[2].ActionMark);

        vm.Redo();

        Assert.Single(vm.Show.Slides[2].Actions);
        Assert.Single(vm.Actions.Rows);
    });

    [Fact]
    public void ACT_001_each_change_to_an_action_is_one_undo_step() => Run(vm =>
    {
        var row = AddOnSlide3(vm);
        row.Trigger = vm.Actions.TriggerChoices.Single(c => c.Name == "Slide ended");
        row.DelayText = "2.5";
        row.AddCommand();
        row.Commands[1].Kind = vm.Actions.CommandChoices.Single(c => c.Name == "Black");
        var action = vm.Show.Slides[2].Actions[0];
        Assert.IsType<SlideEnded>(action.Trigger);
        Assert.Equal(TimeSpan.FromSeconds(2.5), action.Delay);
        Assert.Equal<Command>([new NextSlide(), new Black()], action.Commands);

        vm.Undo();
        Assert.Equal<Command>([new NextSlide(), new NextSlide()], vm.Show.Slides[2].Actions[0].Commands);
        vm.Undo();
        Assert.Single(vm.Show.Slides[2].Actions[0].Commands);
        vm.Undo();
        Assert.Equal(TimeSpan.Zero, vm.Show.Slides[2].Actions[0].Delay);
        vm.Undo();
        Assert.IsType<SlideDisplayed>(vm.Show.Slides[2].Actions[0].Trigger);
    });

    [Fact]
    public void ACT_004_a_bad_wait_turns_red_stays_as_typed_and_changes_nothing() => Run(vm =>
    {
        var row = AddOnSlide3(vm);
        var before = vm.Show;

        row.DelayText = "soon";

        Assert.True(row.IsDelayBad);
        Assert.Equal("soon", row.DelayText);
        Assert.Equal(ActionEditing.BadDelayReason, row.DelayToolTip);
        Assert.Same(before, vm.Show);

        row.DelayText = "8 s";

        Assert.False(row.IsDelayBad);
        Assert.Equal("8", row.DelayText);
        Assert.Equal(TimeSpan.FromSeconds(8), vm.Show.Slides[2].Actions[0].Delay);
        Assert.Same(row, vm.Actions.Rows[0]); // the same row, so the focus stays in the field
    });

    [Fact]
    public void ACT_022_go_to_slide_offers_this_shows_slides_within_this_show() => Run(vm =>
    {
        var command = AddOnSlide3(vm).Commands[0];

        command.Kind = vm.Actions.CommandChoices.Single(c => c.Name == "Go to slide");

        Assert.True(command.IsGoToSlide);
        Assert.False(command.PicksItem);
        Assert.Equal("1. Verse 1, 2. Verse 2, 3. Verse 3, 4. Verse 4", Names(command.SlideChoices));
        Assert.Equal("1. Verse 1", command.SelectedSlide!.Name);

        command.SelectedSlide = command.SlideChoices[0] with { }; // the drop-down hands back an equal choice
        command.SelectedSlide = command.SlideChoices[3];

        var go = Assert.IsType<GoToSlide>(vm.Show.Slides[2].Actions[0].Commands[0]);
        Assert.Equal(new SlideTarget(vm.Show.Slides[3].Id), go.Target); // no item: within this Show (decision 3)
    });

    [Fact]
    public void ACT_041_a_deleted_target_slide_shows_as_missing() => Run(vm =>
    {
        var command = AddOnSlide3(vm).Commands[0];
        command.Kind = vm.Actions.CommandChoices.Single(c => c.Name == "Go to slide");
        command.SelectedSlide = command.SlideChoices[3];
        vm.SlideIndex = 3;

        vm.DeleteSlide();

        command = vm.Actions.Rows[0].Commands[0];
        Assert.Equal(CommandRowViewModel.MissingSlide, command.SelectedSlide!.Name);
        Assert.Equal(4, command.SlideChoices.Count); // three slides and the missing one
    });

    [Fact]
    public void TMR_012_timer_expired_and_the_timer_commands_pick_the_librarys_timers() => Run(vm =>
    {
        var row = AddOnSlide3(vm);

        row.Trigger = vm.Actions.TriggerChoices.Single(c => c.Name == "Timer expired");

        Assert.True(row.IsTimerTrigger);
        Assert.Equal(["FiveMinutes", "ServiceStart"], row.TimerNames);
        Assert.Equal("FiveMinutes", Assert.IsType<TimerExpired>(vm.Show.Slides[2].Actions[0].Trigger).TimerName);

        row.TimerName = "ServiceStart";
        row.Commands[0].Kind = vm.Actions.CommandChoices.Single(c => c.Name == "Stop Timer");
        row.Commands[0].TimerName = "ServiceStart";

        var action = vm.Show.Slides[2].Actions[0];
        Assert.Equal("ServiceStart", Assert.IsType<TimerExpired>(action.Trigger).TimerName);
        Assert.Equal("ServiceStart", Assert.IsType<StopTimer>(action.Commands[0]).TimerName);
        Assert.True(row.Commands[0].PicksTimer);
    });

    [Fact]
    public void ACT_001_commands_and_actions_move_and_remove_in_order() => Run(vm =>
    {
        var row = AddOnSlide3(vm);
        row.AddCommand();
        vm.Actions.Rows[0].Commands[1].Kind = vm.Actions.CommandChoices.Single(c => c.Name == "Logo");

        vm.Actions.Rows[0].Commands[1].MoveUp();
        Assert.Equal<Command>([new Logo(), new NextSlide()], vm.Show.Slides[2].Actions[0].Commands);
        Assert.False(vm.Actions.Rows[0].Commands[0].CanMoveUp);
        Assert.False(vm.Actions.Rows[0].Commands[1].CanMoveDown);

        vm.Actions.Rows[0].Commands[0].Remove();
        Assert.Equal<Command>([new NextSlide()], vm.Show.Slides[2].Actions[0].Commands);

        vm.Actions.Add();
        vm.Actions.Rows[1].Trigger = vm.Actions.TriggerChoices.Single(c => c.Name == "Slide ended");
        vm.Actions.Rows[1].MoveUp();
        Assert.IsType<SlideEnded>(vm.Show.Slides[2].Actions[0].Trigger);

        vm.Actions.Rows[0].Remove();
        Assert.IsType<SlideDisplayed>(Assert.Single(vm.Show.Slides[2].Actions).Trigger);
    });

    [Fact]
    public void ACT_001_the_actions_follow_their_slide_when_it_moves_and_fall_back_to_the_show_when_deleted() => Run(vm =>
    {
        AddOnSlide3(vm);
        var actions = vm.Actions;
        vm.SlideIndex = 2;

        vm.MoveSlideUp();

        Assert.Equal(2, vm.ActionOwnerIndex);
        Assert.Same(actions, vm.Actions);
        Assert.Equal("Slide 2 \"Verse 3\" Actions", vm.Actions.Heading);

        vm.DeleteSlide();

        Assert.Equal(0, vm.ActionOwnerIndex);
        Assert.Equal(ActionLevel.Show, vm.Actions.Level);
    });

    // ---- Auto-advance (decision 12) ----

    [Fact]
    public void ACT_001_auto_advance_asks_8_seconds_then_marks_the_slide() => Run(vm =>
    {
        prompts.Waits.Enqueue("8");

        vm.AutoAdvance(2);

        Assert.Equal(["auto-advance 8"], prompts.Asked);
        Assert.Equal(8, ActionEditing.AutoAdvanceSeconds(vm.Show.Slides[2]));
        Assert.Equal("⏵ 8 s", vm.Slides[2].ActionMark);
        Assert.True(vm.Slides[2].HasAutoAdvance);
        Assert.Equal("⏵ 8 s", vm.ActionOwners[3].Mark);

        vm.Undo();
        Assert.Null(vm.Slides[2].ActionMark);
        Assert.False(vm.Slides[2].HasAutoAdvance);
    });

    [Fact]
    public void ACT_001_auto_advance_again_starts_from_the_slides_wait_and_changes_it() => Run(vm =>
    {
        prompts.Waits.Enqueue("8");
        vm.AutoAdvance(2);
        prompts.Waits.Enqueue("2.5");

        vm.AutoAdvance(2);

        Assert.Equal("auto-advance 8", prompts.Asked[^1]);
        Assert.Equal(TimeSpan.FromSeconds(2.5), Assert.Single(vm.Show.Slides[2].Actions).Delay);
        Assert.Equal("⏵ 2.5 s", vm.Slides[2].ActionMark);
    });

    [Fact]
    public void ACT_001_a_slide_with_auto_advance_and_other_actions_shows_both_marks() => Run(vm =>
    {
        AddOnSlide3(vm).Trigger = vm.Actions.TriggerChoices.Single(c => c.Name == "Slide ended");
        prompts.Waits.Enqueue("8");

        vm.AutoAdvance(2);

        Assert.Equal("⏵ 8 s ⚡", vm.Slides[2].ActionMark);

        vm.RemoveAutoAdvance(2);

        Assert.Equal("⚡", vm.Slides[2].ActionMark);
        Assert.IsType<SlideEnded>(Assert.Single(vm.Show.Slides[2].Actions).Trigger);
    });

    [Theory]
    [InlineData("0")]
    [InlineData("soon")]
    public void ACT_004_auto_advance_refuses_a_wait_that_is_not_above_0(string typed) => Run(vm =>
    {
        var before = vm.Show;
        prompts.Waits.Enqueue(typed);

        vm.AutoAdvance(2);

        Assert.Equal([ActionEditing.BadAutoAdvanceReason], prompts.Errors);
        Assert.Same(before, vm.Show);
    });

    [Fact]
    public void ACT_001_cancelling_auto_advance_changes_nothing() => Run(vm =>
    {
        var before = vm.Show;
        prompts.Waits.Enqueue(null);

        vm.AutoAdvance(2);

        Assert.Same(before, vm.Show);
        Assert.False(vm.CanUndo);
    });
}
