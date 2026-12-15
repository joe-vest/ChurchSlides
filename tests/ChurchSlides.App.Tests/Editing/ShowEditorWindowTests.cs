using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.App.Tests.Services;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Tests;
using ChurchSlides.Domain.Text;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>Smoke test of the editor window itself (XAML, layout, the editor over the box, the canvas picture).</summary>
public sealed class ShowEditorWindowTests : IDisposable
{
    private static readonly DisplayInfo OneDisplay = new(@"\\.\DISPLAY1", new PixelRect(0, 0, 640, 400), IsPrimary: true, RefreshHz: 60);

    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-editorwindow-" + Guid.NewGuid().ToString("N"));

    public ShowEditorWindowTests() => Assert.Empty(SampleLibrary.Write(new FolderLibrary(Path.Combine(root, "Library"))));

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

    [Fact]
    public void SLD_024_SLD_021a_the_list_and_underline_buttons_act_on_the_editor_and_show_the_selection() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var prompts = new FakePrompts();
        var vm = new ShowEditorViewModel(composition.EditShow(SampleLibrary.AmazingGraceId, out _)!, composition.Loaded, prompts);
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        var editor = Assert.Single(FindAll<SlideTextEditor>(window));
        Dispatching.Until(() => editor.IsVisible);

        void Click(string name) => ((ButtonBase)window.FindName(name)).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        bool? Checked(string name) => ((ToggleButton)window.FindName(name)).IsChecked;

        editor.Select(0, 3);
        Click("NumberingButton");
        Click("IncreaseIndentButton");
        Click("UnderlineButton");
        var first = editor.Model.Paragraphs[0];
        Assert.Equal((ListKind.Number, 2), (first.List, first.Indent));
        Assert.Equal(true, first.Inlines[0].Format?.Underline);
        Assert.True(vm.IsDirty);
        Assert.Equal((true, false, true), (Checked("NumberingButton"), Checked("BulletsButton"), Checked("UnderlineButton")));

        Click("DecreaseIndentButton");
        Click("NumberingButton");
        Assert.Equal((null, 1), (editor.Model.Paragraphs[0].List, editor.Model.Paragraphs[0].Indent));
        Assert.Equal(false, Checked("NumberingButton"));

        prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Fact]
    public void CAT_008_the_Details_tab_adds_a_tag_on_Enter_and_removes_it_with_its_cross() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var prompts = new FakePrompts();
        var vm = new ShowEditorViewModel(new CatalogShowTarget(composition.EditShow(SampleLibrary.AmazingGraceId, out _)!), composition.Loaded, prompts, tagsInUse: composition.Search.Tags);
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        FindAll<TabItem>(window).Single(t => (string)t.Header == "Details").IsSelected = true;
        var box = (TextBox)window.FindName("TagBox");
        Dispatching.Until(() => box.IsVisible);

        box.Text = "mor";
        Dispatching.Until(() => ((ListBox)window.FindName("TagSuggestionList")).IsVisible);
        void Press(Key key) =>
            box.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(box)!, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        Press(Key.Down);
        Press(Key.Enter);

        Assert.Equal(["Communion", "Morning"], vm.Tags);
        Assert.Equal("", box.Text);
        Dispatching.Until(() => FindAll<Button>(window).Count(b => b.Tag is "Morning") == 1);

        FindAll<Button>(window).Single(b => b.Tag is "Morning").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Equal(["Communion"], vm.Tags);

        prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Fact]
    public void SLD_026_the_window_opens_with_the_editor_over_the_first_box_and_the_slide_drawn_and_closes_after_asking() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var prompts = new FakePrompts();
        var vm = new ShowEditorViewModel(composition.EditShow(SampleLibrary.AmazingGraceId, out _)!, composition.Loaded, prompts);
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu)
        {
            Left = -20000,
            Top = -20000,
            ShowActivated = false,
        };
        window.Show();

        var editor = Assert.Single(FindAll<SlideTextEditor>(window));
        Dispatching.Until(() => editor.IsVisible && window.FindName("Picture") is Image { Source: not null });
        Assert.Equal(vm.CurrentSlide.TextBoxes[0].Content.ToPlainText(), editor.Model.ToPlainText());

        // SLD-021c: the size buttons step the selection.
        editor.Select(0, editor.Model.ToPlainText().Length);
        ((ButtonBase)window.FindName("LargerButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Equal(72, editor.SelectionFormat.FontSize); // from the Template's 70.2
        ((ButtonBase)window.FindName("SmallerButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Equal(64, editor.SelectionFormat.FontSize);

        editor.Select(0, editor.Model.ToPlainText().Length);
        editor.ReplaceSelection(RichText.Empty); // through the editor, as typing would
        Assert.True(vm.IsDirty);
        prompts.Close.Enqueue(CloseChoice.Cancel);
        window.Close();
        Assert.True(window.IsVisible); // cancelled
        prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
        Assert.False(window.IsVisible);
    });

    [Fact]
    public void SVC_022_a_copy_editor_window_edits_the_service_draft_and_closes_with_its_service_editor_without_asking() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var servicePrompts = new FakeServicePrompts();
        var services = new ServiceEditorViewModel(composition.EditService(SampleLibrary.ServiceId, out _)!, composition.Loaded, composition.Search, servicePrompts)
        {
            ItemIndex = 1, // Welcome
        };
        var target = Assert.IsType<SlideEditOpening.ServiceCopy>(services.EditSlides()).Target;
        var window = new ShowEditorWindow(new ShowEditorViewModel(target, composition.Loaded, new FakePrompts()), composition.RenderThread, composition.Images, log, composition.FontMenu)
        {
            Left = -20000,
            Top = -20000,
            ShowActivated = false,
        };
        target.Ended += window.Close; // as ServiceEditors wires it
        window.Closed += (_, _) => target.Close();
        window.Show();

        var editor = Assert.Single(FindAll<SlideTextEditor>(window));
        Dispatching.Until(() => editor.IsVisible);
        Assert.Equal("Show Editor: Welcome (Sunday Service, 6 Dec)", window.Title); // C5.2f
        editor.Select(0, editor.Model.ToPlainText().Length);
        editor.ReplaceSelection(RichText.Empty);
        editor.FlushPause();
        Assert.IsType<ShowCopyItem>(services.Service.Items[1]);
        Assert.EndsWith("●", window.Title);

        servicePrompts.Close.Enqueue(CloseChoice.Discard);
        Assert.True(services.ConfirmClose());
        Assert.False(window.IsVisible);
        Assert.Equal(["close"], servicePrompts.Asked); // the copy editor never asked
    });

    [Fact]
    public void SHOW_001_SHOW_003_the_tabs_open_and_deleting_every_slide_shows_the_no_slides_canvas() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var prompts = new FakePrompts();
        var vm = new ShowEditorViewModel(composition.EditShow(SampleLibrary.AmazingGraceId, out _)!, composition.Loaded, prompts);
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu)
        {
            Left = -20000,
            Top = -20000,
            ShowActivated = false,
        };
        window.Show();
        var tabs = (TabControl)window.FindName("Tabs");
        var noSlides = (FrameworkElement)window.FindName("NoSlides");
        Dispatching.Until(() => window.FindName("Picture") is Image { Source: not null });
        Assert.Equal(["Slides", "Details", "Audio", "Actions"], tabs.Items.OfType<TabItem>().Select(t => (string)t.Header));
        Assert.False(noSlides.IsVisible);

        // Owner, 2026-12-01: Skip, Duplicate and Delete on a right-click; field labels light on the dark background.
        // C5.2 decision 12: Auto-advance… and No auto-advance (shown only on a slide that auto-advances).
        var menu = ((ListBox)window.FindName("SlideList")).ContextMenu!;
        Assert.Equal(["Skip", "Title color", "Auto-advance…", "No auto-advance", "Duplicate slide", "Insert Scripture…", "Delete slide"], menu.Items.OfType<MenuItem>().Select(m => (string)m.Header));
        // C10.2 decision 7, SHOW-009: Automatic, a separator, then the 8 colors; the titles are chips in their color.
        var titleColor = menu.Items.OfType<MenuItem>().Single(m => (string)m.Header == "Title color");
        Assert.Equal(10, titleColor.Items.Count);
        Assert.IsType<Separator>(titleColor.Items[1]);
        Assert.Equal([null, "blue", "red", "orange", "purple", "green", "teal", "yellow", "pink"], titleColor.Items.OfType<MenuItem>().Select(m => (string?)m.Tag));
        Assert.Contains(FindAll<TitleChip>(window), c => c.Text == "Verse 1" && c.Color == SlideTitleColors.Blue.Hex);
        Assert.Empty(FindAll<CheckBox>((DependencyObject)window.FindName("SlideList")));
        var label = FindAll<TextBlock>(window).Single(t => t.Text == "Slide title");
        Assert.NotEqual(Colors.Black, ((SolidColorBrush)label.Foreground).Color);

        while (vm.HasSlides) vm.DeleteSlide();
        Dispatching.Until(() => noSlides.IsVisible);
        Assert.DoesNotContain(FindAll<SlideTextEditor>(window), e => e.IsVisible);

        tabs.SelectedIndex = 1;
        Dispatching.Until(() => window.FindName("TitleBox") is TextBox { IsVisible: true, Text: "Amazing Grace" });

        prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Fact]
    public void ACT_001_ACT_010_the_actions_tab_lists_the_show_and_its_slides_with_marks_and_edits_a_slide_s_actions() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var prompts = new FakePrompts();
        var vm = new ShowEditorViewModel(composition.EditShow(SampleLibrary.ServiceCountdownId, out _)!, composition.Loaded, prompts);
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        Assert.Equal(["⏵ 8 s", "⏵ 8 s", "⚡"], vm.Slides.Select(r => r.ActionMark)); // the slide list's marks (decision 12)

        ((TabItem)window.FindName("ActionsTab")).IsSelected = true;
        var view = (ActionListView)window.FindName("ActionsView");
        Dispatching.Until(() => view.IsLoaded);
        var owners = (ListBox)view.FindName("OwnerList");
        Assert.Equal(["Show", "1. Countdown", "2. Coffee", "3. Prayer"], vm.ActionOwners.Select(o => o.Name));
        Assert.Equal(4, owners.Items.Count);

        owners.SelectedIndex = 3;
        var rows = (ItemsControl)view.FindName("ActionRows");
        Dispatching.Until(() => rows.Items.Count == 1 && rows.ItemContainerGenerator.ContainerFromIndex(0) is ContentPresenter { IsLoaded: true });
        Assert.Equal("Slide 3 \"Prayer\" Actions", ((TextBlock)view.FindName("HeadingText")).Text);
        var row = (ContentPresenter)rows.ItemContainerGenerator.ContainerFromIndex(0);
        var delay = FindAll<TextBox>(row).Single(t => t.Name == "DelayBox");
        Assert.Equal("8", delay.Text);
        var slide = FindAll<ComboBox>(row).Single(c => c.Name == "SlideBox");
        Assert.Equal(Visibility.Visible, slide.Visibility);
        Assert.Equal("1. Countdown", ((EditorChoice<Id<Slide>>)slide.SelectedItem).Name);
        Assert.Equal(Visibility.Collapsed, FindAll<ComboBox>(row).Single(c => c.Name == "ItemBox").Visibility); // no Go to item here (decision 11)

        delay.Text = "12";
        delay.GetBindingExpression(TextBox.TextProperty)!.UpdateSource();
        Assert.Equal(TimeSpan.FromSeconds(12), vm.Show.Slides[2].Actions[0].Delay);
        Assert.True(vm.CanUndo);

        prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Fact]
    public void SLD_032_a_slide_picture_is_outlined_selectable_with_handles_and_shows_its_fit_in_place_of_the_text_settings() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var prompts = new FakePrompts();
        var vm = new ShowEditorViewModel(composition.EditShow(SampleLibrary.SermonOutlineId, out _)!, composition.Loaded, prompts);
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.FindName("Picture") is Image { Source: not null });
        var overlay = (Canvas)window.FindName("Overlay");
        var textSettings = (FrameworkElement)window.FindName("TextSettings");
        var pictureSettings = (FrameworkElement)window.FindName("PictureSettings");
        Assert.Single(vm.Pictures); // the sample logo (C3.1M decision 12)
        Assert.False(pictureSettings.IsVisible);

        // C11.3 decision 14: eight handles around the selected picture.
        vm.SelectPicture(0);
        var handles = overlay.Children.OfType<System.Windows.Shapes.Rectangle>().Where(r => r.Tag is BoxHandle).ToList();
        Assert.Equal(8, handles.Count);
        var stage = (FrameworkElement)window.FindName("Stage");
        var corner = handles.Single(r => r.Tag is BoxHandle.BottomRight);
        var picture = vm.Pictures[0].Geometry;
        Assert.Equal((picture.X + picture.Width) * stage.Width, Canvas.GetLeft(corner) + corner.Width / 2, 1.0);
        Assert.Equal((picture.Y + picture.Height) * stage.Height, Canvas.GetTop(corner) + corner.Height / 2, 1.0);
        Assert.False(textSettings.IsVisible);
        Assert.True(pictureSettings.IsVisible);
        Assert.DoesNotContain(FindAll<SlideTextEditor>(window), e => e.IsVisible);

        ((ComboBox)window.FindName("PictureFitBox")).SelectedValue = BackgroundFit.Stretch;
        Assert.Equal(BackgroundFit.Stretch, vm.CurrentSlide.PictureBoxes[0].Fit);

        prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AUD_009_SAFE_006_the_audio_tab_builds_with_a_cued_show_and_with_a_missing_file(bool fileThere) => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        var player = new FakeAudioPlayer(_ => { });
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log,
            editorAudio: player);
        var song = composition.Loaded.Shows.Single(s => s.Title == "River of Grace"); // three Cues; its MP3 is not in the sample
        var tools = new EditorAudioTools(composition.AudioTools()!.Player, _ => fileThere ? TimeSpan.FromMinutes(4) : null, composition.ImportAudio);
        var vm = new ShowEditorViewModel(composition.EditShow(song.Id, out _)!, composition.Loaded, new FakePrompts(), audio: tools);
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        var tabs = (TabControl)window.FindName("Tabs");
        tabs.SelectedItem = window.FindName("AudioTab");
        window.UpdateLayout();

        var timeline = (CueTimeline)window.FindName("Timeline");
        Assert.True(timeline.ActualWidth > 100);
        Assert.Equal(3, timeline.Markers.Count);
        Assert.Equal(3, ((ListBox)window.FindName("CueList")).Items.Count);
        if (fileThere)
        {
            Assert.Equal(TimeSpan.FromMinutes(4), timeline.Length);
            timeline.Press(new Point(timeline.XOf(TimeSpan.FromSeconds(30)), 60)); // a click plays from there
            Assert.True(vm.Audio.IsPlaying);
            Assert.True(timeline.IsPlaying);
            Assert.Equal(1, vm.Audio.PreviewSlideIndex); // the Cue at 20 s
            tabs.SelectedIndex = 0; // leaving the tab stops it
            Assert.False(player.IsPlaying);
        }
        else
        {
            Assert.Null(timeline.Length);
            Assert.Contains("Audio file missing: media/audio/river-of-grace.mp3", vm.Audio.Notices);
            Assert.False(vm.Audio.CanPlay);
        }

        window.Close();
        Assert.False(window.IsVisible);
    });

    [Fact]
    public void SHOW_001_the_slide_list_buttons_are_two_rows_of_four_and_the_thumbnails_sit_centered_beside_the_scroll_bar() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var prompts = new FakePrompts();
        var vm = new ShowEditorViewModel(composition.EditShow(SampleLibrary.AmazingGraceId, out _)!, composition.Loaded, prompts);
        // Short enough that the four slides need the scroll bar, as most Shows do.
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, Height = 480, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        window.UpdateLayout();

        var top = (UniformGrid)window.FindName("SlideButtonsTop");
        var bottom = (UniformGrid)window.FindName("SlideButtonsBottom");
        Assert.Equal((4, 4), (top.Columns, bottom.Columns));
        Assert.Equal(["+", "⧉", "🗑"], top.Children.OfType<Button>().Where(b => b.IsVisible).Select(b => (string)b.Content)); // no Bible in the sample
        Assert.Equal(["▲", "▼"], bottom.Children.OfType<Button>().Select(b => (string)b.Content));
        var plus = top.Children.OfType<Button>().First();
        var down = bottom.Children.OfType<Button>().Last();
        Assert.Equal(plus.ActualWidth, down.ActualWidth, 0.5); // the buttons keep their size with 📖 hidden
        LayoutChecks.EveryButtonShowsInFull(top, 4);

        var list = (ListBox)window.FindName("SlideList");
        var bar = FindAll<ScrollBar>(list).Single(b => b.Orientation == Orientation.Vertical);
        Assert.True(bar.IsVisible);
        var thumbnail = FindAll<Border>(list).First(b => b.Width == 160);
        var left = thumbnail.TransformToAncestor(list).Transform(new Point(0, 0)).X;
        var right = bar.TransformToAncestor(list).Transform(new Point(0, 0)).X - (left + thumbnail.ActualWidth);
        Assert.True(Math.Abs(left - right) <= 1, $"{left:0.#} left of the thumbnail, {right:0.#} right of it");

        prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Fact]
    public void SAFE_001_undo_redo_and_save_sit_in_the_tab_row_and_the_notice_line_shows_only_with_a_notice() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var prompts = new FakePrompts();
        var vm = new ShowEditorViewModel(composition.EditShow(SampleLibrary.AmazingGraceId, out _)!, composition.Loaded, prompts);
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        var tabs = (TabControl)window.FindName("Tabs");
        LayoutChecks.ButtonsSitInTheTabRow(tabs, "Undo", "Redo", "Save");
        Assert.DoesNotContain(FindAll<TextBlock>(window), t => t.Text == vm.Title); // the title bar has it
        var notices = (FrameworkElement)tabs.Template.FindName("NoticeLine", tabs);
        Assert.Equal(Visibility.Collapsed, notices.Visibility);

        vm.OnLibraryChanged(new LibraryChanges(new HashSet<Id<Service>>(), new HashSet<Id<Show>> { SampleLibrary.AmazingGraceId }, false, false, false));
        Assert.Equal(Visibility.Visible, notices.Visibility);

        prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Fact]
    public void SLD_023_SLD_024_the_toolbar_has_symbols_with_tooltips_and_the_align_drop_down_sets_the_box() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var prompts = new FakePrompts();
        var vm = new ShowEditorViewModel(composition.EditShow(SampleLibrary.AmazingGraceId, out _)!, composition.Loaded, prompts);
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        // C11.3 decisions 6, 7: symbols, each named in its tooltip, drawn from EditorIcons.xaml.
        foreach (var (name, tip) in new[] { ("BulletsButton", "Bullets (Ctrl+Shift+L)"), ("NumberingButton", "Numbering (Ctrl+Shift+N)"), ("ClearFormattingButton", "Clear formatting") })
        {
            var button = (ContentControl)window.FindName(name);
            Assert.Equal(tip, button.ToolTip);
            Assert.NotNull(Assert.IsType<System.Windows.Shapes.Path>(button.Content).Data);
        }

        // Decision 8: the button shows the value in effect; the list starts with the Template's value.
        var align = (SymbolDropDown)window.FindName("HAlignDrop");
        Assert.Equal(vm.HAlignChoices.ShownIcon, align.ShownIcon);
        align.IsChecked = true;
        Assert.True(align.Menu.IsOpen);
        var items = align.Menu.Items.OfType<MenuItem>().ToList();
        Assert.Equal(vm.HAlignChoices.Entries.Select(e => e.Name), items.Select(i => (string)i.Tag));
        Assert.True(items[0].IsChecked);
        Assert.StartsWith("Template (", (string)items[0].Tag);
        items.Single(i => (string)i.Tag == "Left").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(HorizontalAlign.Left, vm.SelectedTextBox!.HAlign);
        Assert.Equal("Icon.AlignLeft", align.ShownIcon);
        Assert.False(align.IsChecked);
        Assert.False(align.Menu.IsOpen);

        prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Fact]
    public void LIB_008_the_slide_button_opens_and_closes_the_slide_pane_and_the_slide_takes_the_room() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var prompts = new FakePrompts();
        var vm = new ShowEditorViewModel(new CatalogShowTarget(composition.EditShow(SampleLibrary.AmazingGraceId, out _)!), composition.Loaded, prompts, slidePane: composition.SlidePane());
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        window.UpdateLayout();

        var pane = (FrameworkElement)window.FindName("SlidePane");
        var button = (ToggleButton)window.FindName("SlidePaneButton");
        var stage = (FrameworkElement)window.FindName("Stage");
        Assert.True(pane.IsVisible); // open at first (question 2)
        Assert.Contains(FindAll<TextBlock>(pane), t => t.Text == "Slide title");
        var narrow = stage.Width;

        button.IsChecked = false;
        window.UpdateLayout();
        Assert.False(pane.IsVisible);
        Assert.True(stage.Width > narrow, $"{stage.Width} wide with the pane closed, {narrow} with it open");
        Assert.False(new LocalSettingsStore(new LocalDataPaths(Path.Combine(root, "Local"))).Load().SlidePaneOpen);

        // With no slides the pane is disabled but Slide still opens it.
        while (vm.HasSlides) vm.DeleteSlide();
        window.UpdateLayout();
        Assert.True(button.IsEnabled);
        button.IsChecked = true;
        window.UpdateLayout();
        Assert.True(pane.IsVisible);
        Assert.False(((TextBox)window.FindName("LabelBox")).IsEnabled);

        prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    [Fact]
    public void SLD_020_TPL_023_the_box_commands_are_toolbar_symbols_and_right_click_menus_and_delete_deletes_a_box_selected_whole() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(root, "Local", "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(Path.Combine(root, "Local")), Path.Combine(root, "Library"), new FakeClock(), [OneDisplay], log);
        var prompts = new FakePrompts();
        var vm = new ShowEditorViewModel(composition.EditShow(SampleLibrary.AmazingGraceId, out _)!, composition.Loaded, prompts);
        var window = new ShowEditorWindow(vm, composition.RenderThread, composition.Images, log, composition.FontMenu) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        var editor = Assert.Single(FindAll<SlideTextEditor>(window));
        Dispatching.Until(() => editor.IsVisible);
        var overlay = (Canvas)window.FindName("Overlay");

        // C11.3 decision 10: Add Text Box and Add picture… are symbols; the row under the canvas keeps only the flags.
        Assert.Equal("Add Text Box", ((Button)window.FindName("AddBoxButton")).ToolTip);
        var pictureTip = Assert.IsType<StackPanel>(((Button)window.FindName("AddPictureButton")).ToolTip);
        Assert.Equal("Add picture…", ((TextBlock)pictureTip.Children[0]).Text);
        Assert.DoesNotContain(FindAll<Button>(window), b => b.Content is "Add Text Box" or "Add picture…" or "Delete box" or "Detach" or "Reattach");

        // Decision 15: a box that follows the Template has its handles too.
        Assert.False(vm.SelectedBox!.IsDetached);
        Assert.Equal(8, overlay.Children.OfType<System.Windows.Shapes.Rectangle>().Count(r => r.Tag is BoxHandle));

        // Decision 11: the menus.
        var boxMenu = (ContextMenu)window.Resources["BoxMenu"];
        Assert.Equal(["Delete box", "Detach", "Reattach"], boxMenu.Items.OfType<MenuItem>().Select(i => (string)i.Header));
        var textMenu = Assert.IsType<ContextMenu>(editor.ContextMenu);
        Assert.Equal([ApplicationCommands.Cut, ApplicationCommands.Copy, ApplicationCommands.Paste], textMenu.Items.OfType<MenuItem>().Take(3).Select(i => i.Command));
        Assert.Contains(textMenu.Items.OfType<MenuItem>(), i => (string)i.Header == "Delete box");

        ((Button)window.FindName("AddBoxButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        var added = vm.SelectedBox!.Id;
        Assert.Contains(vm.CurrentSlide.TextBoxes, b => b.Id == added);

        void Delete() => window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window)!, 0, Key.Delete) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        Delete(); // the cursor is in its text: not deleted here
        Assert.Contains(vm.CurrentSlide.TextBoxes, b => b.Id == added);

        vm.SelectBox(added, allText: true); // a click on its frame (decision 13)
        Assert.True(vm.IsBoxSelectedWhole);
        Assert.True(editor.IsVisible); // its words still show
        Assert.False(editor.IsKeyboardFocusWithin);
        Delete();
        Assert.DoesNotContain(vm.CurrentSlide.TextBoxes, b => b.Id == added);

        prompts.Close.Enqueue(CloseChoice.Discard);
        window.Close();
    });

    private static IEnumerable<T> FindAll<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) yield return match;
            foreach (var nested in FindAll<T>(child)) yield return nested;
        }
    }
}
