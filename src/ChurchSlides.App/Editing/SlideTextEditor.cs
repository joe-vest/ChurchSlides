using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Text;
using DomainParagraph = ChurchSlides.Domain.Text.Paragraph;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The toolbar's view of the selection (C2.3 decision 5): effective values, null where the selection is mixed.
/// <see cref="FontSize"/> is in points of a 1080-line screen. <see cref="List"/> is the list kind of every paragraph
/// the selection touches, null when they differ or aren't in a list (SLD-024).
/// </summary>
public sealed record SelectionFormat(string? FontFamily, double? FontSize, string? ColorHex, bool? Bold, bool? Italic, bool? Underline, ListKind? List);

/// <summary>
/// The rich-text editor for one Text Box (C2.3b, D-3): a <see cref="RichTextBox"/> laid out like the renderer
/// (SLD-026). Typing goes through the control; formatting, paste and tokens go through the model
/// (<see cref="RichTextEdit"/>) and reload the document, so the control's quirks can't change what is stored.
/// Undo belongs to the window (D-2): the control's own is off and Ctrl+Z / Ctrl+Y are passed on as events.
/// </summary>
public sealed class SlideTextEditor : RichTextBox
{
    /// <summary>Font sizes are shown in points of a 1080-line screen (decision 5).</summary>
    public const double ReferenceLines = 1080;

    public const double MinFontSize = 8;
    public const double MaxFontSize = 400;

    private readonly DispatcherTimer pause;
    private TextDefaults defaults = new();
    private SlideTextBox box = new() { Id = Domain.Id<SlideTextBox>.New() };
    private Size boxSize = new(100, 100);
    private double canvasHeight = ReferenceLines;
    private bool loading;

    public SlideTextEditor()
    {
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);
        Padding = new Thickness(0);
        AcceptsReturn = true;
        AcceptsTab = false;
        IsUndoEnabled = false;
        AllowDrop = false; // drag and drop would bypass the paste rules
        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; // Hidden, not Disabled: ExtentHeight is then the text height
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);

        TokenChips.Guard(this);
        DataObject.AddCopyingHandler(this, OnCopying);
        DataObject.AddPastingHandler(this, OnPasting);

        Bind(ApplicationCommands.Undo, () => UndoRequested?.Invoke(this, EventArgs.Empty));
        Bind(ApplicationCommands.Redo, () => RedoRequested?.Invoke(this, EventArgs.Empty));
        InputBindings.Add(new KeyBinding(ApplicationCommands.Redo, Key.Z, ModifierKeys.Control | ModifierKeys.Shift));
        Bind(EditingCommands.ToggleBold, ToggleBold);
        Bind(EditingCommands.ToggleItalic, ToggleItalic);
        Bind(EditingCommands.ToggleUnderline, ToggleUnderline);
        Bind(EditingCommands.ToggleBullets, () => ToggleList(ListKind.Bullet));
        Bind(EditingCommands.ToggleNumbering, () => ToggleList(ListKind.Number));
        Bind(EditingCommands.IncreaseIndentation, () => ChangeIndent(1));
        Bind(EditingCommands.DecreaseIndentation, () => ChangeIndent(-1));
        Bind(EditingCommands.IncreaseFontSize, () => StepFontSize(1));
        Bind(EditingCommands.DecreaseFontSize, () => StepFontSize(-1));
        // Formatting the model can't store (C2.3 decision 16), and per-paragraph alignment (decision 8).
        foreach (var blocked in new[]
                 {
                     EditingCommands.AlignLeft, EditingCommands.AlignCenter, EditingCommands.AlignRight, EditingCommands.AlignJustify,
                     EditingCommands.ToggleSubscript, EditingCommands.ToggleSuperscript,
                 })
        {
            Bind(blocked, () => { });
        }
        PreviewKeyDown += (_, e) =>
        {
            if (HandleKey(e.Key, Keyboard.Modifiers)) e.Handled = true;
        };

        pause = new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background, (_, _) => CommitNow(), Dispatcher);
        pause.Stop(); // this constructor starts the timer, and nothing is typed yet
        TextChanged += (_, _) =>
        {
            if (loading) return;
            AlignVertically();
            pause.Stop();
            pause.Start();
        };
    }

    /// <summary>Raised after 300 ms without typing, and straight after each command (one undo step each, decision 13).</summary>
    public event EventHandler? TextPaused;

    public event EventHandler? UndoRequested;
    public event EventHandler? RedoRequested;

    /// <summary>The box's text as normalized rich text.</summary>
    public RichText Model => FlowConverter.ToModel(Document, canvasHeight);

    /// <summary>The selection as offsets in the model's plain text.</summary>
    public (int Start, int End) Caret => (TextOffsets.Offset(Document, Selection.Start), TextOffsets.Offset(Document, Selection.End));

    /// <summary>
    /// Shows a Text Box's text. <paramref name="boxSize"/> and <paramref name="canvasHeight"/> are in the editor's
    /// pixels (the canvas as drawn on screen); font sizes scale with the canvas height (SLD-005).
    /// </summary>
    public void Load(RichText text, TextDefaults templateDefaults, SlideTextBox textBox, Size size, double height)
    {
        defaults = templateDefaults;
        box = textBox;
        boxSize = size;
        canvasHeight = height;
        // Exactly the box (C2.3 decision 4, measured in C2.3b): with the document's side padding at 0 the control
        // breaks lines where the renderer does, at every scale and font size tried.
        Width = size.Width;
        Height = size.Height;
        Reload(text, 0, 0);
    }

    /// <summary>Selects by offsets (a caret when both are equal).</summary>
    public void Select(int start, int end) => Selection.Select(TextOffsets.PointerAt(Document, start), TextOffsets.PointerAt(Document, end));

    /// <summary>Takes the pending typing pause now (before undo, a command or saving).</summary>
    public void FlushPause()
    {
        if (pause.IsEnabled) CommitNow();
    }

    // ---- Formatting (decisions 5, 6, 10; VAR-006 by RichTextEdit.Format) ----

    public void SetFontFamily(string family) => FormatSelection(
        f => (f ?? RunFormat.None) with { FontFamily = family },
        TextElement.FontFamilyProperty, new FontFamily(family));

    /// <summary>Size in points of a 1080-line screen, stored as a fraction of the canvas height (decision 5).</summary>
    public void SetFontSize(double points)
    {
        var relative = Math.Round(Math.Clamp(points, MinFontSize, MaxFontSize) / ReferenceLines, 6);
        FormatSelection(f => (f ?? RunFormat.None) with { FontSize = relative }, TextElement.FontSizeProperty, relative * canvasHeight);
    }

    /// <summary>
    /// One step larger (<paramref name="direction"/> above 0) or smaller (SLD-021c). Each run steps from its own size, text
    /// with none from the Template default; with a caret the next typed text takes the stepped size.
    /// </summary>
    public void StepFontSize(int direction)
    {
        var (start, end) = Caret;
        if (start == end)
        {
            SetFontSize(FontSizeSteps.Step(SelectionFormat.FontSize ?? defaults.FontSizeRelative * ReferenceLines, direction));
            return;
        }
        var model = Model;
        var widened = RichTextEdit.ExpandToTokens(model, start, end);
        Replace(RichTextEdit.Format(model, start, end, f =>
        {
            var points = (f?.FontSize ?? defaults.FontSizeRelative) * ReferenceLines;
            var relative = Math.Round(FontSizeSteps.Step(points, direction) / ReferenceLines, 6);
            return (f ?? RunFormat.None) with { FontSize = relative };
        }), widened);
    }

    /// <summary>A color as <c>#RRGGBB</c>, or null for the Template default (removes the run's color, decision 6).</summary>
    public void SetColor(string? hex)
    {
        if (hex is null)
        {
            FormatSelection(f => (f ?? RunFormat.None) with { ColorHex = null }, null, null);
            return;
        }
        FormatSelection(f => (f ?? RunFormat.None) with { ColorHex = hex }, TextElement.ForegroundProperty, FlowConverter.BrushOf(hex));
    }

    public void ToggleBold()
    {
        var bold = SelectionFormat.Bold != true;
        FormatSelection(f => (f ?? RunFormat.None) with { Bold = bold }, TextElement.FontWeightProperty, bold ? FontWeights.Bold : FontWeights.Normal);
    }

    public void ToggleItalic()
    {
        var italic = SelectionFormat.Italic != true;
        FormatSelection(f => (f ?? RunFormat.None) with { Italic = italic }, TextElement.FontStyleProperty, italic ? FontStyles.Italic : FontStyles.Normal);
    }

    public void ToggleUnderline()
    {
        var underline = SelectionFormat.Underline != true;
        FormatSelection(f => (f ?? RunFormat.None) with { Underline = underline }, System.Windows.Documents.Inline.TextDecorationsProperty, FlowConverter.Decorations(underline));
    }

    // ---- Lists and indent (SLD-024, C3.1L decisions 8 and 9) ----

    /// <summary>Makes every paragraph the selection touches a list of this kind, or no list when they all already are one (the indent stays).</summary>
    public void ToggleList(ListKind kind)
    {
        var (start, end) = Caret;
        var model = Model;
        var off = Touched(model, start, end).All(p => p.List == kind);
        Replace(RichTextEdit.SetList(model, start, end, off ? null : kind), (start, end));
    }

    /// <summary>Indents every paragraph the selection touches by a number of levels.</summary>
    public void ChangeIndent(int delta)
    {
        var (start, end) = Caret;
        Replace(RichTextEdit.ChangeIndent(Model, start, end, delta), (start, end));
    }

    /// <summary>
    /// The list keys (decision 9), true when handled: Tab and Shift+Tab indent; Enter on an empty list paragraph ends
    /// the list; Backspace at the very start of a list paragraph removes its marker. Everything else (Enter in a list
    /// paragraph with text carries the list on) is left to the control.
    /// </summary>
    public bool HandleKey(Key key, ModifierKeys modifiers)
    {
        if (key == Key.Tab && modifiers is ModifierKeys.None or ModifierKeys.Shift)
        {
            ChangeIndent(modifiers == ModifierKeys.Shift ? -1 : 1);
            return true;
        }
        var (start, end) = Caret;
        if (modifiers != ModifierKeys.None || key is not (Key.Enter or Key.Back) || start != end) return false;

        var model = Model;
        var paragraph = Touched(model, start, start).Single();
        if (paragraph.List is null) return false;
        // A line break (SLD-021b) is also a '\n' in the plain text, so the paragraph start is found by index.
        var handled = key == Key.Enter
            ? paragraph.Inlines.IsEmpty
            : start == 0 || RichTextEdit.ParagraphRange(model, start - 1, start - 1).First != RichTextEdit.ParagraphRange(model, start, start).First;
        if (handled) Replace(RichTextEdit.SetList(model, start, start, null), (start, start));
        return handled;
    }

    /// <summary>Removes the run formatting from the selection, or from the whole box with no selection (TPL-025).</summary>
    public void ClearFormatting()
    {
        var (start, end) = Caret;
        if (start == end) (start, end) = (0, RichTextEdit.Length(Model));
        Replace(RichTextEdit.Format(Model, start, end, _ => null), Caret);
    }

    /// <summary>The selection's effective format for the toolbar: null where it is mixed.</summary>
    public SelectionFormat SelectionFormat
    {
        get
        {
            var (model, start, end) = WidenedSelection();
            var inlines = Inlines(model, start, end);
            if (start == end && inlines.Count == 0) inlines = Inlines(model, start - 1, start);
            if (start == end && inlines.Count == 0) inlines = Inlines(model, start, start + 1);
            var formats = inlines.Select(i => i.Format ?? RunFormat.None).DefaultIfEmpty(RunFormat.None).ToList();

            T? Same<T>(Func<RunFormat, T> read) => formats.Select(read).Distinct().Count() == 1 ? read(formats[0]) : default;
            return new SelectionFormat(
                Same(f => f.FontFamily ?? defaults.FontFamily),
                Same<double?>(f => Math.Round((f.FontSize ?? defaults.FontSizeRelative) * ReferenceLines, 1)),
                Same(f => f.ColorHex ?? defaults.ColorHex),
                Same<bool?>(f => f.Bold ?? defaults.Bold),
                Same<bool?>(f => f.Italic ?? defaults.Italic),
                Same<bool?>(f => f.Underline ?? false),
                Touched(model, start, end).Select(p => p.List).Distinct().ToList() is [var list] ? list : null);
        }
    }

    // ---- Tokens, copy and paste (decisions 10, 11) ----

    /// <summary>Inserts a token at the selection, replacing it, and puts the caret after it.</summary>
    public void InsertToken(Token token) =>
        ReplaceSelection(new RichText { Paragraphs = [new DomainParagraph { Inlines = [new TokenRun { Token = token }] }] });

    /// <summary>Replaces the selection (widened to whole tokens) with a fragment and puts the caret after it.</summary>
    public void ReplaceSelection(RichText fragment)
    {
        var (model, start, end) = WidenedSelection();
        var caret = start + RichTextEdit.Length(fragment);
        Replace(RichTextEdit.Splice(model, start, end, fragment), (caret, caret));
    }

    private void OnCopying(object sender, DataObjectCopyingEventArgs e)
    {
        if (e.IsDragDrop) return;
        var (model, start, end) = WidenedSelection();
        EditorClipboard.Write(e.DataObject, RichTextEdit.Slice(model, start, end));
    }

    /// <summary>The model and the selection widened to whole tokens.</summary>
    private (RichText Model, int Start, int End) WidenedSelection()
    {
        var model = Model;
        var (start, end) = Caret;
        (start, end) = RichTextEdit.ExpandToTokens(model, start, end);
        return (model, start, end);
    }

    private void OnPasting(object sender, DataObjectPastingEventArgs e)
    {
        e.CancelCommand();
        var fragment = EditorClipboard.Read(e.DataObject);
        // Not now: the control is inside its own change block and won't let the document be replaced.
        Dispatcher.BeginInvoke(() => ReplaceSelection(fragment));
    }

    // ---- Internals ----

    /// <summary>
    /// A range is formatted through the model. A caret has nothing to format, so the control's own pending format
    /// is set instead and the next typed text takes it (<paramref name="property"/> null: nothing happens).
    /// </summary>
    private void FormatSelection(Func<RunFormat?, RunFormat?> change, DependencyProperty? property, object? value)
    {
        var (start, end) = Caret;
        if (start == end)
        {
            if (property is not null) Selection.ApplyPropertyValue(property, value);
            Focus();
            return;
        }
        var model = Model;
        var widened = RichTextEdit.ExpandToTokens(model, start, end);
        Replace(RichTextEdit.Format(model, start, end, change), widened);
    }

    private void Replace(RichText text, (int Start, int End) selection)
    {
        pause.Stop();
        Reload(text, selection.Start, selection.End);
        Focus();
        CommitNow();
    }

    private void Reload(RichText text, int selectionStart, int selectionEnd)
    {
        loading = true;
        try
        {
            Document = FlowConverter.ToDocument(text, defaults, box, canvasHeight);
            AlignVertically();
            Select(selectionStart, selectionEnd);
        }
        finally
        {
            loading = false;
        }
    }

    private void CommitNow()
    {
        pause.Stop();
        TextPaused?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// The control can't align text vertically, so the document's top padding does it, by the renderer's rule
    /// (SLD-023): overflowing text starts at the top.
    /// </summary>
    private void AlignVertically()
    {
        var doc = Document;
        var current = doc.PagePadding.Top;
        UpdateLayout();
        var textHeight = ExtentHeight - current;
        var spare = Math.Max(0, boxSize.Height - textHeight);
        var wanted = Math.Round((box.VAlign ?? defaults.VAlign) switch
        {
            VerticalAlign.Top => 0,
            VerticalAlign.Bottom => spare,
            _ => spare / 2,
        }, 2);
        // Always set as a whole: the control gives a new document its own side padding (5 px each side), which made
        // lines break early and moved left-aligned text (the spike's "5 px allowance").
        if (Math.Abs(wanted - current) > 0.01 || doc.PagePadding.Left != 0 || doc.PagePadding.Right != 0)
            doc.PagePadding = new Thickness(0, wanted, 0, 0);
    }

    /// <summary>The paragraphs a range touches (an empty text has one).</summary>
    private static IEnumerable<DomainParagraph> Touched(RichText text, int start, int end)
    {
        var (first, last) = RichTextEdit.ParagraphRange(text, start, end);
        var paragraphs = text.Paragraphs.IsDefaultOrEmpty ? [new DomainParagraph()] : text.Paragraphs;
        return paragraphs.Skip(first).Take(last - first + 1);
    }

    private static List<Domain.Text.Inline> Inlines(RichText text, int start, int end) =>
        start < 0 || end <= start ? [] : [.. RichTextEdit.Slice(text, start, end).Paragraphs.SelectMany(p => p.Inlines)];

    private void Bind(ICommand command, Action action) =>
        CommandBindings.Add(new CommandBinding(command, (_, e) =>
        {
            action();
            e.Handled = true;
        }, (_, e) =>
        {
            e.CanExecute = true;
            e.Handled = true;
        }));
}
