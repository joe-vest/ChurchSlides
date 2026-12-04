using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Tests.Services;

/// <summary>
/// The Service editor's Actions tab (C5.2b, decisions 10, 11) on the sample Service: Show items, a Placeholder
/// ("Response song") and a Show missing from the Catalog among them. Amazing Grace skips one slide.
/// </summary>
public sealed class ServiceActionsTabTests : IDisposable
{
    private readonly ServicesHarness h = new();

    public void Dispose() => h.Dispose();

    private static string Names<T>(IEnumerable<EditorChoice<T>> choices) => string.Join(", ", choices.Select(c => c.Name));

    private static int NumberOf(ServiceEditorViewModel vm, string title) => vm.Items.First(i => i.Title == title).Number;

    private static ActionRowViewModel AddOnItem(ServiceEditorViewModel vm, string title)
    {
        vm.ActionOwnerIndex = NumberOf(vm, title);
        vm.Actions.Add();
        return vm.Actions.Rows[^1];
    }

    [Fact]
    public void ACT_010_to_016_the_tab_lists_the_service_then_its_items_and_offers_only_allowed_triggers()
    {
        var vm = h.Edit();

        Assert.Equal(["Service", .. vm.Items.Select(i => $"{i.Number}. {i.Title}")], vm.ActionOwners.Select(o => o.Name));
        Assert.Equal(ActionLevel.Service, vm.Actions.Level);
        Assert.Equal("Service Actions", vm.Actions.Heading);
        Assert.Null(vm.Actions.Hint);
        Assert.Equal("Service started, Timer expired", Names(vm.Actions.TriggerChoices));
        Assert.Contains("Go to Show", vm.Actions.CommandChoices.Select(c => c.Name));

        vm.ActionOwnerIndex = NumberOf(vm, "Amazing Grace");

        Assert.Equal(ActionLevel.ServiceItem, vm.Actions.Level);
        Assert.Equal($"Show {NumberOf(vm, "Amazing Grace")} \"Amazing Grace\" Actions in this Service", vm.Actions.Heading);
        Assert.Equal("These run only in this Service. The Show's own Actions are in the Show Editor.", vm.Actions.Hint);
        Assert.Equal("Show started, Show ended, Slide displayed, Slide ended", Names(vm.Actions.TriggerChoices));

        vm.ActionOwnerIndex = NumberOf(vm, "Response song");

        Assert.Equal($"Placeholder {NumberOf(vm, "Response song")} \"Response song\" Actions in this Service", vm.Actions.Heading);
    }

    [Fact]
    public void ACT_002_an_item_action_belongs_to_the_service_and_is_one_undo_step()
    {
        var vm = h.Edit();
        var number = NumberOf(vm, "Amazing Grace");

        AddOnItem(vm, "Amazing Grace");

        Assert.IsType<ShowStarted>(Assert.Single(vm.Service.Items[number - 1].Actions).Trigger);
        Assert.Equal("⚡", vm.ActionOwners[number].Mark);
        Assert.True(vm.IsDirty);

        vm.Undo();

        Assert.Empty(vm.Service.Items[number - 1].Actions);
        Assert.Null(vm.ActionOwners[number].Mark);
    }

    [Fact]
    public void ACT_023_go_to_item_picks_any_item_of_the_service()
    {
        var vm = h.Edit();
        vm.Actions.Add();
        var command = vm.Actions.Rows[^1].Commands[0]; // after the sample's AS-04 Action

        command.Kind = vm.Actions.CommandChoices.Single(c => c.Name == "Go to Show");

        Assert.True(command.PicksItem);
        Assert.False(command.IsGoToSlide);
        Assert.Equal(vm.Service.Items.Length, command.ItemChoices.Count); // the Placeholder and the missing Show too
        Assert.Equal(vm.Service.Items[0].Id, Assert.IsType<GoToItem>(vm.Service.Actions[^1].Commands[0]).ItemId);

        command.SelectedItem = command.ItemChoices[2];

        Assert.Equal(vm.Service.Items[2].Id, Assert.IsType<GoToItem>(vm.Service.Actions[^1].Commands[0]).ItemId);
        Assert.Equal(command.ItemChoices[2], command.SelectedItem);
    }

    [Fact]
    public void ACT_022_go_to_slide_picks_an_item_with_slides_then_one_of_its_slides_skipped_ones_too()
    {
        var vm = h.Edit();
        var grace = NumberOf(vm, "Amazing Grace");
        var command = AddOnItem(vm, "Amazing Grace").Commands[0];

        command.Kind = vm.Actions.CommandChoices.Single(c => c.Name == "Go to slide");

        Assert.True(command.PicksItem);
        Assert.DoesNotContain(command.ItemChoices, c => c.Name.Contains("Response song")); // a Placeholder has no slides
        Assert.Equal($"{grace}. Amazing Grace", command.SelectedItem!.Name); // the owner item first (decision 11)
        var song = h.ShowTitled("Amazing Grace");
        var skipped = song.Slides.ToList().FindIndex(s => s.SkippedByDefault);
        Assert.EndsWith("(skipped)", command.SlideChoices[skipped].Name);
        Assert.Equal(song.Slides.Length, command.SlideChoices.Count);

        command.SelectedSlide = command.SlideChoices[2];
        var go = Assert.IsType<GoToSlide>(vm.Service.Items[grace - 1].Actions[0].Commands[0]);
        Assert.Equal(new SlideTarget(song.Slides[2].Id, vm.Service.Items[grace - 1].Id), go.Target);

        command.SelectedItem = command.ItemChoices.First(c => c.Name.EndsWith("Welcome"));

        var welcome = vm.Service.Items[NumberOf(vm, "Welcome") - 1].Id;
        go = Assert.IsType<GoToSlide>(vm.Service.Items[grace - 1].Actions[0].Commands[0]);
        Assert.Equal(welcome, go.Target.ItemId);
        Assert.Equal(h.ShowTitled("Welcome").Slides[0].Id, go.Target.SlideId);
    }

    [Fact]
    public void ACT_041_a_removed_target_item_shows_as_missing()
    {
        var vm = h.Edit();
        vm.Actions.Add();
        var command = vm.Actions.Rows[0].Commands[0];
        command.Kind = vm.Actions.CommandChoices.Single(c => c.Name == "Go to Show");
        command.SelectedItem = command.ItemChoices[2];
        vm.ItemIndex = 2;

        vm.RemoveItem();

        command = vm.Actions.Rows[0].Commands[0];
        Assert.Equal(CommandRowViewModel.MissingItem, command.SelectedItem!.Name);
        Assert.Equal("Missing Show", CommandRowViewModel.MissingItem);
    }

    [Fact]
    public void TMR_012_a_service_timer_expired_action_picks_the_librarys_timers()
    {
        var vm = h.Edit();
        vm.Actions.Add();
        var row = vm.Actions.Rows[0];

        row.Trigger = vm.Actions.TriggerChoices.Single(c => c.Name == "Timer expired");
        row.TimerName = "ServiceStart";

        Assert.Equal(["FiveMinutes", "ServiceStart"], row.TimerNames);
        Assert.Equal("ServiceStart", Assert.IsType<TimerExpired>(vm.Service.Actions[0].Trigger).TimerName);
    }

    [Fact]
    public void ACT_001_the_actions_follow_their_item_when_it_moves()
    {
        var vm = h.Edit();
        AddOnItem(vm, "Amazing Grace");
        var actions = vm.Actions;
        var number = NumberOf(vm, "Amazing Grace");
        vm.ItemIndex = number - 1;

        vm.MoveItemUp();

        Assert.Equal(number - 1, vm.ActionOwnerIndex);
        Assert.Same(actions, vm.Actions);
    }
}
