using ChurchSlides.App.Services;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Text;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Services;

/// <summary>
/// The Service editor's Timers tab (C5.1 decisions 9, 10) on the sample Service, with the first slide of the first
/// referenced Show changed to show <c>{{timer:Countdown}}</c>. The sample Service defines no Timers.
/// </summary>
public sealed class ServiceTimersTabTests : IDisposable
{
    private readonly ServicesHarness h = new();
    private readonly string usedBy;

    public ServiceTimersTabTests()
    {
        var service = h.Loaded.FindService(SampleLibrary.ServiceId)!;
        var item = service.Items.OfType<ShowReferenceItem>().First();
        var show = h.Loaded.FindShow(item.ShowId)!;
        var slide = show.Slides[0];
        var box = slide.TextBoxes[0] with { Content = new RichText { Paragraphs = [new Paragraph { Inlines = [new TokenRun { Token = new TimerToken { Name = "Countdown" } }] }] } };
        h.Loaded.Put(show with { Slides = show.Slides.SetItem(0, slide with { TextBoxes = slide.TextBoxes.SetItem(0, box) }) });
        usedBy = show.Title;
    }

    public void Dispose() => h.Dispose();

    private static ServiceTimerRow Row(ServiceEditorViewModel vm, string name) => vm.Timers.Rows.Single(r => r.Name == name);

    private static CountdownTimer? TimerOf(ServiceEditorViewModel vm, string name) => vm.Service.Timers.SingleOrDefault(t => t.Name == name);

    private ServiceEditorViewModel Defined()
    {
        var vm = h.Edit();
        vm.Timers.Define("Countdown");
        return vm;
    }

    [Fact]
    public void TMR_001_a_name_the_slides_use_but_the_service_doesnt_define_is_a_row_with_define()
    {
        var vm = h.Edit();

        var row = Assert.Single(vm.Timers.Rows);
        Assert.Equal("Countdown", row.Name);
        Assert.True(row.IsNotDefined);
        Assert.False(row.CanRemove);
        Assert.Equal(usedBy, row.UsedIn);
        Assert.Equal("Timers (1 not defined)", vm.Timers.Header);

        row.AutoStart = false; // nothing to change on an undefined row
        vm.Timers.Define("Countdown");

        Assert.Same(row, Row(vm, "Countdown")); // the same row, so the focus stays
        Assert.True(row.IsDefined);
        Assert.Equal("Timers", vm.Timers.Header);
        Assert.Equal(TimerType.CountdownDuration, TimerOf(vm, "Countdown")!.Type);
        Assert.True(row.IsDuration);
        Assert.Equal("5:00", row.DurationText);
        Assert.True(row.HoldsAtZero);
        Assert.Equal("1:00", row.WarningText);
        Assert.Equal("Red", row.WarningColor!.Label);
        Assert.True(row.AutoStart);
        Assert.False(row.CannotStart);
    }

    [Fact]
    public void TMR_001_add_timer_asks_a_name_and_refuses_a_bad_or_taken_one()
    {
        var vm = Defined();
        h.Prompts.Texts.Enqueue("Sermon End");
        h.Prompts.Texts.Enqueue("countdown");
        h.Prompts.Texts.Enqueue(null);
        h.Prompts.Texts.Enqueue("SermonEnd");

        vm.Timers.Add();
        vm.Timers.Add();
        vm.Timers.Add();
        vm.Timers.Add();

        Assert.Equal(["Add Timer", "Add Timer", "Add Timer", "Add Timer"], h.Prompts.Asked);
        Assert.Equal([ServiceTimers.BadNameReason, ServiceTimers.DuplicateReason("Countdown")], h.Prompts.Errors);
        Assert.Equal(["Countdown", "SermonEnd"], vm.Timers.Rows.Select(r => r.Name));
        Assert.Equal(ServiceTimersViewModel.NotUsed, Row(vm, "SermonEnd").UsedIn);
        Assert.True(Row(vm, "SermonEnd").CanRemove);
    }

    [Fact]
    public void TMR_001_remove_takes_away_an_unused_timer_only()
    {
        var vm = Defined();
        h.Prompts.Texts.Enqueue("Spare");
        vm.Timers.Add();

        vm.Timers.Remove("Countdown");
        vm.Timers.Remove("Spare");

        Assert.Equal(["Countdown"], vm.Service.Timers.Select(t => t.Name));
    }

    [Fact]
    public void TMR_002_TMR_005_TMR_006_TMR_013_each_setting_changes_the_timer()
    {
        var vm = Defined();
        var row = Row(vm, "Countdown");

        row.IsClock = true;
        row.TargetText = "10:30";
        row.ContinuesNegative = true;
        row.WarningText = "90";
        row.WarningColor = row.WarningColors.Single(c => c.Label == "Yellow");
        row.AutoStart = false;

        var timer = TimerOf(vm, "Countdown")!;
        Assert.Equal(TimerType.CountdownToClockTime, timer.Type);
        Assert.Equal(new TimeOnly(10, 30), timer.TargetClockTime);
        Assert.Equal(TimerEndBehavior.ContinueNegative, timer.EndBehavior);
        Assert.Equal(90, timer.WarningThresholdSeconds);
        Assert.Equal("#FFD700", timer.WarningColorHex);
        Assert.False(timer.AutoStartOnDisplay);
        Assert.Equal("10:30 AM", row.TargetText);
        Assert.Equal("1:30", row.WarningText);
        Assert.True(row.CannotStart);

        row.WarningColor = row.WarningColors.Single(c => c.Hex is null);
        Assert.Null(TimerOf(vm, "Countdown")!.WarningColorHex);
        Assert.Equal(90, TimerOf(vm, "Countdown")!.WarningThresholdSeconds);
    }

    [Theory]
    [InlineData("5", "5:00")]
    [InlineData("1:30:00", "1:30:00")]
    [InlineData("2:5", "2:05")]
    public void TMR_002_a_typed_duration_is_read_and_shown_in_its_usual_form(string typed, string shown)
    {
        var vm = Defined();
        var row = Row(vm, "Countdown");

        row.DurationText = typed;

        Assert.Equal(shown, row.DurationText);
        Assert.False(row.IsDurationBad);
    }

    [Fact]
    public void TMR_002_a_bad_entry_turns_the_field_red_and_changes_nothing()
    {
        var vm = Defined();
        var row = Row(vm, "Countdown");
        var before = vm.Service;

        row.DurationText = "five";
        row.WarningText = "-1";
        row.TargetText = "25:00";

        Assert.Same(before, vm.Service);
        Assert.True(row.IsDurationBad);
        Assert.True(row.IsWarningBad);
        Assert.True(row.IsTargetBad);
        Assert.Equal("five", row.DurationText); // kept as typed, to correct

        row.DurationText = "3:00";

        Assert.False(row.IsDurationBad);
        Assert.Equal(TimeSpan.FromMinutes(3), TimerOf(vm, "Countdown")!.Duration);
    }

    [Fact]
    public void TMR_006_a_color_from_a_file_that_isnt_on_the_list_is_offered_as_it_is()
    {
        var vm = Defined();
        var row = Row(vm, "Countdown");
        h.Prompts.Texts.Enqueue("Other");
        vm.Timers.Add();

        Row(vm, "Other").WarningColor = new WarningColorChoice("#E53935", "#E53935");

        Assert.Equal("#E53935", Row(vm, "Other").WarningColor!.Hex);
        Assert.Equal(ServiceTimerRow.StandardColors.Count + 1, Row(vm, "Other").WarningColors.Count);
        Assert.Equal(ServiceTimerRow.StandardColors, row.WarningColors);
    }

    [Fact]
    public void SAFE_003_each_timer_change_is_one_undo_step()
    {
        var vm = h.Edit();
        vm.Timers.Define("Countdown");
        Row(vm, "Countdown").DurationText = "2:00";
        Row(vm, "Countdown").DurationText = "2:00"; // the same value again changes nothing

        Assert.True(vm.IsDirty);
        vm.Undo();
        Assert.Equal(TimeSpan.FromMinutes(5), TimerOf(vm, "Countdown")!.Duration);
        Assert.Equal("5:00", Row(vm, "Countdown").DurationText);
        vm.Undo();
        Assert.Empty(vm.Service.Timers);
        Assert.True(Row(vm, "Countdown").IsNotDefined);
        Assert.False(vm.CanUndo);
    }
}
