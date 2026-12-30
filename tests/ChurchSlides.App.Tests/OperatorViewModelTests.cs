using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Audio;
using ChurchSlides.Engine.Check;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Engine.Tests;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests;

/// <summary>The operator window's view-model against the sample Library in a temp folder (C2.2c).</summary>
public sealed class OperatorViewModelTests : IDisposable
{
    private static readonly DisplayInfo OneDisplay = new(@"\\.\DISPLAY1", new PixelRect(0, 0, 640, 400), IsPrimary: true, RefreshHz: 60);

    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-vm-" + Guid.NewGuid().ToString("N"));
    private readonly FakeClock clock = new();
    private string LibraryFolder => Path.Combine(root, "Library");
    private string LocalFolder => Path.Combine(root, "Local");

    public OperatorViewModelTests() => Assert.Empty(SampleSetup.Write(new FolderLibrary(LibraryFolder), Path.Combine(LocalFolder, "cache", "bibles"), SampleLibrary.Write));

    /// <summary>The image cache may still be writing a pre-rendered background when the test ends: retry, then leave it.</summary>
    public void Dispose()
    {
        for (var attempt = 0; attempt < 20 && Directory.Exists(root); attempt++)
        {
            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (IOException)
            {
                Thread.Sleep(50);
            }
        }
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    /// <summary>Answers the close question with <see cref="Close"/> and counts the questions (MODE-007).</summary>
    private sealed class FakeOperatorPrompts : IOperatorPrompts
    {
        public bool Close { get; set; }
        public int Asked { get; private set; }

        public bool ConfirmCloseWhileLive()
        {
            Asked++;
            return Close;
        }
    }

    private readonly FakeOperatorPrompts prompts = new();

    /// <summary>Runs a test on an STA thread with a dispatcher, against a fresh composition and view-model.</summary>
    private void WithViewModel(Action<OperatorViewModel, Composition> test, IAudioPlayer? audio = null) => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(LocalFolder, "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(LocalFolder), LibraryFolder, clock, [OneDisplay], log, audio: audio);
        using var vm = new OperatorViewModel(composition, log, prompts);
        test(vm, composition);
    });

    private static Button? ButtonFor(DependencyObject root, SlideRow row)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is Button { DataContext: SlideRow found } button && found == row) return button;
            if (ButtonFor(child, row) is { } nested) return nested;
        }
        return null;
    }

    private static PresentationState State(Composition composition) => composition.Session!.State;

    private static ServiceItemRow Row(OperatorViewModel vm, Func<ServiceItemRow, bool> match) => vm.Items.First(match);

    [Fact]
    public void REM_002_button_hidden_while_off() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(LocalFolder, "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(LocalFolder), LibraryFolder, clock, [OneDisplay], log);
        var remote = new Settings.FakeRemoteSwitch();
        using var vm = new OperatorViewModel(composition, log, prompts, remote);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        var opened = 0;
        vm.PhoneRemoteRequested += () => opened++;

        Assert.False(vm.IsRemoteOn);
        remote.Set(new RemoteStatus(RemoteRunState.PortInUse, 8088));
        Assert.False(vm.IsRemoteOn);
        remote.Set(new RemoteStatus(RemoteRunState.Running, 8088));
        Assert.True(vm.IsRemoteOn);
        Assert.Contains(nameof(OperatorViewModel.IsRemoteOn), changed);

        vm.PhoneRemoteCommand.Execute(null);
        Assert.Equal(1, opened);
    });

    [Fact]
    public void LIVE_004_LIVE_016_rows_mirror_the_items_and_their_slides_on_two_levels() => WithViewModel((vm, composition) =>
    {
        var sequence = State(composition).Sequence;
        Assert.Equal(sequence.Items.Length, vm.Items.Count);
        for (var i = 0; i < sequence.Items.Length; i++)
        {
            Assert.Equal(sequence.Items[i].ItemId, vm.Items[i].ItemId);
            Assert.Equal(i + 1, vm.Items[i].Number);
            Assert.Equal(sequence.Items[i].Slides.Select(s => s.SlideId), vm.Items[i].Slides.Select(s => s.SlideId));
        }

        var first = vm.Items[0];
        Assert.Equal(sequence.Items[0].Show!.Title, first.Title);
        Assert.Equal(sequence.Items[0].Show!.Slides[0].Label, first.Slides[0].Label);
    });

    [Fact]
    public void SHOW_009_operator_rows_show_the_title_color() => WithViewModel((vm, _) =>
    {
        var song = Row(vm, r => r.Title == "Morning Light"); // Verse 1, Chorus (chosen pink), Verse 2, Tag
        Assert.Equal(
            [SlideTitleColors.Blue.Hex, SlideTitleColors.Pink.Hex, SlideTitleColors.Blue.Hex, SlideTitleColors.Green.Hex],
            song.Slides.Select(s => s.TitleColor));
        Assert.Null(Row(vm, r => r.Title == "Welcome").Slides[0].TitleColor);
    });

    [Fact]
    public void LIVE_042_edit_raises_the_request_for_the_slide_with_its_place_in_the_show() => WithViewModel((vm, composition) =>
    {
        var grace = Row(vm, r => r.Title == "Amazing Grace");
        var requests = new List<(Id<Service> Service, SlideRef Slide, int Index)>();
        vm.EditSlideRequested += (service, slide, index) => requests.Add((service, slide, index));

        vm.EditSlideCommand.Execute(grace.Slides[1]);

        var (service, slide, index) = Assert.Single(requests);
        Assert.Equal(State(composition).Service.Id, service);
        Assert.Equal(grace.Slides[1].Ref, slide);
        Assert.Equal(1, index);
    });

    [Fact]
    public void LIVE_043_skip_on_a_shown_slide_and_include_on_a_skipped_one() => WithViewModel((vm, composition) =>
    {
        var grace = Row(vm, r => r.Title == "Amazing Grace");
        var requests = new List<(Id<Service> Service, SlideRef Slide, bool Skipped)>();
        vm.SkipRequested += (service, slide, skipped) => requests.Add((service, slide, skipped));
        Assert.False(grace.Slides[0].IsSkipped);
        Assert.True(grace.Slides[2].IsSkipped); // the catalog marks Verse 3 Skipped

        vm.SetSkippedCommand.Execute(grace.Slides[0]);
        vm.SetSkippedCommand.Execute(grace.Slides[2]);

        Assert.Equal([(State(composition).Service.Id, grace.Slides[0].Ref, true), (State(composition).Service.Id, grace.Slides[2].Ref, false)], requests);
    });

    [Fact]
    public void SVC_025_LIVE_043_skip_is_disabled_with_the_reason_on_a_cued_show() => WithViewModel((vm, _) =>
    {
        var cued = Row(vm, r => r.Title == "River of Grace");
        var requests = 0;
        vm.SkipRequested += (_, _, _) => requests++;

        Assert.All(cued.Slides, s => Assert.Equal(SkipRules.CuedAudioReason, s.SkipBlockedReason));
        Assert.False(vm.SetSkippedCommand.CanExecute(cued.Slides[0]));
        Assert.True(vm.EditSlideCommand.CanExecute(cued.Slides[0])); // Edit… stays allowed
        Assert.Null(Row(vm, r => r.Title == "Amazing Grace").Slides[0].SkipBlockedReason);
        Assert.Equal(0, requests);
    });

    [Fact]
    public void SVC_021_LIVE_043_skip_is_disabled_with_the_reason_on_a_scripture_reading() => WithViewModel((vm, _) =>
    {
        var reading = Row(vm, r => r.ItemId == SampleLibrary.ScriptureReadingId);

        Assert.NotEmpty(reading.Slides);
        Assert.All(reading.Slides, s => Assert.Equal(SkipRules.ScriptureReason, s.SkipBlockedReason));
        Assert.False(vm.SetSkippedCommand.CanExecute(reading.Slides[0]));
        Assert.True(vm.EditSlideCommand.CanExecute(reading.Slides[0])); // Edit… stays allowed
    });

    [Fact]
    public void LIB_007_the_notice_goes_when_the_library_folder_is_back_unchanged() => WithViewModel((vm, _) =>
    {
        const string notice = "The Library folder can't be reached. Presenting goes on from memory.";
        var away = Path.Combine(root, "Away");

        Directory.Move(LibraryFolder, away);
        Dispatching.Until(() => vm.Notices.Contains(notice));
        Directory.Move(away, LibraryFolder);

        Dispatching.Until(() => !vm.Notices.Contains(notice));
    });

    [Fact]
    public void LIVE_042_LIVE_043_the_slide_context_menu_has_edit_and_skip_or_include_with_the_reason_when_disabled() => WithViewModel((vm, composition) =>
    {
        var window = new MainWindow(vm, new SystemReadout(composition.Frames), composition.CurrentPreview, composition.NextPreview)
        {
            Left = -20000,
            Top = -20000,
            WindowState = WindowState.Normal,
            ShowActivated = false,
        };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        var grace = Row(vm, r => r.Title == "Amazing Grace");
        var cued = Row(vm, r => r.Title == "River of Grace");

        List<MenuItem> MenuOf(SlideRow row)
        {
            Dispatching.Until(() => ButtonFor(window, row) is not null);
            var menu = ButtonFor(window, row)!.ContextMenu!;
            menu.PlacementTarget = ButtonFor(window, row);
            menu.IsOpen = true;
            Dispatching.Until(() => menu.IsOpen);
            var items = menu.Items.OfType<MenuItem>().ToList();
            menu.IsOpen = false;
            return items;
        }

        var shown = MenuOf(grace.Slides[0]);
        Assert.Equal(["Edit…", "Skip"], shown.Select(i => i.Header));
        Assert.All(shown, i => Assert.True(i.IsEnabled));
        Assert.Equal("Include", MenuOf(grace.Slides[2])[1].Header); // Verse 3 is Skipped
        var blocked = MenuOf(cued.Slides[0]);
        Assert.True(blocked[0].IsEnabled);
        Assert.False(blocked[1].IsEnabled);
        Assert.Equal(SkipRules.CuedAudioReason, blocked[1].ToolTip);
        window.Close();
    });

    [Fact]
    public void LIVE_043_no_menu_on_placeholders_and_missing_shows_because_they_have_no_slide_rows() => WithViewModel((vm, _) =>
        Assert.All(vm.Items.Where(r => r.Status is "Empty Placeholder" or "Missing show"), r => Assert.Empty(r.Slides)));

    [Fact]
    public void LIVE_006_item_rows_show_their_status_kind_and_modified_flag() => WithViewModel((vm, _) =>
    {
        Assert.Contains(vm.Items, r => r.Kind == "Song");
        Assert.Contains(vm.Items, r => r.Kind == "Presentation");
        var placeholder = Row(vm, r => r.Status == "Empty Placeholder");
        Assert.Contains("Response song", placeholder.Title);
        Assert.Empty(placeholder.Slides);
        Assert.Equal(SampleLibrary.MissingShowTitle, Assert.Single(vm.Items, r => r.Status == "Missing show").Title); // SVC-026
        Assert.Single(vm.Items, r => r.CopyNote == ServiceItemRow.ModifiedNote); // the Show Copy (SVC-022)
    });

    [Fact]
    public void LIVE_017_skipped_slides_are_flagged() => WithViewModel((vm, composition) =>
    {
        var skipped = State(composition).Sequence.Items.SelectMany(i => i.Slides).Where(s => s.IsSkipped).Select(s => s.SlideId).ToHashSet();
        Assert.NotEmpty(skipped);
        foreach (var slide in vm.Items.SelectMany(i => i.Slides))
            Assert.Equal(skipped.Contains(slide.SlideId), slide.IsSkipped);
    });

    [Fact]
    public void DEC_021_clicking_a_slide_while_not_presenting_only_selects_it() => WithViewModel((vm, composition) =>
    {
        var slide = vm.Items[1].Slides[1];

        vm.ClickSlideCommand.Execute(slide);

        Assert.False(State(composition).IsPresenting);
        Assert.True(slide.IsSelected);
        Assert.False(slide.IsCurrent);
        Assert.True(composition.OutputStage.Showing.IsBlack);
        Assert.Single(vm.Items.SelectMany(i => i.Slides), s => s.IsSelected);
    });

    [Theory]
    [InlineData(true, ServiceMode.Live)]
    [InlineData(false, ServiceMode.Rehearse)]
    public void MODE_005_go_live_and_rehearse_start_presenting_in_their_mode(bool goLive, ServiceMode mode) => WithViewModel((vm, composition) =>
    {
        Assert.False(vm.IsLive || vm.IsRehearsing);
        var (pressed, other) = goLive ? (vm.GoLiveCommand, vm.RehearseCommand) : (vm.RehearseCommand, vm.GoLiveCommand);
        pressed.Execute(null);

        Assert.True(vm.IsPresenting);
        Assert.Equal(mode, State(composition).Mode);
        Assert.Equal((goLive, !goLive), (vm.IsLive, vm.IsRehearsing)); // the pressed button lights up as the Mode indicator
        Assert.Equal(!goLive, other.CanExecute(null)); // Rehearse greyed while Live; Go Live stays on while Rehearsing (MODE-002)
        Assert.True(pressed.CanExecute(null));

        pressed.Execute(null); // pressing the lit button again stops presenting (G1a, in place of a Stop button)
        if (goLive)
            pressed.Execute(null); // Live needs a second click (MODE-006)
        Assert.False(vm.IsPresenting);
        Assert.False(vm.IsLive || vm.IsRehearsing);
    });

    [Fact]
    public void MODE_002_Go_Live_while_Rehearsing_switches_to_Live_and_keeps_presenting() => WithViewModel((vm, composition) =>
    {
        vm.RehearseCommand.Execute(null);
        vm.NextCommand.Execute(null);
        var current = State(composition).Current;

        vm.GoLiveCommand.Execute(null);

        Assert.True(vm.IsPresenting);
        Assert.True(vm.IsLive);
        Assert.False(vm.IsRehearsing);
        Assert.False(vm.IsEndLiveArmed); // the switch is one click and shows no label
        Assert.Equal(current, State(composition).Current);
        Assert.False(vm.RehearseCommand.CanExecute(null)); // leaving Live is MODE-006
        Assert.Single(Directory.GetFiles(composition.Library.Layout.UsageLogFolder)); // CCLI-010: the log is written
    });

    [Fact]
    public void MODE_006_the_first_click_on_the_lit_Go_Live_button_only_shows_the_label() => WithViewModel((vm, _) =>
    {
        vm.GoLiveCommand.Execute(null);
        Assert.False(vm.IsEndLiveArmed);

        vm.GoLiveCommand.Execute(null);

        Assert.True(vm.IsLive);
        Assert.True(vm.IsEndLiveArmed);
        Assert.Equal("Click again to end Live", OperatorViewModel.EndLiveLabel);
    });

    [Fact]
    public void MODE_006_a_second_click_within_10_s_ends_Live() => WithViewModel((vm, _) =>
    {
        vm.GoLiveCommand.Execute(null);
        vm.GoLiveCommand.Execute(null);
        clock.Now += TimeSpan.FromSeconds(9.9);

        vm.GoLiveCommand.Execute(null);

        Assert.False(vm.IsPresenting);
        Assert.False(vm.IsEndLiveArmed);
    });

    [Fact]
    public void MODE_006_the_label_goes_after_10_s_and_the_next_click_shows_it_again() => WithViewModel((vm, composition) =>
    {
        vm.GoLiveCommand.Execute(null);
        vm.GoLiveCommand.Execute(null);
        var changes = new List<string?>();
        vm.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        clock.Now += TimeSpan.FromSeconds(10);
        composition.OnSecond(); // the SecondTicker does this each second

        Assert.False(vm.IsEndLiveArmed);
        Assert.Contains(nameof(OperatorViewModel.IsEndLiveArmed), changes);
        vm.GoLiveCommand.Execute(null);
        Assert.True(vm.IsLive); // a click after the label went only shows it again
        Assert.True(vm.IsEndLiveArmed);
    });

    [Fact]
    public void MODE_006_the_label_goes_when_presenting_ends_another_way() => WithViewModel((vm, composition) =>
    {
        vm.GoLiveCommand.Execute(null);
        vm.GoLiveCommand.Execute(null);

        composition.Session!.StopPresenting(CommandOrigin.Operator);

        Assert.False(vm.IsEndLiveArmed);
        vm.GoLiveCommand.Execute(null);
        Assert.True(vm.IsLive);
        Assert.False(vm.IsEndLiveArmed); // starting again is one click and shows no label
    });

    [Fact]
    public void MODE_006_Rehearse_stops_with_one_click() => WithViewModel((vm, _) =>
    {
        vm.RehearseCommand.Execute(null);

        vm.RehearseCommand.Execute(null);

        Assert.False(vm.IsPresenting);
        Assert.False(vm.IsEndLiveArmed);
    });

    [Fact]
    public void MODE_007_closing_while_Live_asks_and_Cancel_keeps_presenting() => WithViewModel((vm, _) =>
    {
        vm.GoLiveCommand.Execute(null);
        prompts.Close = false;

        Assert.False(vm.ConfirmClose());

        Assert.Equal(1, prompts.Asked);
        Assert.True(vm.IsLive);
    });

    [Fact]
    public void MODE_007_closing_while_Live_and_answering_Close_closes() => WithViewModel((vm, _) =>
    {
        vm.GoLiveCommand.Execute(null);
        prompts.Close = true;

        Assert.True(vm.ConfirmClose());
        Assert.Equal(1, prompts.Asked);
    });

    [Fact]
    public void MODE_007_closing_while_Rehearsing_or_not_presenting_does_not_ask() => WithViewModel((vm, _) =>
    {
        Assert.True(vm.ConfirmClose());
        vm.RehearseCommand.Execute(null);
        Assert.True(vm.ConfirmClose());

        Assert.Equal(0, prompts.Asked);
    });

    [Fact]
    public void LIVE_009_go_live_starts_at_the_selected_slide_and_marks_it_current() => WithViewModel((vm, composition) =>
    {
        var slide = vm.Items[1].Slides[1];
        vm.ClickSlideCommand.Execute(slide);

        vm.GoLiveCommand.Execute(null);

        Assert.Equal(slide.Ref, State(composition).Current);
        var current = Assert.Single(vm.Items.SelectMany(i => i.Slides), s => s.IsCurrent);
        Assert.Equal(slide.Ref, current.Ref);
        Assert.DoesNotContain(vm.Items.SelectMany(i => i.Slides), s => s.IsSelected);
        Assert.Single(vm.Items, i => i.IsCurrent);
        Assert.Equal($"Show 2 of {vm.Items.Count} · Slide 2 of {vm.Items[1].Slides.Count}", vm.Position);
    });

    [Fact]
    public void LIVE_004_clicking_a_slide_while_presenting_displays_it() => WithViewModel((vm, composition) =>
    {
        vm.GoLiveCommand.Execute(null);
        var slide = vm.Items[2].Slides[0];

        vm.ClickSlideCommand.Execute(slide);

        Assert.Equal(slide.Ref, State(composition).Current);
        Assert.True(slide.IsCurrent);
    });

    [Fact]
    public void LIVE_017_clicking_a_skipped_slide_while_presenting_displays_it() => WithViewModel((vm, composition) =>
    {
        vm.GoLiveCommand.Execute(null);
        var skipped = vm.Items.SelectMany(i => i.Slides).First(s => s.IsSkipped);

        vm.ClickSlideCommand.Execute(skipped);

        Assert.Equal(skipped.Ref, State(composition).Current);
    });

    [Fact]
    public void LIVE_016_clicking_an_item_header_goes_to_its_first_displayable_slide() => WithViewModel((vm, composition) =>
    {
        vm.GoLiveCommand.Execute(null);
        var item = vm.Items[2];

        vm.ClickItemCommand.Execute(item);

        Assert.Equal(State(composition).Sequence.FirstDisplayableOf(item.ItemId), State(composition).Current);
    });

    [Fact]
    public void LIVE_006_clicking_the_header_of_an_item_with_nothing_displayable_does_nothing() => WithViewModel((vm, composition) =>
    {
        vm.GoLiveCommand.Execute(null);
        var before = State(composition).Current;

        vm.ClickItemCommand.Execute(Row(vm, r => r.Status == "Empty Placeholder"));
        vm.ClickItemCommand.Execute(Row(vm, r => r.Status == "Missing show"));

        Assert.Equal(before, State(composition).Current);
    });

    [Fact]
    public void LIVE_005_LIVE_016_navigation_commands_move_through_the_service() => WithViewModel((vm, composition) =>
    {
        vm.GoLiveCommand.Execute(null);
        var first = State(composition).Current;

        vm.NextCommand.Execute(null);
        Assert.NotEqual(first, State(composition).Current);
        vm.PreviousCommand.Execute(null);
        Assert.Equal(first, State(composition).Current);
        vm.NextItemCommand.Execute(null);
        Assert.Equal(vm.Items[1].ItemId, State(composition).Current!.Value.ItemId);
        vm.PreviousItemCommand.Execute(null);
        Assert.Equal(vm.Items[0].ItemId, State(composition).Current!.Value.ItemId);
    });

    [Fact]
    public void LIVE_013_only_one_screen_button_is_active() => WithViewModel((vm, _) =>
    {
        vm.GoLiveCommand.Execute(null);
        Assert.False(vm.IsBlack || vm.IsClear || vm.IsLogo);

        vm.BlackCommand.Execute(null);
        Assert.True(vm.IsBlack);
        vm.LogoCommand.Execute(null);
        Assert.True(vm.IsLogo);
        Assert.False(vm.IsBlack);
        vm.ClearCommand.Execute(null);
        Assert.True(vm.IsClear);
        Assert.False(vm.IsLogo);
        vm.ClearCommand.Execute(null); // a toggle: back to Normal
        Assert.False(vm.IsBlack || vm.IsClear || vm.IsLogo);
    });

    [Fact]
    public void LIVE_020_hotkeys_run_the_same_commands() => WithViewModel((vm, composition) =>
    {
        vm.GoLiveCommand.Execute(null);
        var first = State(composition).Current;

        vm.Press(Hotkey.Next);
        Assert.NotEqual(first, State(composition).Current);
        vm.Press(Hotkey.Previous);
        Assert.Equal(first, State(composition).Current);
        vm.Press(Hotkey.Black);
        Assert.Equal(ScreenState.Black, State(composition).Screen);
        vm.Press(Hotkey.Logo);
        Assert.Equal(ScreenState.Logo, State(composition).Screen);
        vm.Press(Hotkey.Clear);
        Assert.Equal(ScreenState.Clear, State(composition).Screen);
    });

    [Fact]
    public void Decision_5_the_service_drop_down_lists_services_and_is_disabled_while_presenting() => WithViewModel((vm, _) =>
    {
        var choice = Assert.Single(vm.Services);
        Assert.Equal(SampleLibrary.ServiceId, choice.Id);
        Assert.Same(choice, vm.SelectedService);
        Assert.Contains("Sunday Service", choice.Label);
        Assert.True(vm.CanChooseService);

        vm.RehearseCommand.Execute(null);

        Assert.False(vm.CanChooseService);
    });

    [Fact]
    public void LIVE_002_the_output_fallback_notice_is_shown() => WithViewModel((vm, composition) =>
    {
        Assert.NotNull(composition.Placement.Notice); // one display: windowed
        Assert.Contains(composition.Placement.Notice, vm.Notices);
    });

    [Fact]
    public void LIVE_040_a_library_change_to_the_current_show_updates_rows_and_keeps_position() => WithViewModel((vm, composition) =>
    {
        vm.ClickSlideCommand.Execute(vm.Items[1].Slides[1]);
        vm.GoLiveCommand.Execute(null);
        var current = State(composition).Current!.Value;
        var showId = State(composition).Sequence.Items[1].Show!.Id;

        var library = new FolderLibrary(LibraryFolder);
        var loaded = library.Shows.Load(showId)!;
        var show = loaded.Result.Value!;
        var renamed = show with { Slides = show.Slides.SetItem(0, show.Slides[0] with { Label = "Renamed" }) };
        Assert.Equal(SaveOutcome.Saved, library.Shows.Save(renamed, loaded.Stamp).Outcome);
        Dispatching.Until(() =>
        {
            clock.Now = clock.Now.AddSeconds(1); // the debouncer's quiet period runs on the clock
            return vm.Items[1].Slides[0].Label == "Renamed";
        });

        Assert.Equal(current, State(composition).Current);
        Assert.True(vm.Items[1].Slides[1].IsCurrent);
        Assert.True(vm.IsPresenting);
    });

    [Fact]
    public void CAT_005_catalog_asks_the_app_for_the_catalog_window_even_while_presenting() => WithViewModel((vm, composition) =>
    {
        var asked = 0;
        vm.CatalogRequested += () => asked++;
        composition.Session!.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);

        Assert.True(vm.CatalogCommand.CanExecute(null));
        vm.CatalogCommand.Execute(null);

        Assert.Equal(1, asked);
    });

    [Fact]
    public void TPL_001_templates_asks_the_app_for_the_templates_window_even_while_presenting() => WithViewModel((vm, composition) =>
    {
        var asked = 0;
        vm.TemplatesRequested += () => asked++;
        composition.Session!.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);

        Assert.True(vm.TemplatesCommand.CanExecute(null));
        vm.TemplatesCommand.Execute(null);

        Assert.Equal(1, asked);
    });

    [Fact]
    public void SVC_001_services_and_edit_service_ask_the_app_for_their_windows_even_while_presenting() => WithViewModel((vm, composition) =>
    {
        var services = 0;
        var edited = new List<Domain.Id<Service>>();
        vm.ServicesRequested += () => services++;
        vm.EditServiceRequested += edited.Add;
        composition.Session!.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);

        vm.ServicesCommand.Execute(null);
        Assert.True(vm.EditServiceCommand.CanExecute(null));
        vm.EditServiceCommand.Execute(null);

        Assert.Equal(1, services);
        Assert.Equal([SampleLibrary.ServiceId], edited);
    });

    private const string PlaySong = "play media/audio/river-of-grace.mp3 0-end";

    /// <summary>Presents and goes to the cued sample song (River of Grace) as the operator.</summary>
    private static ServiceItemRow PresentTheSong(OperatorViewModel vm)
    {
        if (!vm.IsPresenting)
            vm.GoLiveCommand.Execute(null);
        var song = Row(vm, r => r.Title == "River of Grace");
        vm.ClickItemCommand.Execute(song);
        return song;
    }

    [Fact]
    public void AUD_013_indicator_shows_the_playing_show_from_another_item()
    {
        var player = new FakeAudioPlayer(_ => { });
        WithViewModel((vm, composition) =>
        {
            Assert.False(vm.IsAudioPlaying);
            Assert.Equal("", vm.AudioText);
            var song = PresentTheSong(vm);
            vm.PlayAudioCommand.Execute(null);
            player.Position = TimeSpan.FromSeconds(83);
            composition.Session!.ReportAudioPosition();

            var other = vm.Items.First(r => r != song && r.Slides.Count > 0);
            composition.Session.GoToItem(other.ItemId, CommandOrigin.Automation); // an Automation move keeps the song (DEC-020)

            Assert.True(other.IsCurrent);
            Assert.True(vm.IsAudioPlaying);
            Assert.Equal("River of Grace  1:23 / 4:00", vm.AudioText);
            Assert.True(vm.StopAudioCommand.CanExecute(null));
            Assert.Equal("Restart", vm.PlayAudioLabel);
        }, player);
    }

    [Fact]
    public void AUD_013_play_on_an_item_with_audio_restart_and_stop_while_playing()
    {
        var log = new List<string>();
        var player = new FakeAudioPlayer(log.Add);
        WithViewModel((vm, composition) =>
        {
            vm.GoLiveCommand.Execute(null);
            Assert.False(vm.ShowsPlayAudio); // the first item has no audio and nothing has played
            var song = PresentTheSong(vm);

            Assert.True(vm.ShowsPlayAudio);
            Assert.Equal("Play", vm.PlayAudioLabel);
            Assert.False(vm.StopAudioCommand.CanExecute(null));
            vm.PlayAudioCommand.Execute(null);
            Assert.Equal("Restart", vm.PlayAudioLabel);
            Assert.True(vm.StopAudioCommand.CanExecute(null));

            vm.NextCommand.Execute(null);
            vm.PlayAudioCommand.Execute(null); // Restart: back to the first slide, playing from Trim Start
            Assert.Equal(song.Slides[0].Ref, State(composition).Current);

            vm.StopAudioCommand.Execute(null);
            Assert.False(vm.IsAudioPlaying);
            Assert.Equal("Play", vm.PlayAudioLabel);

            vm.PlayAudioCommand.Execute(null);
            vm.NextItemCommand.Execute(null); // the operator moves on: audio fades out (DEC-020, AUD-022)
            Assert.False(vm.IsAudioPlaying);
            Assert.False(vm.ShowsPlayAudio); // Restart only while playing (owner, 2026-12-02)
            Assert.False(vm.PlayAudioCommand.CanExecute(null));

            Assert.Equal([PlaySong, "stop", PlaySong, "fade", "cut fading", PlaySong, "fade"], log); // Restart cuts, Stop and moving on fade (AUD-022)
        }, player);
    }

    [Fact]
    public void AUD_013_header_marks_the_playing_item() => WithViewModel((vm, _) =>
    {
        var song = PresentTheSong(vm);
        Assert.False(song.IsAudioPlaying);

        vm.PlayAudioCommand.Execute(null);

        Assert.True(song.IsAudioPlaying);
        Assert.Single(vm.Items, r => r.IsAudioPlaying);
        vm.StopAudioCommand.Execute(null);
        Assert.DoesNotContain(vm.Items, r => r.IsAudioPlaying);
    }, new FakeAudioPlayer(_ => { }));

    [Fact]
    public void SAFE_006_missing_audio_file_shows_the_notice()
    {
        var player = new FakeAudioPlayer(_ => { });
        player.Missing.Add("media/audio/river-of-grace.mp3");
        WithViewModel((vm, _) =>
        {
            var song = PresentTheSong(vm);

            vm.PlayAudioCommand.Execute(null);

            Assert.Contains("Audio file missing: media/audio/river-of-grace.mp3", vm.Notices);
            Assert.False(vm.IsAudioPlaying);
            vm.NextCommand.Execute(null); // the slides go on
            Assert.True(song.Slides[1].IsCurrent);
        }, player);
    }

    [Fact]
    public void SAFE_006_device_change_shows_audio_stopped()
    {
        var player = new FakeAudioPlayer(_ => { });
        WithViewModel((vm, _) =>
        {
            PresentTheSong(vm);
            vm.PlayAudioCommand.Execute(null);

            player.RunOut(AudioEndReason.DeviceChanged); // the composition posts the end to the UI thread
            Dispatching.Until(() => !vm.IsAudioPlaying);

            Assert.Contains("Audio stopped: output device changed", vm.Notices);
            Assert.True(vm.IsPresenting);
        }, player);
    }

    [Fact]
    public void AUD_013_the_toolbar_has_the_audio_indicator() => WithViewModel((vm, composition) =>
    {
        var window = new MainWindow(vm, new SystemReadout(composition.Frames), composition.CurrentPreview, composition.NextPreview)
        {
            Left = -20000,
            Top = -20000,
            WindowState = WindowState.Normal,
            ShowActivated = false,
        };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        var play = (Button)window.FindName("PlayAudioButton");
        var stop = (Button)window.FindName("StopAudioButton");

        Assert.Equal(Visibility.Visible, ((FrameworkElement)window.FindName("AudioNote")).Visibility);
        Assert.Equal(Visibility.Collapsed, play.Visibility);
        Assert.Equal(Visibility.Collapsed, stop.Visibility);

        PresentTheSong(vm);
        vm.PlayAudioCommand.Execute(null);
        Dispatching.For(20);

        Assert.Equal(Visibility.Visible, play.Visibility);
        Assert.Equal("Restart", play.Content);
        Assert.Equal(Visibility.Visible, stop.Visibility);
        Assert.StartsWith("River of Grace", ((TextBlock)window.FindName("AudioText")).Text);
        window.Close();
    }, new FakeAudioPlayer(_ => { }));

    [Fact]
    public void MODE_006_the_label_shows_under_Go_Live_without_changing_the_toolbar_height() => WithViewModel((vm, composition) =>
    {
        var window = new MainWindow(vm, new SystemReadout(composition.Frames), composition.CurrentPreview, composition.NextPreview)
        {
            Left = -20000,
            Top = -20000,
            WindowState = WindowState.Normal,
            ShowActivated = false,
        };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        var label = (FrameworkElement)window.FindName("EndLiveLabel");
        var toolbar = (FrameworkElement)window.FindName("Toolbar");
        vm.GoLiveCommand.Execute(null);
        Dispatching.For(20);
        var height = toolbar.ActualHeight;
        Assert.Equal(Visibility.Collapsed, label.Visibility);

        vm.GoLiveCommand.Execute(null);
        Dispatching.For(20);

        Assert.Equal(Visibility.Visible, label.Visibility);
        Assert.Equal(height, toolbar.ActualHeight);
        Assert.True(label.TranslatePoint(new Point(), toolbar).Y >= height, "the label hangs below the toolbar");
        window.Close();
    });

    [Fact]
    public void ACT_043_AS_04_the_pending_line_shows_the_soonest_delayed_action_and_counts_down() => WithViewModel((vm, composition) =>
    {
        Assert.False(vm.HasPending);
        vm.GoLiveCommand.Execute(null); // the sample's first item: the Service countdown, auto-advancing every 8 s

        Assert.True(vm.HasPending);
        Assert.Equal("Next slide in 8 s", vm.PendingText);
        clock.Now += TimeSpan.FromSeconds(2.5);
        Assert.Equal("Next slide in 6 s", vm.PendingText); // rounded up: never 0 while waiting

        clock.Now += TimeSpan.FromSeconds(5.5);
        composition.Session!.RunDueActions(); // the App's ActionWaker does this at the due time
        Assert.Equal("Slide 2 of 3", vm.Position[^12..]);
        clock.Now += TimeSpan.FromSeconds(8);
        composition.Session.RunDueActions();
        Assert.Equal("Go to slide 1. Countdown in 8 s", vm.PendingText); // the last slide goes back to the first

        vm.GoLiveCommand.Execute(null); // Stop presenting cancels every pending Action (ACT-004); Live takes two clicks (MODE-006)
        vm.GoLiveCommand.Execute(null);
        Assert.False(vm.HasPending);
        Assert.Equal("", vm.PendingText);
    });

    [Theory]
    [InlineData(0.2, "1 s")]
    [InlineData(59, "59 s")]
    [InlineData(90, "1:30")]
    [InlineData(3600, "1:00:00")]
    public void ACT_043_time_left_is_whole_seconds_rounded_up(double seconds, string expected) =>
        Assert.Equal(expected, OperatorViewModel.TimeLeft(TimeSpan.FromSeconds(seconds)));

    [Fact]
    public void ACT_040_a_zero_delay_loop_shows_the_paused_notice_until_another_item_is_current() => WithViewModel((vm, composition) =>
    {
        // Welcome: slide 1 goes on to slide 2 at once, slide 2 back to slide 1 at once.
        var welcome = composition.Loaded.Shows.Single(s => s.Title == "Welcome");
        TriggeredAction At(Command command) => new() { Trigger = new SlideDisplayed(), Commands = [command] };
        composition.ApplySavedShow(welcome with
        {
            Slides = [welcome.Slides[0] with { Actions = [At(new NextSlide())] }, welcome.Slides[1] with { Actions = [At(new PreviousSlide())] }],
        });
        vm.GoLiveCommand.Execute(null);
        Assert.DoesNotContain(OperatorViewModel.ActionsPausedNotice, vm.Notices);

        vm.ClickItemCommand.Execute(Row(vm, r => r.Title == "Welcome"));

        Assert.NotNull(State(composition).ActionsPausedItemId);
        Assert.Contains(OperatorViewModel.ActionsPausedNotice, vm.Notices);
        Assert.Equal("Automation paused for this Show: Actions changed slides too quickly", OperatorViewModel.ActionsPausedNotice);
        vm.NextItemCommand.Execute(null);
        Assert.DoesNotContain(OperatorViewModel.ActionsPausedNotice, vm.Notices);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CHK_004_DEC_012_presenting_starts_at_once_and_the_check_opens_afterwards_with_warnings(bool goLive) => WithViewModel((vm, composition) =>
    {
        (goLive ? vm.GoLiveCommand : vm.RehearseCommand).Execute(null);

        Assert.True(vm.IsPresenting); // nothing waited for the check
        Assert.False(vm.IsCheckOpen);
        Assert.Empty(vm.Check.Rows);

        Dispatching.Until(() => vm.IsCheckOpen);
        // The sample's Placeholder, missing Show and audio file, and one display only (LIVE-002).
        Assert.Equal(
            [CheckRules.Placeholder, CheckRules.MissingShow, CheckRules.MissingMedia, CheckRules.OutputDisplay],
            vm.Check.Rows.Select(r => r.Warning.Rule));
    });

    [Fact]
    public void CHK_004_the_panel_stays_closed_when_every_warning_is_dismissed() => WithViewModel((vm, _) =>
    {
        vm.CheckCommand.Execute(null);
        while (vm.Check.Rows.Count > 0)
            vm.Check.DismissCommand.Execute(vm.Check.Rows[0]);
        vm.CheckCommand.Execute(null);
        Assert.False(vm.IsCheckOpen);

        vm.RehearseCommand.Execute(null);
        Dispatching.For(200);

        Assert.False(vm.IsCheckOpen);
        Assert.Equal("4 dismissed", vm.Check.DismissedText);
    });

    [Fact]
    public void CHK_004_switching_Rehearse_to_Live_does_not_run_the_check_again() => WithViewModel((vm, _) =>
    {
        vm.RehearseCommand.Execute(null);
        Dispatching.Until(() => vm.IsCheckOpen);
        vm.CheckCommand.Execute(null);

        vm.GoLiveCommand.Execute(null);
        Dispatching.For(200);

        Assert.True(vm.IsLive);
        Assert.False(vm.IsCheckOpen);
    });

    [Fact]
    public void CHK_001_a_reading_whose_new_reference_cant_be_read_is_listed_while_it_shows_the_old_slides() => WithViewModel((vm, composition) =>
    {
        var sources = composition.ScriptureEditing().Sources();
        void Type(string reference)
        {
            var service = State(composition).Service;
            composition.ApplySavedService(service with
            {
                Items = [.. service.Items.Select(i => i is ScriptureItem s ? ScriptureItems.SetReference(s, reference, sources).Item : i)],
            });
            vm.Check.Run();
        }
        bool Listed() => vm.Check.Rows.Any(r => r.Warning.Rule == CheckRules.ScriptureReference);

        Type("Rom 8:28-30");
        Assert.False(Listed());

        Type("Jhon 3:16");
        Assert.True(Listed());
    });

    [Fact]
    public void CHK_001_the_Check_button_opens_the_panel_running_the_check_and_closes_it() => WithViewModel((vm, _) =>
    {
        Assert.True(vm.CheckCommand.CanExecute(null));

        vm.CheckCommand.Execute(null);
        Assert.True(vm.IsCheckOpen);
        Assert.Equal("Check: 4 warnings", vm.Check.Header);

        vm.CheckCommand.Execute(null);
        Assert.False(vm.IsCheckOpen);
    });

    [Fact]
    public void CHK_001_the_Check_button_is_greyed_with_no_Service()
    {
        Directory.Delete(Path.Combine(LibraryFolder, "services"), recursive: true);
        WithViewModel((vm, composition) =>
        {
            Assert.Null(composition.Session);
            Assert.False(vm.CheckCommand.CanExecute(null));
        });
    }

    [Fact]
    public void CHK_003_a_slide_warning_opens_the_slide_and_an_item_warning_the_Service_Editor() => WithViewModel((vm, composition) =>
    {
        var serviceId = State(composition).Service.Id;
        var grace = Row(vm, r => r.Title == "Amazing Grace");
        var slides = new List<(Id<Service>, SlideRef, int)>();
        var items = new List<(Id<Service>, Id<ServiceItem>)>();
        vm.EditSlideRequested += (service, slide, index) => slides.Add((service, slide, index));
        vm.EditItemRequested += (service, item) => items.Add((service, item));

        vm.OpenWarning(new CheckWarning(CheckRules.Overflow, "t", "m", grace.ItemId, grace.Slides[1].SlideId));
        vm.OpenWarning(new CheckWarning(CheckRules.SongCcli, "t", "m", grace.ItemId));
        vm.OpenWarning(new CheckWarning(CheckRules.Overflow, "t", "m", grace.ItemId, Id<Slide>.New())); // slide gone since

        Assert.Equal([(serviceId, grace.Slides[1].Ref, grace.Slides[1].Index)], slides);
        Assert.Equal([(serviceId, grace.ItemId), (serviceId, grace.ItemId)], items);
    });

    [Fact]
    public void CHK_001_the_panel_sits_below_the_Next_preview_with_the_Check_button_after_Edit_Service() => WithViewModel((vm, composition) =>
    {
        var window = new MainWindow(vm, new SystemReadout(composition.Frames), composition.CurrentPreview, composition.NextPreview)
        {
            Left = -20000,
            Top = -20000,
            WindowState = WindowState.Normal,
            ShowActivated = false,
        };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        var labels = Descendants<Button>((Border)window.FindName("Toolbar")).Select(b => b.Content as string).ToList();
        var panel = (FrameworkElement)window.FindName("CheckPanel");

        Assert.Equal(labels.IndexOf("Edit Service") + 1, labels.IndexOf("Check"));
        Assert.Equal(Visibility.Collapsed, panel.Visibility);

        vm.CheckCommand.Execute(null);
        Dispatching.For(20);

        Assert.Equal(Visibility.Visible, panel.Visibility);
        var texts = Descendants<TextBlock>(panel).Select(t => t.Text).ToList();
        Assert.Contains("Check: 4 warnings", texts);
        Assert.Contains(vm.Check.Rows[0].Message, texts);
        window.Close();
    });

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }
}
