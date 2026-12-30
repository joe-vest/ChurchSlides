using ChurchSlides.Storage.Samples;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Tests;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Tests;

/// <summary>The Projectors button and panel on Home, and Black through the whole app (PRJ-002 to PRJ-005; C11.5 decisions 11 to 17).</summary>
public sealed class ProjectorsPanelTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-prj-" + Guid.NewGuid().ToString("N"));
    private readonly FakeClock clock = new();
    private readonly List<FakeProjector> made = [];

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 27, 9, 0, 0, TimeSpan.Zero);
    }

    private sealed class NoPrompts : IOperatorPrompts
    {
        public bool ConfirmCloseWhileLive() => true;
    }

    public ProjectorsPanelTests() =>
        Assert.Empty(SampleSetup.Write(new FolderLibrary(Path.Combine(root, "Library")), Path.Combine(root, "Local", "cache", "bibles"), SampleLibrary.Write));

    public void Dispose()
    {
        try
        {
            Directory.Delete(root, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) // the image cache may still be writing
        {
        }
    }

    private void WithApp(Action<OperatorViewModel, Composition> test, string? first = "COM7", string? second = "COM8") => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        DisplayInfo[] displays = [new(@"\\.\DISPLAY1", new PixelRect(0, 0, 640, 400), IsPrimary: true, RefreshHz: 60)];
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), clock, displays, log,
            connectProjector: port =>
            {
                made.Add(new FakeProjector(port));
                return made[^1];
            });
        using var vm = new OperatorViewModel(composition, log, new NoPrompts());
        composition.Projectors.Apply(new LocalSettings { Projector1 = new("Front", first), Projector2 = new("Rear", second) });
        test(vm, composition);
    });

    /// <summary>The projector reports a state, and the UI thread hears of it.</summary>
    private static void Report(FakeProjector projector, ProjectorStatus status)
    {
        projector.Set(status);
        Dispatching.For(20);
    }

    private static void Report(FakeProjector projector, ProjectorState state) => Report(projector, new ProjectorStatus(state));

    [Fact]
    public void PRJ_001_with_no_port_nothing_shows() => WithApp((vm, _) =>
    {
        Assert.False(vm.Projectors.HasProjectors);
        Assert.Empty(vm.Projectors.Rows);
    }, null, null);

    [Fact]
    public void PRJ_002_the_button_and_the_rows_show_each_state() => WithApp((vm, composition) =>
    {
        Report(made[0], ProjectorState.On);
        Report(made[1], ProjectorState.Off);

        Assert.True(vm.Projectors.HasProjectors);
        Assert.Equal(["●", "○"], vm.Projectors.Rows.Select(r => r.Sign));
        Assert.Equal($"Front: On{Environment.NewLine}Rear: Off", vm.Projectors.Tip);
        Assert.Equal(["Turn off", "Turn on"], vm.Projectors.Rows.Select(r => r.PowerLabel));

        vm.Projectors.ToggleCommand.Execute(null);
        Assert.True(vm.Projectors.IsOpen);
        composition.Projectors.Apply(new LocalSettings());
        Assert.False(vm.Projectors.IsOpen);
        Assert.False(vm.Projectors.HasProjectors);
    });

    [Fact]
    public void PRJ_002_every_state_has_a_sign_of_its_own() => WithApp((vm, _) =>
    {
        var signs = Enum.GetValues<ProjectorState>().Select(state =>
        {
            Report(made[0], new ProjectorStatus(state, state == ProjectorState.Problem ? "why" : null));
            return vm.Projectors.Rows[0].Sign;
        }).ToList();

        Assert.Equal(signs.Count, signs.Distinct().Count());
    });

    [Fact]
    public void PRJ_002_turning_on_takes_one_click_and_the_button_is_gray_while_the_power_changes() => WithApp((vm, _) =>
    {
        var row = vm.Projectors.Rows[0];
        Assert.False(row.PowerCommand.CanExecute(null)); // connecting
        Report(made[0], ProjectorState.Off);

        row.PowerCommand.Execute(null);
        Assert.Equal(["On"], made[0].Asked);

        Report(made[0], ProjectorState.WarmingUp);
        Assert.False(row.PowerCommand.CanExecute(null));
        Assert.Equal("Turn on", row.PowerLabel);
        Report(made[0], ProjectorState.CoolingDown);
        Assert.False(row.PowerCommand.CanExecute(null));
        Assert.Equal("Turn off", row.PowerLabel);
    });

    [Fact]
    public void PRJ_002_turning_off_takes_two_clicks_within_10_seconds() => WithApp((vm, composition) =>
    {
        var row = vm.Projectors.Rows[0];
        Report(made[0], ProjectorState.On);

        row.PowerCommand.Execute(null);
        Assert.Equal("Click again to turn off", row.PowerLabel);
        clock.Now += TimeSpan.FromSeconds(10);
        composition.OnSecond();
        Assert.Equal("Turn off", row.PowerLabel);
        row.PowerCommand.Execute(null); // too late: a first click again
        Assert.Empty(made[0].Asked);

        clock.Now += TimeSpan.FromSeconds(9.9);
        row.PowerCommand.Execute(null);
        Assert.Equal(["Off"], made[0].Asked);
        Assert.Equal("Turn off", row.PowerLabel);
    });

    [Fact]
    public void PRJ_004_the_blank_button_follows_the_projector_and_is_gray_while_Black_is_on() => WithApp((vm, _) =>
    {
        var row = vm.Projectors.Rows[1];
        Report(made[1], ProjectorState.Off);
        Assert.False(row.BlankCommand.CanExecute(null));
        Assert.Equal("Only while the projector is on", row.BlankTip);

        Report(made[1], ProjectorState.On);
        Assert.Null(row.BlankTip);
        row.BlankCommand.Execute(null);
        Assert.Equal("Show picture", row.BlankLabel);
        Report(made[1], ProjectorState.Blank);
        row.BlankCommand.Execute(null);
        Assert.Equal("Blank", row.BlankLabel);
        Assert.Equal(["Blank", "Picture"], made[1].Take());
        Report(made[1], ProjectorState.On);

        vm.RehearseCommand.Execute(null);
        vm.BlackCommand.Execute(null);
        Assert.False(row.BlankCommand.CanExecute(null));
        Assert.StartsWith("Black is on", row.BlankTip);
        vm.BlackCommand.Execute(null);
        Assert.True(row.BlankCommand.CanExecute(null));
    });

    [Fact]
    public void PRJ_002_a_failed_command_can_be_tried_again_and_a_projector_that_does_not_answer_is_gray() => WithApp((vm, _) =>
    {
        var row = vm.Projectors.Rows[0];
        Report(made[0], new ProjectorStatus(ProjectorState.Problem, "The projector didn't blank", ProjectorState.On));
        Assert.True(row.BlankCommand.CanExecute(null));
        Assert.True(row.PowerCommand.CanExecute(null));
        Assert.Contains("Front projector: The projector didn't blank", vm.Notices);

        Report(made[0], new ProjectorStatus(ProjectorState.Problem, "The projector doesn't answer on COM7"));
        Assert.False(row.BlankCommand.CanExecute(null));
        Assert.False(row.PowerCommand.CanExecute(null));
        Assert.Contains("Front projector: The projector doesn't answer on COM7", vm.Notices);

        var changes = new List<string?>();
        vm.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        Report(made[0], ProjectorState.On);
        Assert.DoesNotContain(vm.Notices, n => n.StartsWith("Front projector", StringComparison.Ordinal));
        Assert.Contains(nameof(OperatorViewModel.Notices), changes);
    });

    [Fact]
    public void PRJ_003_closing_the_app_under_Black_asks_for_the_picture_before_the_port_closes()
    {
        WithApp((vm, _) =>
        {
            Report(made[0], ProjectorState.On);
            vm.GoLiveCommand.Execute(null);
            vm.BlackCommand.Execute(null);
        });

        Assert.Equal(["Blank", "Picture", "Closed"], made[0].Asked);
    }

    [Fact]
    public void PRJ_003_a_port_taken_away_in_Settings_under_Black_gets_its_picture_back_first() => WithApp((vm, composition) =>
    {
        Report(made[0], ProjectorState.On);
        vm.GoLiveCommand.Execute(null);
        vm.BlackCommand.Execute(null);

        composition.Projectors.Apply(new LocalSettings { Projector2 = new("Rear", "COM8") });

        Assert.True(made[0].Closed.Wait(TimeSpan.FromSeconds(20)));
        Assert.Equal(["Blank", "Picture", "Closed"], made[0].Asked);
    });

    [Fact]
    public void PRJ_002_the_panel_hangs_under_the_button_without_changing_the_toolbar_or_taking_focus() => WithApp((vm, composition) =>
    {
        var window = new MainWindow(vm, new SystemReadout(composition.Frames), composition.CurrentPreview, composition.NextPreview)
        {
            Left = -20000,
            Top = -20000,
            Width = 1024, // narrower than the toolbar: the buttons on the left are clipped, the panel must not be
            WindowState = WindowState.Normal,
            ShowActivated = false,
        };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        var toolbar = (FrameworkElement)window.FindName("Toolbar");
        var panel = (FrameworkElement)window.FindName("ProjectorsPanel");
        Report(made[0], ProjectorState.On);
        Report(made[1], ProjectorState.Blank);
        var height = toolbar.ActualHeight;
        Assert.Equal(Visibility.Collapsed, panel.Visibility);

        vm.Projectors.ToggleCommand.Execute(null);
        Dispatching.For(20);

        Assert.True(panel.IsVisible);
        Assert.Equal(height, toolbar.ActualHeight);
        Assert.True(panel.TranslatePoint(new Point(), toolbar).Y >= height, "the panel hangs below the toolbar");
        Assert.True(IsInside(VisualTreeHelper.HitTest(window, panel.TranslatePoint(new Point(3, panel.ActualHeight - 3), window)).VisualHit, panel), "the panel is clipped");
        var buttons = Buttons(panel).ToList();
        Assert.Equal(["Blank", "Turn off", "Show picture", "Turn off"], buttons.Select(b => b.Content));
        Assert.All(buttons, b => Assert.False(b.Focusable));
        window.Close();
    });

    /// <summary>1536 is a 1920 px screen at 125 % scaling.</summary>
    [Theory]
    [InlineData(1536, false)]
    [InlineData(1920, true)]
    public void PRJ_002_the_whole_toolbar_fits_with_projectors_and_the_remote(double width, bool songPlaying) => WithApp((vm, composition) =>
    {
        var window = new MainWindow(vm, new SystemReadout(composition.Frames), composition.CurrentPreview, composition.NextPreview)
        {
            Left = -20000,
            Top = -20000,
            Width = width,
            WindowState = WindowState.Normal,
            ShowActivated = false,
        };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        if (songPlaying)
        {
            ((TextBlock)window.FindName("AudioText")).Text = "Great Is Thy Faithfulness  1:23 / 4:05";
            ((Button)window.FindName("PlayAudioButton")).Content = "Restart";
            ((Button)window.FindName("PlayAudioButton")).Visibility = Visibility.Visible;
            ((Button)window.FindName("StopAudioButton")).Visibility = Visibility.Visible;
        }
        var buttons = (StackPanel)window.FindName("ToolbarButtons");
        foreach (var remote in buttons.Children.OfType<Button>().Where(b => (b.Content as string)?.EndsWith("Remote", StringComparison.Ordinal) == true))
            remote.Visibility = Visibility.Visible;
        window.UpdateLayout();

        var needed = buttons.Children.Cast<FrameworkElement>().Sum(c => c.DesiredSize.Width);
        var room = ((FrameworkElement)buttons.Parent).ActualWidth - ((DockPanel)buttons.Parent).Children.Cast<FrameworkElement>().Where(c => c != buttons).Sum(c => c.DesiredSize.Width);
        window.Close();
        Assert.True(needed <= room, $"the buttons on the left need {needed:0} px and have {room:0}");
    });

    private static bool IsInside(DependencyObject? element, DependencyObject container)
    {
        while (element is not null && element != container)
            element = VisualTreeHelper.GetParent(element);
        return element is not null;
    }

    private static IEnumerable<Button> Buttons(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is Button button) yield return button;
            foreach (var nested in Buttons(child)) yield return nested;
        }
    }
}
