using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Rendering;

namespace ChurchSlides.App.Templates;

/// <summary>
/// The Template editor window (C3.1b, sketch in docs/archive/plans/C3.1.md). Thin: behavior is in
/// <see cref="TemplateEditorViewModel"/>. Draws the preview with the real renderer, outlines every box with handles on
/// the selected one, autosaves on a timer and on losing focus, and asks before closing with changes (SAFE-001).
/// </summary>
public partial class TemplateEditorWindow : Window
{

    private readonly TemplateEditorViewModel vm;
    private readonly RenderThread thread;
    private readonly ImageCache images;
    private readonly FileLog log;
    private readonly DispatcherTimer autosave;
    private PixelSize? pixels;
    private Size canvas;
    private RenderModel? pictureModel;
    private bool syncing;

    public TemplateEditorWindow(TemplateEditorViewModel vm, RenderThread thread, ImageCache images, FileLog log, Func<IReadOnlyList<FontMenuItem>> fontMenu)
    {
        InitializeComponent();
        this.vm = vm;
        this.thread = thread;
        this.images = images;
        this.log = log;
        DataContext = vm;

        FontMenu.Attach(FontBox, fontMenu); // SLD-021e
        SizeBox.ItemsSource = FontSizeSteps.Sizes;
        FitBox.ItemsSource = Enum.GetValues<BackgroundFit>().Select(f => new EditorChoice<BackgroundFit>(f, f.ToString())).ToList();
        PictureFitBox.ItemsSource = FitBox.ItemsSource;
        // C11.3 decision 8: the entries as BoxSettingChoices lists them; no Template entry here.
        HAlignDrop.Chosen += i => Do(() => vm.HAlign = BoxSettingChoices.HAlign(vm.HAlign).Entries[i].Value!.Value);
        VAlignDrop.Chosen += i => Do(() => vm.VAlign = BoxSettingChoices.VAlign(vm.VAlign).Entries[i].Value!.Value);
        SpacingDrop.Chosen += i => Do(() => vm.LineSpacing = BoxSettingChoices.LineSpacing(vm.LineSpacing).Entries[i].Value!.Value);
        TextColor.Chosen += hex => Do(() => vm.ColorHex = hex);
        ShadowPicker.Chosen += hex => Do(() => vm.ShadowColor = hex);
        OutlinePicker.Chosen += hex => Do(() => vm.OutlineColor = hex);
        OutlineWidthBox.ItemsSource = Enumerable.Range(TemplateEditorViewModel.MinOutlineWidth, TemplateEditorViewModel.MaxOutlineWidth - TemplateEditorViewModel.MinOutlineWidth + 1).ToList();
        BackgroundPicker.Chosen += hex => Do(() => vm.SetBackgroundColor(hex));

        CommandBindings.Add(new CommandBinding(ApplicationCommands.Undo, (_, _) => Do(vm.Undo)));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Redo, (_, _) => Do(vm.Redo)));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Save, (_, _) => Do(() => vm.Save())));
        vm.PropertyChanged += OnChanged;
        Sync();

        autosave = new DispatcherTimer(TimeSpan.FromSeconds(5), DispatcherPriority.Background, (_, _) => vm.Tick(), Dispatcher);
        autosave.Start();
        Deactivated += (_, _) =>
        {
            CommitField();
            vm.Deactivated();
        };
        Closing += OnClosing;
        Closed += (_, _) =>
        {
            autosave.Stop();
            vm.PropertyChanged -= OnChanged;
        };
    }

    public TemplateEditorViewModel ViewModel => vm;

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        CommitField();
        if (!vm.ConfirmClose())
            e.Cancel = true;
    }

    /// <summary>Every refresh raises <see cref="TemplateEditorViewModel.PreviewModel"/>: redraw and show the fields afresh.</summary>
    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TemplateEditorViewModel.PreviewModel)) return;
        Sync();
        RenderPicture();
        DrawOverlay();
    }

    /// <summary>Takes a half-typed field first (so it lands as its own step), then runs a button's action.</summary>
    private void Do(Action action)
    {
        CommitField();
        action();
    }

    private static void CommitField()
    {
        if (Keyboard.FocusedElement is TextBox box)
            BindingOperations.GetBindingExpression(box, TextBox.TextProperty)?.UpdateSource();
    }

    /// <summary>The fields not bound in XAML: font, size and the color swatches.</summary>
    private void Sync()
    {
        syncing = true;
        try
        {
            if (!FontBox.IsKeyboardFocusWithin) FontBox.Text = vm.FontFamily;
            if (!SizeBox.IsKeyboardFocusWithin) SizeBox.Text = vm.FontSize.ToString("0.#", CultureInfo.CurrentCulture);
            TextColor.Color = vm.ColorHex;
            ShadowPicker.Color = vm.ShadowColor;
            OutlinePicker.Color = vm.OutlineColor;
            BackgroundPicker.Color = vm.BackgroundIsImage ? null : vm.BackgroundColor;
            HAlignDrop.Show(BoxSettingChoices.HAlign(vm.HAlign));
            VAlignDrop.Show(BoxSettingChoices.VAlign(vm.VAlign));
            SpacingDrop.Show(BoxSettingChoices.LineSpacing(vm.LineSpacing));
        }
        finally
        {
            syncing = false;
        }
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
        pixels = Placement.CanvasSize(new PixelSize((int)(canvas.Width * dpi.DpiScaleX), (int)(canvas.Height * dpi.DpiScaleY)), vm.Aspect);
        RenderPicture();
        DrawOverlay();
    }

    /// <summary>
    /// The preview as the Output draws it. Library images (background and pictures) come through the image cache; a
    /// chosen background not yet in the Library is decoded from where it is, at canvas size (decision 6).
    /// </summary>
    private async void RenderPicture()
    {
        if (pixels is not { } output) return;
        var model = vm.PreviewModel;
        var pending = vm.PreviewImageFile;
        var aspect = vm.Aspect;
        pictureModel = model;
        try
        {
            var loaded = await SlideImages.LoadAsync(images, model, output, aspect);
            if (model.Background is { Kind: MediaKind.Image, MediaPath: null } && pending is not null)
                loaded = loaded with { Background = await Task.Run(() => Decode(pending, output)) };
            var slide = await thread.InvokeAsync(() => SlideRenderer.Render(model, output, aspect, loaded));
            if (!ReferenceEquals(pictureModel, model)) return;
            var image = new DrawingImage(SlideVisual.Create(slide, output).Drawing);
            image.Freeze();
            Picture.Source = image;
        }
        catch (Exception ex)
        {
            log.Error("Template preview render failed", ex);
        }
    }

    private static BitmapSource? Decode(string file, PixelSize size)
    {
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(file);
            image.DecodePixelWidth = size.Width;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is IOException or NotSupportedException or UnauthorizedAccessException or UriFormatException)
        {
            return null; // drawn as a missing image
        }
    }

    private Rect ToCanvas(RectRelative g) => new(g.X * canvas.Width, g.Y * canvas.Height, g.Width * canvas.Width, g.Height * canvas.Height);

    private RectRelative Relative(Rect r) => new(r.X / canvas.Width, r.Y / canvas.Height, r.Width / canvas.Width, r.Height / canvas.Height);

    /// <summary>An outline per box and picture (click to select); the selected one has the move and resize handles.</summary>
    private void DrawOverlay()
    {
        Overlay.Children.Clear();
        if (canvas.Width < 2) return;

        // One outline per row of the list: the Text Boxes, then the pictures (C3.1M decision 10).
        var geometries = vm.Template.Boxes.Select(b => b.Geometry).Concat(vm.Template.PictureBoxes.Select(p => p.Geometry)).ToList();
        var rows = vm.Boxes;
        for (var i = 0; i < rows.Count; i++)
        {
            var index = i;
            var r = ToCanvas(geometries[i]);
            var selected = i == vm.SelectedBoxIndex;
            var outline = new Rectangle
            {
                Width = Math.Max(1, r.Width),
                Height = Math.Max(1, r.Height),
                Fill = Brushes.Transparent,
                Stroke = selected ? new SolidColorBrush(Color.FromRgb(0x8A, 0xB4, 0xF8))
                    : rows[i].IsPicture ? new SolidColorBrush(Color.FromArgb(0x90, 0xFD, 0xD6, 0x63)) : new SolidColorBrush(Color.FromArgb(0x90, 0xFF, 0xFF, 0xFF)),
                StrokeThickness = selected ? 2 : 1,
                StrokeDashArray = selected ? null : rows[i].IsPicture ? [2, 2] : [4, 3],
                Cursor = Cursors.Hand,
                ToolTip = rows[i].ToString(),
            };
            // The others stay clickable inside the selected one; pictures above boxes, as in the Show editor (decision 9).
            Panel.SetZIndex(outline, (selected ? 0 : 1) + (rows[i].IsPicture ? 2 : 0));
            outline.MouseLeftButtonDown += (_, e) =>
            {
                e.Handled = true;
                Do(() => vm.SelectedBoxIndex = index);
            };
            Canvas.SetLeft(outline, r.X);
            Canvas.SetTop(outline, r.Y);
            Overlay.Children.Add(outline);
            if (selected)
                BoxHandles.Add(Overlay, r, moved => Do(() => vm.MoveBox(Relative(moved))));
        }
    }

    // ---- Buttons and fields ----

    private void OnUndo(object sender, RoutedEventArgs e) => Do(vm.Undo);

    private void OnRedo(object sender, RoutedEventArgs e) => Do(vm.Redo);

    private void OnSave(object sender, RoutedEventArgs e) => Do(() => vm.Save());

    private void OnChooseImage(object sender, RoutedEventArgs e) => Do(vm.ChooseBackgroundImage);

    private void OnAddBox(object sender, RoutedEventArgs e) => Do(vm.AddBox);

    private void OnAddPicture(object sender, RoutedEventArgs e) => Do(vm.AddPicture);

    private void OnRenameBox(object sender, RoutedEventArgs e) => Do(vm.RenameBox);

    private void OnRemoveBox(object sender, RoutedEventArgs e) => Do(vm.RemoveBox);

    private void OnFontChosen(object? sender, EventArgs e)
    {
        if (!syncing && FontMenu.Chosen(FontBox) is { } family) vm.FontFamily = family;
    }

    private void OnFontKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        vm.FontFamily = FontBox.Text;
    }

    private void OnFontLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!FontBox.IsKeyboardFocusWithin && FontBox.Text != vm.FontFamily) vm.FontFamily = FontBox.Text;
    }

    private void OnSizeChosen(object? sender, EventArgs e)
    {
        if (!syncing && SizeBox.SelectedItem is double size) vm.FontSize = size;
    }

    private void OnSizeKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        TypedSize();
    }

    private void OnLarger(object sender, RoutedEventArgs e) => vm.StepFontSize(1);

    private void OnSmaller(object sender, RoutedEventArgs e) => vm.StepFontSize(-1);

    private void OnSizeLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!SizeBox.IsKeyboardFocusWithin) TypedSize();
    }

    private void TypedSize()
    {
        if (double.TryParse(SizeBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var size) && Math.Abs(size - vm.FontSize) > 0.01)
            vm.FontSize = size;
        else
            Sync();
    }

    /// <summary>Commits a Position field on Enter; leaving the field commits too.</summary>
    private void OnFieldKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox box) return;
        e.Handled = true;
        BindingOperations.GetBindingExpression(box, TextBox.TextProperty)?.UpdateSource();
    }
}
