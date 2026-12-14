using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using ChurchSlides.Rendering;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The Show editor window (C2.3c, sketch in docs/archive/plans/C2.3.md). Thin: behavior is in <see cref="ShowEditorViewModel"/>
/// and <see cref="SlideTextEditor"/>. Shows the rendered slide (SLD-026), lays the editor over the selected Text Box,
/// draws box outlines, flags and the drag handles of a detached box, autosaves on a timer and on losing focus.
/// Every toolbar action first takes the editor's pending typing pause, so it lands as its own undo step.
/// </summary>
public partial class ShowEditorWindow : Window
{
    private static readonly double[] Spacings = [0.8, 1.0, 1.2, 1.5, 2.0];

    /// <summary>The drag and drop format of a slide being moved in the list: its index.</summary>
    private const string SlideFormat = "ChurchSlides.SlideIndex";

    private readonly ShowEditorViewModel vm;
    private readonly RenderThread thread;
    private readonly ImageCache images;
    private readonly FileLog log;
    private readonly SlideTextEditor editor = new();
    private readonly DispatcherTimer autosave;
    private readonly DispatcherTimer audioTick;
    private PreRenderWindow? renders;
    private Size canvas;
    private RenderModel? pictureModel;
    private bool syncing;
    private int menuSlide = -1;

    public ShowEditorWindow(ShowEditorViewModel vm, RenderThread thread, ImageCache images, FileLog log, Func<IReadOnlyList<FontMenuItem>> fontMenu)
    {
        InitializeComponent();
        this.vm = vm;
        this.thread = thread;
        this.images = images;
        this.log = log;
        DataContext = vm;
        BuildTitleColorMenu();

        FontMenu.Attach(FontBox, fontMenu); // SLD-021e
        SizeBox.ItemsSource = FontSizeSteps.Sizes;
        HAlignBox.ItemsSource = new[] { "Align: Template", "Left", "Center", "Right" };
        VAlignBox.ItemsSource = new[] { "Vertical: Template", "Top", "Middle", "Bottom" };
        SpacingBox.ItemsSource = new[] { "Spacing: Template" }.Concat(Spacings.Select(s => s.ToString("0.0", CultureInfo.CurrentCulture))).ToList();
        KindBox.ItemsSource = new[] { new EditorChoice<ShowKind>(ShowKind.Song, "Song"), new EditorChoice<ShowKind>(ShowKind.Presentation, "Presentation") };
        PlacementBox.ItemsSource = new[]
        {
            new EditorChoice<CopyrightPlacement>(CopyrightPlacement.None, "None"),
            new EditorChoice<CopyrightPlacement>(CopyrightPlacement.FirstSlide, "First slide"),
            new EditorChoice<CopyrightPlacement>(CopyrightPlacement.LastSlide, "Last slide"),
        };
        SlideFitBox.ItemsSource = Enum.GetValues<BackgroundFit>().Select(f => new EditorChoice<BackgroundFit>(f, f.ToString())).ToList();
        PictureFitBox.ItemsSource = SlideFitBox.ItemsSource;
        SlideBackgroundPicker.Chosen += hex => Do(() => vm.SetSlideBackgroundColor(hex));
        SlideBackgroundPicker.Color = vm.SlideBackgroundColor;
        foreach (var hex in ColorPicker.Swatches)
        {
            var swatch = new Button { Width = 28, Height = 28, Margin = new Thickness(2), Background = FlowConverter.BrushOf(hex), Tag = hex, Focusable = false, ToolTip = hex };
            swatch.Click += (_, _) => SetColor(hex);
            Swatches.Children.Add(swatch);
        }

        editor.Visibility = Visibility.Collapsed;
        Panel.SetZIndex(editor, 10);
        Overlay.Children.Add(editor);
        editor.TextPaused += (_, _) =>
        {
            var (start, end) = editor.Caret;
            vm.SetText(editor.Model, start, end);
        };
        editor.UndoRequested += (_, _) => Do(vm.Undo);
        editor.RedoRequested += (_, _) => Do(vm.Redo);
        editor.SelectionChanged += (_, _) => SyncFormat();

        CommandBindings.Add(new CommandBinding(ApplicationCommands.Undo, (_, _) => Do(vm.Undo)));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Redo, (_, _) => Do(vm.Redo)));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Save, (_, _) => Do(() => vm.Save())));

        _ = new ListReorder(SlideList, DropLayer, DropLine, SlideFormat, (from, gap) => Do(() => vm.DropSlide(from, gap))); // decision 12
        vm.EditorReload += LoadEditor;
        vm.PropertyChanged += OnChanged;

        autosave = new DispatcherTimer(TimeSpan.FromSeconds(5), DispatcherPriority.Background, (_, _) => vm.Tick(), Dispatcher);
        autosave.Start();
        Activated += (_, _) => vm.Audio.LookAgain(); // an audio file that arrived meanwhile (SAFE-006)
        Deactivated += (_, _) =>
        {
            editor.FlushPause();
            vm.Deactivated();
        };
        audioTick = new DispatcherTimer(DispatcherPriority.Render, Dispatcher) { Interval = TimeSpan.FromMilliseconds(30) };
        audioTick.Tick += (_, _) => vm.Audio.Tick();
        WireTimeline();
        vm.Audio.PropertyChanged += OnAudioChanged;
        SyncAudio(string.Empty);

        Closing += OnClosing;
        Closed += (_, _) =>
        {
            autosave.Stop();
            audioTick.Stop();
            vm.Audio.PropertyChanged -= OnAudioChanged;
            vm.Audio.Dispose(); // playback stops with the window (decision 5)
            vm.EditorReload -= LoadEditor;
            vm.PropertyChanged -= OnChanged;
        };
    }

    public ShowEditorViewModel ViewModel => vm;

    /// <summary>Asks Save / Discard / Cancel when there are changes (SAFE-001).</summary>
    private void OnClosing(object? sender, CancelEventArgs e)
    {
        editor.FlushPause();
        if (!vm.ConfirmClose())
            e.Cancel = true;
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ShowEditorViewModel.CanvasModel):
                RenderPicture();
                break;
            case nameof(ShowEditorViewModel.Boxes) or nameof(ShowEditorViewModel.Pictures):
                DrawOverlay();
                break;
            case nameof(ShowEditorViewModel.IsPictureSelected):
                TextSettings.Visibility = vm.IsPictureSelected ? Visibility.Collapsed : Visibility.Visible;
                break;
            case nameof(ShowEditorViewModel.SelectedTextBox):
                SyncBoxSettings();
                break;
            case nameof(ShowEditorViewModel.SlideBackgroundColor):
                SlideBackgroundPicker.Color = vm.SlideBackgroundColor;
                break;
        }
    }

    private void OnChooseSlideImage(object sender, RoutedEventArgs e) => Do(vm.ChooseSlideBackgroundImage);

    /// <summary>Takes the pending typing pause (one undo step), then runs a toolbar action.</summary>
    private void Do(Action action)
    {
        editor.FlushPause();
        action();
        SyncFormat();
    }

    // ---- Canvas ----

    private void OnCanvasAreaSized(object sender, SizeChangedEventArgs e)
    {
        var ratio = Placement.Ratio(vm.Aspect);
        var width = Math.Max(1, Math.Min(CanvasArea.ActualWidth, CanvasArea.ActualHeight * ratio));
        canvas = new Size(Math.Floor(width), Math.Floor(width / ratio));
        Stage.Width = canvas.Width;
        Stage.Height = canvas.Height;

        var dpi = VisualTreeHelper.GetDpi(this);
        var pixels = Placement.CanvasSize(new PixelSize((int)(canvas.Width * dpi.DpiScaleX), (int)(canvas.Height * dpi.DpiScaleY)), vm.Aspect);
        renders = new PreRenderWindow(thread, images, pixels, vm.Aspect); // exactly the canvas: no bars
        RenderPicture();
        DrawOverlay();
        var (start, end) = editor.Visibility == Visibility.Visible ? editor.Caret : (0, 0);
        LoadEditor(new EditorCaret(vm.SlideIndex, vm.SelectedBox?.Id, start, end));
    }

    /// <summary>The slide as the Output draws it, with the edited box's text left out (decision 3).</summary>
    private async void RenderPicture()
    {
        if (renders is not { } window) return;
        var model = vm.CanvasModel;
        pictureModel = model;
        try
        {
            window.Keep(model);
            var slide = await window.GetAsync(model);
            if (!ReferenceEquals(pictureModel, model)) return;
            var image = new DrawingImage(SlideVisual.Create(slide, window.Output).Drawing);
            image.Freeze();
            Picture.Source = image;
        }
        catch (Exception ex)
        {
            log.Error("Editor canvas render failed", ex);
        }
    }

    private Rect ToCanvas(RectRelative g) => new(g.X * canvas.Width, g.Y * canvas.Height, g.Width * canvas.Width, g.Height * canvas.Height);

    /// <summary>Outlines for every box, a flag mark, and the Detached badge and handles of the selected box (decisions 7, 12).</summary>
    private void DrawOverlay()
    {
        foreach (var old in Overlay.Children.OfType<UIElement>().Where(c => c != editor).ToList())
            Overlay.Children.Remove(old);
        if (canvas.Width < 2) return;

        foreach (var box in vm.Boxes)
        {
            var r = ToCanvas(box.Geometry);
            var selected = box.Id == vm.SelectedBox?.Id;
            var outline = new Rectangle
            {
                Width = Math.Max(1, r.Width),
                Height = Math.Max(1, r.Height),
                Fill = Brushes.Transparent,
                Stroke = box.HasFlag ? Brushes.Red : selected ? new SolidColorBrush(Color.FromRgb(0x8A, 0xB4, 0xF8)) : new SolidColorBrush(Color.FromArgb(0x60, 0xFF, 0xFF, 0xFF)),
                StrokeThickness = box.HasFlag || selected ? 2 : 1,
                StrokeDashArray = selected ? null : [4, 3],
                ToolTip = box.HasFlag ? box.Flags : null,
                Cursor = Cursors.IBeam,
            };
            var id = box.Id;
            outline.MouseLeftButtonDown += (_, e) =>
            {
                e.Handled = true;
                Do(() => vm.SelectBox(id));
            };
            Place(outline, r.X, r.Y);

            // The outline itself (a band about 8 px wide, over the editor's edge): selects all the box's text.
            var frame = new Rectangle
            {
                Width = r.Width + 8,
                Height = r.Height + 8,
                Stroke = Brushes.Transparent,
                StrokeThickness = 8,
                Cursor = Cursors.Hand,
                ToolTip = "Click the outline to select all the text in this box",
            };
            Panel.SetZIndex(frame, 15);
            frame.MouseLeftButtonDown += (_, e) =>
            {
                e.Handled = true;
                Do(() => vm.SelectBox(id, allText: true));
            };
            Place(frame, r.X - 4, r.Y - 4);

            if (box.HasFlag)
                Place(Badge("⚠ " + box.Flags, Color.FromRgb(0xC5, 0x22, 0x1F)), r.X, Math.Max(0, r.Y - 20));
            if (selected && box.IsDetached)
                AddHandles(r);
        }

        foreach (var picture in vm.Pictures)
            AddPicture(picture);
    }

    /// <summary>
    /// A slide's own picture: an outline above the Text Box outlines and below the editor, so it takes clicks first except
    /// inside the Text Box being typed in (C3.1M decision 9). The selected one has the move bar and resize grip.
    /// </summary>
    private void AddPicture(EditorPicture picture)
    {
        var r = ToCanvas(picture.Geometry);
        var selected = picture.Index == vm.SelectedPicture?.Index;
        var outline = new Rectangle
        {
            Width = Math.Max(1, r.Width),
            Height = Math.Max(1, r.Height),
            Fill = Brushes.Transparent,
            Stroke = selected ? new SolidColorBrush(Color.FromRgb(0x8A, 0xB4, 0xF8)) : new SolidColorBrush(Color.FromArgb(0x90, 0xFD, 0xD6, 0x63)),
            StrokeThickness = selected ? 2 : 1,
            StrokeDashArray = selected ? null : [2, 2],
            Cursor = Cursors.Hand,
            ToolTip = "Picture",
        };
        Panel.SetZIndex(outline, 5);
        var index = picture.Index;
        outline.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            Do(() => vm.SelectPicture(index));
        };
        Place(outline, r.X, r.Y);
        if (selected)
            BoxHandles.Add(Overlay, r, moved => Do(() => vm.MovePicture(Relative(moved))));
    }

    private void AddHandles(Rect r)
    {
        Place(Badge("Detached", Color.FromRgb(0x19, 0x67, 0xD2)), r.Right - 70, Math.Max(0, r.Y - 30));
        BoxHandles.Add(Overlay, r, moved => Do(() => vm.MoveBox(Relative(moved))));
    }

    private RectRelative Relative(Rect r) => new(r.X / canvas.Width, r.Y / canvas.Height, r.Width / canvas.Width, r.Height / canvas.Height);

    private static Border Badge(string text, Color color) => new()
    {
        Background = new SolidColorBrush(color),
        Padding = new Thickness(4, 1, 4, 1),
        IsHitTestVisible = false,
        Child = new TextBlock { Text = text, Foreground = Brushes.White, FontSize = 11 },
    };

    private void Place(UIElement element, double x, double y)
    {
        Canvas.SetLeft(element, x);
        Canvas.SetTop(element, y);
        Overlay.Children.Add(element);
    }

    /// <summary>A click on the canvas outside every box: no box selected, all text shows.</summary>
    private void OnCanvasClick(object sender, MouseButtonEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, Overlay)) return;
        Do(() =>
        {
            vm.SelectPicture(null);
            vm.SelectBox(null);
        });
    }

    /// <summary>Lays the editor over the selected box and shows its text with this caret.</summary>
    private void LoadEditor(EditorCaret caret)
    {
        DrawOverlay();
        if (vm.SelectedTextBox is not { } box || vm.SelectedBox is not { } shown || canvas.Width < 2)
        {
            editor.Visibility = Visibility.Collapsed;
            return;
        }
        var r = ToCanvas(shown.Geometry);
        Canvas.SetLeft(editor, r.X);
        Canvas.SetTop(editor, r.Y);
        editor.Visibility = Visibility.Visible;
        editor.Load(box.Content, vm.SelectedDefaults, box, r.Size, canvas.Height);
        editor.Select(caret.Start, caret.End);
        editor.Focus();
        SyncFormat();
        SyncBoxSettings();
    }

    // ---- Toolbar ----

    /// <summary>Shows the selection's format in the toolbar (blank where mixed).</summary>
    private void SyncFormat()
    {
        if (editor.Visibility != Visibility.Visible) return;
        syncing = true;
        try
        {
            var format = editor.SelectionFormat;
            FontBox.Text = format.FontFamily ?? "";
            SizeBox.Text = format.FontSize?.ToString("0.#", CultureInfo.CurrentCulture) ?? "";
            BoldButton.IsChecked = format.Bold;
            ItalicButton.IsChecked = format.Italic;
            UnderlineButton.IsChecked = format.Underline;
            BulletsButton.IsChecked = format.List == ListKind.Bullet;
            NumberingButton.IsChecked = format.List == ListKind.Number;
            ColorSwatch.Background = format.ColorHex is { } hex ? FlowConverter.BrushOf(hex) : Brushes.Transparent;
        }
        finally
        {
            syncing = false;
        }
    }

    private void SyncBoxSettings()
    {
        syncing = true;
        try
        {
            var box = vm.SelectedTextBox;
            HAlignBox.SelectedIndex = box?.HAlign is { } h ? (int)h + 1 : 0;
            VAlignBox.SelectedIndex = box?.VAlign is { } v ? (int)v + 1 : 0;
            SpacingBox.SelectedIndex = box?.LineSpacing is { } s ? Math.Max(0, Array.IndexOf(Spacings, s) + 1) : 0;
        }
        finally
        {
            syncing = false;
        }
    }

    private void OnUndo(object sender, RoutedEventArgs e) => Do(vm.Undo);

    private void OnRedo(object sender, RoutedEventArgs e) => Do(vm.Redo);

    private void OnSave(object sender, RoutedEventArgs e) => Do(() => vm.Save());

    private void OnFontChosen(object? sender, EventArgs e)
    {
        if (!syncing && FontMenu.Chosen(FontBox) is { } family) Do(() => editor.SetFontFamily(family));
    }

    private void OnFontKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || string.IsNullOrWhiteSpace(FontBox.Text)) return;
        var family = FontBox.Text.Trim();
        Do(() => editor.SetFontFamily(family));
        e.Handled = true;
    }

    private void OnSizeChosen(object? sender, EventArgs e)
    {
        if (!syncing && SizeBox.SelectedItem is double size) Do(() => editor.SetFontSize(size));
    }

    private void OnSizeKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (double.TryParse(SizeBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var size)) Do(() => editor.SetFontSize(size));
        e.Handled = true;
    }

    private void SetColor(string? hex)
    {
        ColorButton.IsChecked = false;
        Do(() => editor.SetColor(hex));
    }

    private void OnDefaultColor(object sender, RoutedEventArgs e) => SetColor(null);

    private void OnHexColor(object sender, RoutedEventArgs e) => SetHex();

    private void OnHexKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        SetHex();
        e.Handled = true;
    }

    private void SetHex()
    {
        if (ColorPicker.Normalize(HexBox.Text) is { } hex)
            SetColor(hex);
        else
            MessageBox.Show(this, "Type a color as #RRGGBB, for example #FFD700.", "ChurchSlides");
    }

    private void OnLarger(object sender, RoutedEventArgs e) => Do(() => editor.StepFontSize(1));

    private void OnSmaller(object sender, RoutedEventArgs e) => Do(() => editor.StepFontSize(-1));

    private void OnBold(object sender, RoutedEventArgs e) => Do(editor.ToggleBold);

    private void OnItalic(object sender, RoutedEventArgs e) => Do(editor.ToggleItalic);

    private void OnUnderline(object sender, RoutedEventArgs e) => Do(editor.ToggleUnderline);

    private void OnBullets(object sender, RoutedEventArgs e) => Do(() => editor.ToggleList(ListKind.Bullet));

    private void OnNumbering(object sender, RoutedEventArgs e) => Do(() => editor.ToggleList(ListKind.Number));

    private void OnDecreaseIndent(object sender, RoutedEventArgs e) => Do(() => editor.ChangeIndent(-1));

    private void OnIncreaseIndent(object sender, RoutedEventArgs e) => Do(() => editor.ChangeIndent(1));

    private void OnClearFormatting(object sender, RoutedEventArgs e) => Do(editor.ClearFormatting);

    private void OnHAlign(object sender, SelectionChangedEventArgs e)
    {
        var i = HAlignBox.SelectedIndex;
        if (!syncing && i >= 0) Do(() => vm.SetHAlign(i == 0 ? null : (HorizontalAlign)(i - 1)));
    }

    private void OnVAlign(object sender, SelectionChangedEventArgs e)
    {
        var i = VAlignBox.SelectedIndex;
        if (!syncing && i >= 0) Do(() => vm.SetVAlign(i == 0 ? null : (VerticalAlign)(i - 1)));
    }

    private void OnSpacing(object sender, SelectionChangedEventArgs e)
    {
        var i = SpacingBox.SelectedIndex;
        if (!syncing && i >= 0) Do(() => vm.SetLineSpacing(i == 0 ? null : Spacings[i - 1]));
    }

    private void OnInsertOpened(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource != sender) return; // a submenu opening bubbles up here too
        editor.FlushPause();
        // Insert ▸ Variable (C3.2 decision 10) and Insert ▸ Timer (C5.1c decision 6): pick a name, or type one.
        FillNameMenu(VariableMenu, vm.InsertVariableNames, OnInsertVariable, "New Variable…", TokenChoice.Variable);
        FillNameMenu(TimerMenu, vm.InsertTimerNames, OnInsertTimer, "Other name…", TokenChoice.Timer);
        foreach (var item in InsertMenu.Items.OfType<MenuItem>())
            item.IsEnabled = vm.CanInsert; // C11.3 decision 2: greyed with no cursor in a Text Box
        TimerMenu.IsEnabled = vm.CanInsertTimer; // TMR-009
    }

    private void FillNameMenu(MenuItem menu, IReadOnlyList<string> names, RoutedEventHandler pick, string otherHeader, TokenChoice otherChoice)
    {
        menu.Items.Clear();
        foreach (var name in names)
        {
            var item = new MenuItem { Header = name.Replace("_", "__", StringComparison.Ordinal), Tag = name }; // "_" marks an access key
            item.Click += pick;
            menu.Items.Add(item);
        }
        if (menu.Items.Count > 0) menu.Items.Add(new Separator());
        var other = new MenuItem { Header = otherHeader, Tag = otherChoice.ToString() };
        other.Click += OnInsert;
        menu.Items.Add(other);
    }

    private void OnInsertTimer(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string name }) return;
        Do(() =>
        {
            if (editor.Visibility == Visibility.Visible && vm.MakeTimerToken(name) is { } token) editor.InsertToken(token);
        });
    }

    private void OnInsertVariable(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string name }) return;
        Do(() =>
        {
            if (editor.Visibility == Visibility.Visible) editor.InsertToken(new VariableToken { Name = name });
        });
    }

    private void OnInsert(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string tag } || !Enum.TryParse<TokenChoice>(tag, out var choice)) return;
        Do(() =>
        {
            if (editor.Visibility == Visibility.Visible && vm.MakeToken(choice) is { } token)
                editor.InsertToken(token);
        });
    }

    // ---- Box commands ----

    private void OnAddBox(object sender, RoutedEventArgs e) => Do(vm.AddTextBox);

    private void OnAddPicture(object sender, RoutedEventArgs e) => Do(vm.AddPicture);

    private void OnDeleteBox(object sender, RoutedEventArgs e) => Do(vm.DeleteBox);

    private void OnDetach(object sender, RoutedEventArgs e) => Do(vm.Detach);

    private void OnReattach(object sender, RoutedEventArgs e) => Do(vm.Reattach);

    // ---- Slide list (C2.4 decision 12) ----

    private void OnAddSlide(object sender, RoutedEventArgs e) => Do(vm.AddSlide);

    private void OnDuplicateSlide(object sender, RoutedEventArgs e) => Do(vm.DuplicateSlide);

    private void OnInsertScripture(object sender, RoutedEventArgs e) => Do(vm.InsertScripture);

    private void OnDeleteSlide(object sender, RoutedEventArgs e) => Do(vm.DeleteSlide);

    private void OnMoveUp(object sender, RoutedEventArgs e) => Do(vm.MoveSlideUp);

    private void OnMoveDown(object sender, RoutedEventArgs e) => Do(vm.MoveSlideDown);

    /// <summary>A right-click selects the slide under the pointer, so the menu acts on it; elsewhere in the list no menu opens.</summary>
    private void OnSlideRightClick(object sender, MouseButtonEventArgs e)
    {
        menuSlide = ListReorder.RowAt(SlideList, e.OriginalSource) is { } row ? SlideList.ItemContainerGenerator.IndexFromContainer(row) : -1;
        if (menuSlide >= 0) vm.SlideIndex = menuSlide;
    }

    private void OnSlideMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (menuSlide < 0 || menuSlide >= vm.Slides.Count)
        {
            e.Handled = true;
            return;
        }
        // SVC-027: a Service item's skips are set in the Service editor, not here.
        SkipItem.Visibility = SkipSeparator.Visibility = vm.ShowsSkipMarks ? Visibility.Visible : Visibility.Collapsed;
        SkipItem.IsChecked = vm.Slides[menuSlide].IsSkipped;
        SkipItem.IsEnabled = vm.CanSkip; // SVC-025
        SkipItem.ToolTip = vm.SkipToolTip ?? "Services that add this Show start with this slide skipped";
        NoAutoAdvanceItem.Visibility = vm.Slides[menuSlide].HasAutoAdvance ? Visibility.Visible : Visibility.Collapsed;
        TitleColorItem.IsEnabled = vm.CanSetTitleColor(menuSlide);
        TitleColorItem.ToolTip = TitleColorItem.IsEnabled ? null : ShowEditorViewModel.NoTitleColorReason;
        var chosen = vm.TitleColorOf(menuSlide);
        foreach (var item in TitleColorItem.Items.OfType<MenuItem>())
            item.IsChecked = (string?)item.Tag == chosen;
    }

    /// <summary>Title color ▸ Automatic, a separator, then the palette with a swatch each (C10.2 decision 7, SHOW-009).</summary>
    private void BuildTitleColorMenu()
    {
        TitleColorItem.Items.Add(ColorItem("Automatic", null, null));
        TitleColorItem.Items.Add(new Separator());
        foreach (var color in SlideTitleColors.Palette)
            TitleColorItem.Items.Add(ColorItem(color.DisplayName, color.Name, color.Hex));
    }

    private MenuItem ColorItem(string header, string? name, string? hex)
    {
        // The swatch goes in the header, so the check mark has the icon column to itself.
        object content = header;
        if (hex is not null)
        {
            var swatch = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            swatch.Freeze();
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new Rectangle { Width = 14, Height = 14, RadiusX = 2, RadiusY = 2, Fill = swatch, Margin = new Thickness(0, 0, 8, 0) });
            row.Children.Add(new TextBlock { Text = header });
            content = row;
        }
        var item = new MenuItem { Header = content, Tag = name };
        item.Click += (_, _) => Do(() => vm.SetTitleColor(menuSlide, name));
        return item;
    }

    private void OnAutoAdvance(object sender, RoutedEventArgs e) => Do(() => vm.AutoAdvance(menuSlide));

    private void OnNoAutoAdvance(object sender, RoutedEventArgs e) => Do(() => vm.RemoveAutoAdvance(menuSlide));

    private void OnSkipItem(object sender, RoutedEventArgs e) => Do(() => vm.SetSkipped(menuSlide, SkipItem.IsChecked));

    /// <summary>Ctrl+Up/Down moves the selected slide; the list keeps the focus so the keys can repeat.</summary>
    private void OnSlideListKey(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control || e.Key is not (Key.Up or Key.Down)) return;
        e.Handled = true;
        Do(e.Key == Key.Up ? vm.MoveSlideUp : vm.MoveSlideDown);
        SlideList.UpdateLayout();
        (SlideList.ItemContainerGenerator.ContainerFromIndex(vm.SlideIndex) as ListBoxItem)?.Focus();
    }

    /// <summary>Commits a Details field or the label on Enter (decision 14); leaving the field commits too.</summary>
    private void OnFieldKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox box) return;
        e.Handled = true;
        editor.FlushPause();
        BindingOperations.GetBindingExpression(box, TextBox.TextProperty)?.UpdateSource();
    }

    // ---- Tags (CAT-008) ----

    private void OnTagKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                vm.AddTag();
                break;
            case Key.Down:
                vm.MoveSuggestion(1);
                break;
            case Key.Up:
                vm.MoveSuggestion(-1);
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void OnTagSuggestionClick(object sender, MouseButtonEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is not string tag) return;
        vm.AddTag(tag);
        TagBox.Focus();
    }

    private void OnRemoveTag(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string tag }) vm.RemoveTag(tag);
    }

    // ---- Audio tab (C4.2) ----

    private AudioTabViewModel AudioVm => vm.Audio;

    private void WireTimeline()
    {
        Timeline.Seeked += at => AudioVm.Seek(at);
        Timeline.CueMoved += (slide, at) => Do(() => AudioVm.MoveCue(slide, at));
        Timeline.TrimStartMoved += at => Do(() => AudioVm.MoveTrimStart(at));
        Timeline.TrimEndMoved += at => Do(() => AudioVm.MoveTrimEnd(at));
        Timeline.CueClicked += slide => AudioVm.SelectedRowIndex = AudioVm.Rows.ToList().FindIndex(r => r.SlideId == slide);
    }

    private void OnAudioChanged(object? sender, PropertyChangedEventArgs e) => SyncAudio(e.PropertyName ?? string.Empty);

    /// <summary>The timeline, play head, tick timer and preview follow the tab's view-model.</summary>
    private void SyncAudio(string property)
    {
        var all = property.Length == 0;
        if (all || property is nameof(AudioTabViewModel.SelectedRowIndex) or nameof(AudioTabViewModel.Peaks))
        {
            Timeline.Length = AudioVm.Length;
            Timeline.TrimStart = AudioVm.TrimStart;
            Timeline.TrimEnd = AudioVm.TrimEnd;
            Timeline.Markers = AudioVm.Markers;
            Timeline.Selected = AudioVm.SelectedRow?.SlideId;
            Timeline.Peaks = AudioVm.Peaks;
            Timeline.InvalidateVisual();
        }
        if (all || property is nameof(AudioTabViewModel.IsPlaying) or nameof(AudioTabViewModel.Position))
        {
            Timeline.SetPosition(AudioVm.Position, AudioVm.IsPlaying);
            audioTick.IsEnabled = AudioVm.IsPlaying;
        }
        if (all || property is nameof(AudioTabViewModel.PreviewSlideIndex))
        {
            var i = AudioVm.PreviewSlideIndex;
            AudioPreview.DataContext = i >= 0 && i < vm.Slides.Count ? vm.Slides[i] : null;
        }
    }

    private void OnChooseAudio(object sender, RoutedEventArgs e) => Do(AudioVm.ChooseFile);

    private void OnRemoveAudio(object sender, RoutedEventArgs e) => Do(AudioVm.Remove);

    private void OnAudioPlay(object sender, RoutedEventArgs e) => AudioVm.Play();

    private void OnAudioStop(object sender, RoutedEventArgs e) => AudioVm.Stop();

    private void OnNudge(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string step })
            Do(() => AudioVm.Nudge(double.Parse(step, CultureInfo.InvariantCulture)));
    }

    private void OnClearCue(object sender, RoutedEventArgs e) => Do(AudioVm.ClearCue);

    private bool draggingVolume;

    private void OnVolumeDragStarted(object sender, DragStartedEventArgs e) => draggingVolume = true;

    /// <summary>Releasing the thumb saves the volume as one undo step (AUD-023, C10.3 decision 8).</summary>
    private void OnVolumeDragCompleted(object sender, DragCompletedEventArgs e)
    {
        draggingVolume = false;
        Do(() => AudioVm.SetVolume((int)VolumeSlider.Value));
    }

    /// <summary>While dragging the preview follows; a key or a click on the track saves at once. The binding's own updates are ignored.</summary>
    private void OnVolumeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        var percent = (int)Math.Round(e.NewValue);
        if (draggingVolume)
            AudioVm.PreviewVolume(percent);
        else if (percent != AudioVm.VolumePercent)
            Do(() => AudioVm.SetVolume(percent));
    }

    /// <summary>Showing the Audio tab loads the waveform (C5.2g decision 3); leaving it stops the editor's playback (decision 5).</summary>
    private void OnTabChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, Tabs)) return;
        if (ReferenceEquals(Tabs.SelectedItem, AudioTab))
            AudioVm.Enter();
        else
            AudioVm.Leave();
    }

    /// <summary>Space on the Audio tab while playing taps the next slide's Cue (decision 3); not while typing a time, and key repeat is ignored.</summary>
    private void OnTabsKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Space || !ReferenceEquals(Tabs.SelectedItem, AudioTab) || !AudioVm.IsPlaying) return;
        if (Keyboard.FocusedElement is TextBox) return;
        e.Handled = true;
        if (!e.IsRepeat) Do(() => AudioVm.Tap());
    }

    /// <summary>For the editors list: whether this window edits the Show.</summary>
    public bool Edits(Id<Show> id) => vm.ShowId == id;
}
