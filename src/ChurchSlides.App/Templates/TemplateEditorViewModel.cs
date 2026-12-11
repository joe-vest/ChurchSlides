using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using ChurchSlides.Engine;
using ChurchSlides.Rendering;

namespace ChurchSlides.App.Templates;

/// <summary>The Template editor's questions: the editor ones plus a box name, a warning and an image file.</summary>
public interface ITemplateEditorPrompts : IEditorPrompts
{
    /// <summary>Null when cancelled.</summary>
    string? AskText(string message, string initial);

    bool Confirm(string message, string action);
}

/// <summary>A row in the editor's list: a Text Box (the copyright box marked ©) or a picture, by its file name (C3.1M decision 10).</summary>
public sealed record TemplateBoxRow(string Name, bool IsCopyrightBox, bool IsPicture = false)
{
    public override string ToString() => IsPicture ? "Picture: " + Name : IsCopyrightBox ? Name + "  ©" : Name;
}

/// <summary>
/// The Template editor (C3.1b, decisions 3-8): the box list and its commands, the selected box's position (in % of the
/// canvas) and text defaults (size in points of a 1080-line screen, as the Show editor), the background, a preview
/// resolved through <see cref="SlideResolver"/> (decision 5), undo over whole-Template snapshots (SAFE-003), drafts and
/// Save through <see cref="EditorFlows"/> (SAFE-001, LIB-006). A chosen background image stays outside the Library
/// until Save copies it in (LIB-003). The Template always has a box, so one is always selected. Use on the UI thread.
/// </summary>
public sealed class TemplateEditorViewModel : ObservableObject
{
    public const int UndoSteps = 50;

    /// <summary>The preview's sample metadata for the copyright box (decision 5).</summary>
    public const string SampleTitle = "Song title";

    private static readonly string[] AllProperties =
    [
        nameof(Template), nameof(TemplateId), nameof(IsDirty), nameof(Title), nameof(Aspect), nameof(SelectedBoxIndex), nameof(SelectedBox),
        nameof(IsPictureSelected), nameof(IsTextBoxSelected), nameof(SelectedName), nameof(PictureFit),
        nameof(X), nameof(Y), nameof(Width), nameof(Height), nameof(FontFamily), nameof(FontNote), nameof(FontSize), nameof(ColorHex), nameof(Bold),
        nameof(Italic), nameof(HAlign), nameof(VAlign), nameof(LineSpacing), nameof(Shadow), nameof(ShadowColor),
        nameof(Outline), nameof(OutlineColor), nameof(OutlineWidth), nameof(IsCopyrightBox), nameof(BackgroundIsImage),
        nameof(BackgroundDescription), nameof(BackgroundColor), nameof(BackgroundFit), nameof(PreviewImageFile), nameof(PreviewModel),
        nameof(CanUndo), nameof(CanRedo), nameof(Notices),
    ];

    private readonly TemplateEditSession session;
    private readonly TemplateOperations operations;
    private readonly LoadedLibrary library;
    private readonly ITemplateEditorPrompts prompts;
    private readonly InstalledFonts installedFonts;
    private readonly UndoHistory<EditorState, Selection> history = new(UndoSteps, Key);
    private IReadOnlyList<TemplateBoxRow> boxes = [];
    private string? pendingImage;
    private string? selectedName;
    private int? selectedPicture;
    private string? draftNotice;
    private string? elsewhereNotice;
    private string? baseline;

    public TemplateEditorViewModel(TemplateEditSession session, TemplateOperations operations, LoadedLibrary library, ITemplateEditorPrompts prompts,
        InstalledFonts installedFonts)
    {
        this.session = session;
        this.operations = operations;
        this.library = library;
        this.prompts = prompts;
        this.installedFonts = installedFonts;
        draftNotice = EditorFlows.OfferDraft(session, prompts, session.Draft.Name, "Template");
        StartOver();
    }

    public Template Template => session.Draft;

    /// <summary>Changes after a Save as copy.</summary>
    public Id<Template> TemplateId => session.Id;

    public bool IsDirty => session.IsDirty;

    /// <summary>"Hymns", with a dot while there are unsaved changes.</summary>
    /// <summary>The window title: the screen name, then the Template (C5.2f decision 3).</summary>
    public string Title => $"Template Editor: {Template.Name}" + (IsDirty ? " ●" : "");

    public CanvasAspect Aspect => library.Settings.Canvas;

    public IReadOnlyList<TemplateBoxRow> Boxes
    {
        get => boxes;
        private set => SetProperty(ref boxes, value);
    }

    /// <summary>The selected row: the Text Boxes first, then the pictures.</summary>
    public int SelectedBoxIndex
    {
        get => selectedPicture is { } picture ? Template.Boxes.Length + picture : Template.Boxes.IndexOf(Box);
        set
        {
            if (value < 0 || value >= Template.Boxes.Length + Template.PictureBoxes.Length || value == SelectedBoxIndex) return; // the list passes -1 while its rows are replaced
            if (value < Template.Boxes.Length)
            {
                selectedName = Template.Boxes[value].Name;
                selectedPicture = null;
            }
            else
            {
                selectedPicture = value - Template.Boxes.Length;
            }
            history.Record(State, Selected); // so undoing the next change comes back here
            Refresh();
        }
    }

    /// <summary>The selected Text Box, or the last one selected while a picture is.</summary>
    public TemplateBox SelectedBox => Box;

    /// <summary>A picture row is selected: the panel shows Position and Fit, no Text defaults (C3.1M decision 10).</summary>
    public bool IsPictureSelected => selectedPicture is not null;

    public bool IsTextBoxSelected => !IsPictureSelected;

    /// <summary>"Body", or "Picture: logo.png".</summary>
    public string SelectedName => Picture is { } p ? "Picture: " + FileName(p) : Box.Name;

    /// <summary>The preview: each content box shows its own name, the copyright box the Library's format (decision 5).</summary>
    public RenderModel PreviewModel { get; private set; } = null!;

    /// <summary>The chosen image not yet copied into the Library, which the preview draws from where it is; else null.</summary>
    public string? PreviewImageFile => BackgroundIsImage ? pendingImage : null;

    public bool CanUndo => history.CanUndo;

    public bool CanRedo => history.CanRedo;

    /// <summary>Draft restored, Template changed elsewhere.</summary>
    public IReadOnlyList<string> Notices => [.. new[] { draftNotice, elsewhereNotice }.OfType<string>()];

    private TemplateBox Box => (selectedName is { } name ? TemplateEditing.Find(Template, name) : null) ?? Template.Boxes[0];

    private TextDefaults Defaults => Box.Defaults;

    private SlidePictureBox? Picture => selectedPicture is { } i ? Template.PictureBoxes[i] : null;

    /// <summary>What Position edits: the selected picture's geometry, else the selected Text Box's.</summary>
    private RectRelative Geometry => Picture?.Geometry ?? Box.Geometry;

    private Selection Selected => new(selectedName, selectedPicture);

    private EditorState State => new(Template, pendingImage);

    // ---- Position, in % of the canvas (decision 4) ----

    public double X
    {
        get => Percent(Geometry.X);
        set => MoveBox(Geometry with { X = value / 100 });
    }

    public double Y
    {
        get => Percent(Geometry.Y);
        set => MoveBox(Geometry with { Y = value / 100 });
    }

    public double Width
    {
        get => Percent(Geometry.Width);
        set => MoveBox(Geometry with { Width = value / 100 });
    }

    public double Height
    {
        get => Percent(Geometry.Height);
        set => MoveBox(Geometry with { Height = value / 100 });
    }

    /// <summary>A drag on the canvas or a Position field: kept inside the canvas (decision 7), one undo step.</summary>
    public void MoveBox(RectRelative geometry)
    {
        if (selectedPicture is { } index)
            ChangePictures(PictureBoxEditing.Move(Template.PictureBoxes, index, geometry));
        else
            Apply(TemplateEditing.MoveBox(Template, Box.Name, geometry));
    }

    // ---- Pictures (C3.1M decision 10, SLD-033) ----

    /// <summary>Fit, Fill or Stretch of the selected picture.</summary>
    public BackgroundFit PictureFit
    {
        get => Picture?.Fit ?? BackgroundFit.Fit;
        set
        {
            if (selectedPicture is { } index) ChangePictures(PictureBoxEditing.SetFit(Template.PictureBoxes, index, value));
        }
    }

    /// <summary>
    /// Add picture…: the chosen image is copied into the Library at once, not at Save (decision 10), and placed
    /// centered as a Fit box shaped like the image, then selected.
    /// </summary>
    public void AddPicture()
    {
        if (prompts.ChoosePicture() is not { } file) return;
        var import = operations.ImportBackground(file);
        if (import.Path is not { } path)
        {
            prompts.ShowError(import.Error ?? "The image can't be copied into the Library.");
            return;
        }
        var (width, height) = ImageHeader.SizeOf(file);
        var box = new SlidePictureBox { MediaPath = path, Fit = BackgroundFit.Fit, Geometry = PictureBoxEditing.NewGeometry(width, height, Placement.Ratio(Aspect)) };
        selectedPicture = Template.PictureBoxes.Length;
        ChangePictures(PictureBoxEditing.Add(Template.PictureBoxes, box));
    }

    private void ChangePictures(ImmutableArray<SlidePictureBox> pictures) =>
        Change(TemplateEditing.SetPictureBoxes(Template, pictures), pendingImage);

    private static string FileName(SlidePictureBox picture) => Path.GetFileName(picture.MediaPath.Value);

    // ---- Text defaults (decision 4) ----

    public string FontFamily
    {
        get => Defaults.FontFamily;
        set
        {
            if (!string.IsNullOrWhiteSpace(value)) SetDefaults(Defaults with { FontFamily = value.Trim() });
        }
    }

    /// <summary>Beside the font box when the selected box's font isn't on this computer (SLD-021e, C10.9 decision 7); else null.</summary>
    public string? FontNote => installedFonts.Contains(FontFamily) ? null : "⚠ Not installed on this computer";

    /// <summary>Points of a 1080-line screen, stored as a fraction of the canvas height (96 ↔ 0.0889).</summary>
    public double FontSize
    {
        get => Math.Round(Defaults.FontSizeRelative * SlideTextEditor.ReferenceLines, 1);
        set => SetDefaults(Defaults with
        {
            FontSizeRelative = Math.Round(Math.Clamp(value, SlideTextEditor.MinFontSize, SlideTextEditor.MaxFontSize) / SlideTextEditor.ReferenceLines, 6),
        });
    }

    /// <summary>One step larger or smaller through the size list (SLD-021c); one undo step like setting the size.</summary>
    public void StepFontSize(int direction) => FontSize = FontSizeSteps.Step(FontSize, direction);

    /// <summary><c>#RRGGBB</c>; anything else is ignored.</summary>
    public string ColorHex
    {
        get => Defaults.ColorHex;
        set
        {
            if (ColorPicker.Normalize(value) is { } hex) SetDefaults(Defaults with { ColorHex = hex });
            else Refresh();
        }
    }

    public bool Bold
    {
        get => Defaults.Bold;
        set => SetDefaults(Defaults with { Bold = value });
    }

    public bool Italic
    {
        get => Defaults.Italic;
        set => SetDefaults(Defaults with { Italic = value });
    }

    public HorizontalAlign HAlign
    {
        get => Defaults.HAlign;
        set => SetDefaults(Defaults with { HAlign = value });
    }

    public VerticalAlign VAlign
    {
        get => Defaults.VAlign;
        set => SetDefaults(Defaults with { VAlign = value });
    }

    /// <summary>0.8-2.0, as in the Show editor.</summary>
    public double LineSpacing
    {
        get => Defaults.LineSpacing;
        set => SetDefaults(Defaults with
        {
            LineSpacing = Math.Round(Math.Clamp(value, ShowEditorViewModel.MinLineSpacing, ShowEditorViewModel.MaxLineSpacing), 2),
        });
    }

    /// <summary>SLD-025 (decision 12): the box's text gets <see cref="Domain.Model.Shadow.Default"/>, drawn at pre-render.</summary>
    public bool Shadow
    {
        get => Defaults.Shadow is not null;
        set => SetDefaults(Defaults with { Shadow = value ? Defaults.Shadow ?? Domain.Model.Shadow.Default : null });
    }

    /// <summary>The shadow's color as <c>#RRGGBB</c>; its opacity stays as it is (60% for a new shadow).</summary>
    public string ShadowColor
    {
        get => "#" + ShadowArgb[^6..];
        set
        {
            if (Defaults.Shadow is { } shadow && ColorPicker.Normalize(value) is { } hex)
                SetDefaults(Defaults with { Shadow = shadow with { ColorHex = "#" + ShadowArgb[1..3] + hex[1..] } });
        }
    }

    /// <summary>The shadow's color as <c>#AARRGGBB</c>.</summary>
    private string ShadowArgb
    {
        get
        {
            var hex = (Defaults.Shadow ?? Domain.Model.Shadow.Default).ColorHex.ToUpperInvariant();
            return hex.Length == 7 ? "#FF" + hex[1..] : hex;
        }
    }

    /// <summary>The Outline row's Width choices: whole pixels of a 1080-line screen (SLD-025a, C10.5 decision 6).</summary>
    public const int MinOutlineWidth = 1;

    public const int MaxOutlineWidth = 8;

    /// <summary>SLD-025a (C10.5 decision 6): the box's text gets <see cref="Domain.Model.Outline.Default"/>, drawn around the letters.</summary>
    public bool Outline
    {
        get => Defaults.Outline is not null;
        set => SetDefaults(Defaults with { Outline = value ? Defaults.Outline ?? Domain.Model.Outline.Default : null });
    }

    /// <summary>The outline's color as <c>#RRGGBB</c>; ignored while there is no outline.</summary>
    public string OutlineColor
    {
        get => (Defaults.Outline ?? Domain.Model.Outline.Default).ColorHex.ToUpperInvariant();
        set
        {
            if (Defaults.Outline is { } outline && ColorPicker.Normalize(value) is { } hex)
                SetDefaults(Defaults with { Outline = outline with { ColorHex = hex } });
        }
    }

    /// <summary>
    /// The outline's width in whole pixels of a 1080-line screen, 1-8, stored as a fraction of canvas height. The getter
    /// rounds, so a hand-edited width still shows; ignored while there is no outline.
    /// </summary>
    public int OutlineWidth
    {
        get => Math.Clamp((int)Math.Round((Defaults.Outline ?? Domain.Model.Outline.Default).Thickness * SlideTextEditor.ReferenceLines), MinOutlineWidth, MaxOutlineWidth);
        set
        {
            if (Defaults.Outline is { } outline)
                SetDefaults(Defaults with { Outline = outline with { Thickness = Math.Round(Math.Clamp(value, MinOutlineWidth, MaxOutlineWidth) / SlideTextEditor.ReferenceLines, 6) } });
        }
    }

    private void SetDefaults(TextDefaults defaults) => Apply(TemplateEditing.SetDefaults(Template, Box.Name, defaults));

    // ---- Boxes (decisions 7, 8) ----

    /// <summary>
    /// The Copyright box tick: marks the selected box, unmarking any other (CCLI-004); unticked leaves none. When slides
    /// use the box, says how many first, because their words move (C11.2 decision 7).
    /// </summary>
    public bool IsCopyrightBox
    {
        get => Box.IsCopyrightBox;
        set
        {
            if (value == Box.IsCopyrightBox) return;
            var edit = TemplateEditing.SetCopyrightBox(Template, value ? Box.Name : null);
            if (edit.Succeeded && value && !ConfirmBoxUse(Box, "Use for copyright", "Their words will show in the first box."))
            {
                Refresh(); // the check box goes back
                return;
            }
            Apply(edit);
        }
    }

    /// <summary>"box 2", "box 3" … at the centre, selected.</summary>
    public void AddBox()
    {
        var edit = TemplateEditing.AddBox(Template);
        Apply(edit, edit.Template.Boxes[^1].Name);
    }

    /// <summary>Asks for the new name; when slides use the box, says how many first (decision 8). Nothing else is rewritten.</summary>
    public void RenameBox()
    {
        var box = Box;
        if (prompts.AskText("New name for the box:", box.Name) is not { } name) return;
        var edit = TemplateEditing.RenameBox(Template, box.Name, name);
        if (!edit.Succeeded)
        {
            prompts.ShowError(edit.RefusedReason!);
            return;
        }
        var sameName = string.Equals(box.Name, name.Trim(), StringComparison.OrdinalIgnoreCase); // boxes match ignoring case
        if (!sameName && !ConfirmBoxUse(box, "Rename", BoxGone)) return;
        Apply(edit, name.Trim());
    }

    /// <summary>When slides use the box, says how many first (decision 8). The last content box can't go.</summary>
    public void RemoveBox()
    {
        if (selectedPicture is { } picture)
        {
            // Nothing binds to a picture, so there is nothing to ask (decision 10). The picture before it is selected next.
            selectedPicture = picture > 0 ? picture - 1 : null;
            ChangePictures(PictureBoxEditing.Remove(Template.PictureBoxes, picture));
            return;
        }
        var box = Box;
        var edit = TemplateEditing.RemoveBox(Template, box.Name);
        if (!edit.Succeeded)
        {
            prompts.ShowError(edit.RefusedReason!);
            return;
        }
        if (!ConfirmBoxUse(box, "Remove", BoxGone)) return;
        var index = Math.Min(Template.Boxes.IndexOf(box), edit.Template.Boxes.Length - 1);
        Apply(edit, edit.Template.Boxes[index].Name);
    }

    /// <summary>What renaming or removing a box does to the slides that use it.</summary>
    private const string BoxGone = "They will show in the first box and be flagged until a box has that name again.";

    /// <summary>The decision 8 warning: "12 slides in 4 Shows use the box "verse". …", ending in what happens to them.</summary>
    private bool ConfirmBoxUse(TemplateBox box, string action, string outcome)
    {
        if (box.IsCopyrightBox) return true; // slides never place text in it (TPL-001)
        var use = operations.BoxUse(Template, box.Name);
        return use.Slides == 0 || prompts.Confirm(
            $"{Count(use.Slides, "slide")} in {Count(use.Shows, "Show")} {(use.Slides == 1 ? "uses" : "use")} the box \"{box.Name}\". {outcome}", action);
    }

    private static string Count(int n, string noun) => $"{n} {noun}{(n == 1 ? "" : "s")}";

    // ---- Background (decision 6, SLD-006) ----

    public bool BackgroundIsImage => Template.Background.Kind == MediaKind.Image;

    /// <summary>"Color #0B2545" or "Image hymn-rays.jpg".</summary>
    public string BackgroundDescription => BackgroundIsImage
        ? "Image " + Path.GetFileName(pendingImage ?? Template.Background.MediaPath?.Value ?? "(none)")
        : "Color " + BackgroundColor;

    public string BackgroundColor => Template.Background.ColorHex ?? "#000000";

    /// <summary>Fit, Fill or Stretch of the image.</summary>
    public BackgroundFit BackgroundFit
    {
        get => Template.Background.Fit;
        set => Change(Template with { Background = Template.Background with { Fit = value } }, pendingImage);
    }

    public void SetBackgroundColor(string hex)
    {
        if (ColorPicker.Normalize(hex) is not { } color) return;
        Change(Template with { Background = new Background { Kind = MediaKind.SolidColor, ColorHex = color, Fit = Template.Background.Fit } }, null);
    }

    /// <summary>Asks for an image. It is copied into <c>media/images/</c> only at Save (LIB-003).</summary>
    public void ChooseBackgroundImage()
    {
        if (prompts.ChooseImage() is not { } file) return;
        Change(Template with { Background = new Background { Kind = MediaKind.Image, Fit = Template.Background.Fit } }, file);
    }

    // ---- Undo (SAFE-003) ----

    public void Undo() => Restore(history.Undo());

    public void Redo() => Restore(history.Redo());

    private void Restore(UndoSnapshot<EditorState, Selection>? snapshot)
    {
        if (snapshot is null) return;
        pendingImage = snapshot.Value.PendingImage;
        session.Change(snapshot.Value.Template);
        (selectedName, selectedPicture) = snapshot.Caret;
        Refresh();
    }

    // ---- Drafts, Save and close (decision 3) ----

    /// <summary>Called every few seconds: autosaves when due (SAFE-002).</summary>
    public void Tick() => session.AutosaveIfDue();

    /// <summary>The window lost focus: autosave now (SAFE-002).</summary>
    public void Deactivated() => session.AutosaveNow();

    /// <summary>Copies a chosen image into the Library, then saves through the overwrite check (LIB-006). True when saved.</summary>
    public bool Save()
    {
        if (pendingImage is { } file)
        {
            var import = operations.ImportBackground(file);
            if (import.Path is not { } path)
            {
                prompts.ShowError(import.Error ?? "The image can't be copied into the Library.");
                return false;
            }
            pendingImage = null;
            session.Change(Template with { Background = Template.Background with { MediaPath = path } });
            history.Record(State, Selected);
        }

        var end = EditorFlows.Save(session, prompts, Template.Name);
        switch (end)
        {
            case SaveEnd.Saved:
                elsewhereNotice = null;
                draftNotice = null;
                baseline = LoadedJson();
                Refresh();
                return true;

            case SaveEnd.Reloaded or SaveEnd.SavedAsCopy:
                elsewhereNotice = null;
                StartOver();
                return end == SaveEnd.SavedAsCopy;

            default:
                Refresh();
                return false;
        }
    }

    /// <summary>True when the window may close: no changes, saved, or discarded (SAFE-001).</summary>
    public bool ConfirmClose() => EditorFlows.ConfirmClose(session, prompts, Template.Name, Save);

    /// <summary>
    /// LIB-007: a change to this Template from elsewhere is not loaded under the editor, only noted. Settings changes
    /// (the copyright format, the canvas) redraw the preview.
    /// </summary>
    public void OnLibraryChanged(LibraryChanges changes)
    {
        if (!changes.IsOwn && changes.Templates && LoadedJson() != baseline)
            elsewhereNotice = "This Template was changed elsewhere. Your edits are kept; Save offers Reload or Save as copy.";
        if (changes.Templates || changes.Settings) Refresh();
    }

    // ---- Internals ----

    private static string Key(EditorState state) => VersionedFile.Serialize(state.Template) + "\n" + state.PendingImage;

    private static double Percent(double fraction) => Math.Round(fraction * 100, 2);

    private string? LoadedJson() =>
        library.TemplateSet.Templates.TryGetValue(TemplateId, out var loaded) ? VersionedFile.Serialize(loaded) : null;

    /// <summary>A Template edit: refused ones are reported and change nothing.</summary>
    private void Apply(TemplateEditResult edit, string? select = null)
    {
        if (!edit.Succeeded)
        {
            prompts.ShowError(edit.RefusedReason!);
            Refresh(); // fields show the Template again
            return;
        }
        Change(edit.Template, pendingImage, select);
    }

    /// <summary>One undo step when anything changed; the fields are shown afresh either way.</summary>
    private void Change(Template template, string? pending, string? select = null)
    {
        if (select is not null)
        {
            selectedName = select;
            selectedPicture = null;
        }
        var state = new EditorState(template, pending);
        if (Key(state) != Key(State))
        {
            pendingImage = pending;
            session.Change(template);
        }
        history.Record(State, Selected);
        Refresh();
    }

    /// <summary>A fresh start: after opening, Reload or Save as copy.</summary>
    private void StartOver()
    {
        pendingImage = null;
        selectedName = Template.Boxes.FirstOrDefault()?.Name;
        selectedPicture = null;
        history.Reset(State, Selected);
        baseline = LoadedJson();
        Refresh();
    }

    private void Refresh()
    {
        selectedName = Box.Name;
        if (selectedPicture >= Template.PictureBoxes.Length) selectedPicture = null;
        var rows = Template.Boxes.Select(b => new TemplateBoxRow(b.Name, b.IsCopyrightBox))
            .Concat(Template.PictureBoxes.Select(p => new TemplateBoxRow(FileName(p), IsCopyrightBox: false, IsPicture: true)))
            .ToList();
        if (!rows.SequenceEqual(Boxes)) Boxes = rows;
        PreviewModel = Preview(Template, library.Settings);
        foreach (var name in AllProperties) OnPropertyChanged(name);
    }

    /// <summary>A one-slide Song with a text box per content box, resolved as the Output would (decision 5).</summary>
    private static RenderModel Preview(Template template, LibrarySettings settings)
    {
        var slide = new Slide
        {
            Id = Id<Slide>.New(),
            TemplateOverrideId = template.Id,
            TextBoxes =
            [
                .. template.Boxes.Where(b => !b.IsCopyrightBox).Select(b => new SlideTextBox
                {
                    Id = Id<SlideTextBox>.New(),
                    TemplateBoxName = b.Name,
                    Content = new RichText { Paragraphs = [new Paragraph { Inlines = [new TextRun { Text = b.Name }] }] },
                }),
            ],
        };
        var show = new Show
        {
            Id = Id<Show>.New(),
            Title = SampleTitle,
            Kind = ShowKind.Song,
            CopyrightPlacement = CopyrightPlacement.FirstSlide,
            Metadata = new SongMetadata { Authors = "Author", Copyright = "2024 Publisher", CcliSongNumber = "1234567" },
            Slides = [slide],
        };
        return SlideResolver.Resolve(slide, new ResolutionContext
        {
            Templates = new TemplateSet([template], [], null),
            Library = settings,
            Show = show,
            Position = new SlidePosition(IsFirst: true, IsLast: true),
        });
    }

    /// <summary>What undo restores: the Template and a chosen image not yet in the Library.</summary>
    private sealed record EditorState(Template Template, string? PendingImage);

    /// <summary>What undo brings back as selected: a Text Box by name, or a picture by its place in the list.</summary>
    private sealed record Selection(string? Box, int? Picture);
}
