using ChurchSlides.App.Settings;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Text;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Settings;

/// <summary>
/// Settings ▸ Timers (C5.1c decisions 3-5, moved from the Service editor's Timers tab) on the sample Library: ServiceStart
/// (shown by the "Service countdown" Show) and FiveMinutes (not used).
/// </summary>
public sealed class SettingsTimersViewModelTests : IDisposable
{
    private readonly SettingsHarness h = new();

    public void Dispose() => h.Dispose();

    private SettingsTimersViewModel Timers => h.Vm.Timers;

    private SettingsTimerRow Row(string name) => Timers.Rows.Single(r => r.Name == name);

    private CountdownTimer? OnDisk(string name) => TimerListEditing.Find(h.OnDisk(), name);

    /// <summary>The first slide of Amazing Grace changed to show <c>{{timer:ServiceStart}}</c> too, as an editor's save reports it.</summary>
    private void UseOnAmazingGrace()
    {
        var show = h.Loaded.FindShow(SampleLibrary.AmazingGraceId)!;
        var slide = show.Slides[0];
        var box = slide.TextBoxes[0] with
        {
            Content = new RichText { Paragraphs = [new Paragraph { Inlines = [new TokenRun { Token = new TimerToken { Name = "serviceStart" } }] }] },
        };
        h.Loaded.Put(show with { Slides = show.Slides.SetItem(0, slide with { TextBoxes = slide.TextBoxes.SetItem(0, box) }) });
        h.Vm.OnLibraryChanged(LibraryChanges.Own([show.Id]));
    }

    [Fact]
    public void TMR_001_the_tab_lists_the_librarys_timers_a_to_z_with_the_shows_that_use_them()
    {
        Assert.Equal(["FiveMinutes", "ServiceStart"], Timers.Rows.Select(r => r.Name));
        Assert.Equal(SettingsTimersViewModel.NotUsed, Row("FiveMinutes").UsedIn);
        Assert.Equal("Service countdown", Row("ServiceStart").UsedIn);

        var row = Row("ServiceStart");
        Assert.True(row.IsClock);
        Assert.Equal("10:30 AM", row.TargetText);
        Assert.True(row.HoldsAtZero);
        Assert.Equal("1:00", row.WarningText);
        Assert.Equal("Red", row.WarningColor!.Label);
        Assert.True(row.AutoStart);
        Assert.False(row.NeedsAction);
        Assert.False(h.Vm.IsDirty);
    }

    [Fact]
    public void TMR_001_used_in_follows_show_changes_and_keeps_the_row()
    {
        var row = Row("ServiceStart");

        UseOnAmazingGrace();

        Assert.Same(row, Row("ServiceStart")); // the same row, so the focus stays
        Assert.Equal("Amazing Grace, Service countdown", row.UsedIn);
    }

    [Fact]
    public void TMR_001_add_timer_asks_a_name_refuses_a_bad_or_taken_one_and_save_writes_library_json()
    {
        h.Prompts.TimerNames.Enqueue("Sermon End");
        h.Prompts.TimerNames.Enqueue("servicestart");
        h.Prompts.TimerNames.Enqueue(null);
        h.Prompts.TimerNames.Enqueue("SermonEnd");

        for (var i = 0; i < 4; i++) Timers.Add();

        Assert.Equal(["timer name", "timer name", "timer name", "timer name"], h.Prompts.Asked);
        Assert.Equal([TimerListEditing.BadNameReason, TimerListEditing.DuplicateReason("ServiceStart")], h.Prompts.Errors);
        Assert.Equal(["FiveMinutes", "SermonEnd", "ServiceStart"], Timers.Rows.Select(r => r.Name));
        Assert.Equal(SettingsTimersViewModel.NotUsed, Row("SermonEnd").UsedIn);
        Assert.Equal("5:00", Row("SermonEnd").DurationText); // TMR-006, TMR-013 defaults
        Assert.True(h.Vm.IsDirty);
        Assert.Null(OnDisk("SermonEnd")); // saved with the other Library settings

        Assert.True(h.Vm.Save());

        Assert.Equal(TimerListEditing.NewTimer("SermonEnd"), OnDisk("SermonEnd"));
        Assert.False(h.Vm.IsDirty);
    }

    [Fact]
    public void TMR_001_remove_takes_an_unused_timer_without_asking()
    {
        Timers.Remove("FiveMinutes");

        Assert.Empty(h.Prompts.Asked);
        Assert.Equal(["ServiceStart"], Timers.Rows.Select(r => r.Name));
        Assert.True(h.Vm.Save());
        Assert.Null(OnDisk("FiveMinutes"));
    }

    [Fact]
    public void TMR_001_remove_of_a_used_timer_asks_first_naming_the_shows()
    {
        UseOnAmazingGrace();
        h.Prompts.Confirms.Enqueue(false);
        h.Prompts.Confirms.Enqueue(true);

        Timers.Remove("ServiceStart");
        Assert.Equal(["FiveMinutes", "ServiceStart"], Timers.Rows.Select(r => r.Name));
        Assert.False(h.Vm.IsDirty);

        Timers.Remove("ServiceStart");

        Assert.Equal(
            [
                "Remove ServiceStart? 2 Shows use it: Amazing Grace, Service countdown. Their Timer boxes will be empty.",
                "Remove ServiceStart? 2 Shows use it: Amazing Grace, Service countdown. Their Timer boxes will be empty.",
            ],
            h.Prompts.Asked);
        Assert.Equal(["FiveMinutes"], Timers.Rows.Select(r => r.Name));
        Assert.Equal(
            "Remove Countdown? 1 Show uses it: Welcome. Their Timer boxes will be empty.",
            SettingsTimersViewModel.RemoveQuestion("Countdown", ["Welcome"]));
    }

    [Fact]
    public void TMR_012_without_start_when_displayed_the_hint_says_a_Start_Timer_Action_starts_it()
    {
        var row = Row("ServiceStart");

        row.AutoStart = false;

        Assert.True(row.NeedsAction);
        Assert.Equal("Starts only with a Start Timer Action.", SettingsTimerRow.NeedsActionHint);
    }

    [Fact]
    public void TMR_002_TMR_005_TMR_006_TMR_013_each_setting_changes_the_timer_and_save_writes_it()
    {
        var row = Row("FiveMinutes");

        row.IsClock = true;
        row.TargetText = "10:45";
        row.ContinuesNegative = true;
        row.WarningText = "90";
        row.WarningColor = row.WarningColors.Single(c => c.Label == "Yellow");
        row.AutoStart = false;

        Assert.Equal("10:45 AM", row.TargetText);
        Assert.Equal("1:30", row.WarningText);
        Assert.True(row.NeedsAction);
        Assert.True(h.Vm.Save());
        var timer = OnDisk("FiveMinutes")!;
        Assert.Equal(TimerType.CountdownToClockTime, timer.Type);
        Assert.Equal(new TimeOnly(10, 45), timer.TargetClockTime);
        Assert.Equal(TimeSpan.FromMinutes(5), timer.Duration); // the other type's value is kept
        Assert.Equal(TimerEndBehavior.ContinueNegative, timer.EndBehavior);
        Assert.Equal(90, timer.WarningThresholdSeconds);
        Assert.Equal("#FFD700", timer.WarningColorHex);
        Assert.False(timer.AutoStartOnDisplay);

        row.WarningColor = row.WarningColors.Single(c => c.Hex is null);
        Assert.True(h.Vm.Save());
        Assert.Null(OnDisk("FiveMinutes")!.WarningColorHex);
        Assert.Equal(90, OnDisk("FiveMinutes")!.WarningThresholdSeconds);
    }

    [Theory]
    [InlineData("5", "5:00")]
    [InlineData("1:30:00", "1:30:00")]
    [InlineData("2:5", "2:05")]
    public void TMR_002_a_typed_duration_is_read_and_shown_in_its_usual_form(string typed, string shown)
    {
        var row = Row("FiveMinutes");

        row.DurationText = typed;

        Assert.Equal(shown, row.DurationText);
        Assert.False(row.IsDurationBad);
    }

    [Fact]
    public void TMR_002_a_bad_entry_turns_the_field_red_and_changes_nothing()
    {
        var row = Row("FiveMinutes");

        row.DurationText = "five";
        row.WarningText = "-1";
        row.TargetText = "25:00";

        Assert.False(h.Vm.IsDirty);
        Assert.True(row.IsDurationBad);
        Assert.True(row.IsWarningBad);
        Assert.True(row.IsTargetBad);
        Assert.Equal("five", row.DurationText); // kept as typed, to correct

        row.DurationText = "3:00";

        Assert.False(row.IsDurationBad);
        Assert.True(h.Vm.IsDirty);
        row.DurationText = "5:00"; // back to the saved value
        Assert.False(h.Vm.IsDirty);
    }

    [Fact]
    public void TMR_006_a_color_from_a_file_that_isnt_on_the_list_is_offered_as_it_is()
    {
        var row = Row("FiveMinutes");

        row.WarningColor = new WarningColorChoice("#E53935", "#E53935");

        Assert.Equal("#E53935", row.WarningColor!.Hex);
        Assert.Equal(SettingsTimerRow.StandardColors.Count + 1, row.WarningColors.Count);
        Assert.Equal(SettingsTimerRow.StandardColors, Row("ServiceStart").WarningColors);
    }

    [Fact]
    public void LIB_001_timers_changed_on_another_computer_reload_a_clean_tab()
    {
        h.ChangedElsewhere(s => TimerListEditing.Add(s, "Thirty").Settings);

        Assert.Equal(["FiveMinutes", "ServiceStart", "Thirty"], Timers.Rows.Select(r => r.Name));
        Assert.False(h.Vm.IsDirty);
    }
}
