using System.Collections.Immutable;
using System.Globalization;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.App.Services;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using ChurchSlides.Engine;
using ChurchSlides.Rendering;
using ChurchSlides.Storage;

namespace ChurchSlides.App.Editing;

public enum CloseChoice { Save, Discard, Cancel }

public enum ConflictChoice { Reload, SaveAsCopy, Cancel }

/// <summary>The Insert menu (C2.3 decision 10, SLD-027, CCLI-003).</summary>
public enum TokenChoice { Variable, Timer, ShowTitle, Authors, Copyright, CcliNumber, ChurchLicense }

/// <summary>The questions the editor asks. The window shows dialogs; tests answer from a queue.</summary>
public interface IEditorPrompts
{
    /// <summary>Closing with unsaved changes (SAFE-001).</summary>
    CloseChoice AskSaveChanges(string title);

    /// <summary>Save found the file changed elsewhere (LIB-006).</summary>
    ConflictChoice AskChangedElsewhere(string title);

    /// <summary>True to restore the draft found when opening, false to discard it. <paramref name="stale"/>: the file changed since.</summary>
    bool AskRestoreDraft(string title, bool stale);

    /// <summary>A Variable or Timer name, or null when cancelled.</summary>
    string? AskName(string what);

    /// <summary>A background image: a PNG, JPEG or BMP file (C3.1 decisions 6, 13). Null when cancelled.</summary>
    string? ChooseImage();

    /// <summary>Add picture…: an image for a Picture Box, a PNG, JPEG or BMP file (SLD-031, C11.2 decision 11). Null when cancelled.</summary>
    string? ChoosePicture();

    /// <summary>An MP3 file for the Show's audio (C4.2 decision 8, AUD-001). Null when cancelled.</summary>
    string? ChooseAudio();

    /// <summary>Auto-advance…: the wait in seconds, starting from <paramref name="seconds"/> (C5.2 decision 12). Null when cancelled.</summary>
    string? AskAutoAdvance(string seconds);

    /// <summary>Insert Scripture (SCR-022, C7.3 decision 7): true when the dialog's Insert made slides; false when cancelled.</summary>
    bool AskInsertScripture(InsertScriptureViewModel dialog);

    /// <summary>A Template-bound box was moved or resized (C11.3 decision 15, TPL-023): true for Detach, false for Cancel.</summary>
    bool AskDetachOnMove();

    void ShowError(string message);
}

/// <summary>Where the caret was: slide, Text Box and offsets in its text (C2.3 decision 13), or the selected Picture Box.</summary>
public sealed record EditorCaret(int SlideIndex, Id<SlideTextBox>? Box, int Start, int End, int? Picture = null);

/// <summary>One of the current slide's own Picture Boxes on the canvas, by its place in the slide's list (C3.1M decision 9).</summary>
public sealed record EditorPicture(int Index, RectRelative Geometry);

/// <summary>A Text Box on the canvas, with its resolved geometry and flags (C2.3 decisions 7, 12).</summary>
public sealed record EditorBox(Id<SlideTextBox> Id, string? Name, RectRelative Geometry, bool IsDetached, bool Overflows, bool NotInTemplate, bool TimerNotAlone)
{
    public bool HasFlag => Overflows || NotInTemplate || TimerNotAlone;

    /// <summary>The flags as one line for the canvas.</summary>
    public string Flags => string.Join(" · ", new[]
    {
        Overflows ? "Text overflows its box" : null,
        NotInTemplate ? $"Box \"{Name}\" is not in the Template" : null,
        TimerNotAlone ? "Timer must be alone in its box" : null,
    }.OfType<string>());
}

/// <summary>A slide in the editor's list.</summary>
public sealed class EditorSlideRow(int number) : ObservableObject
{
    private string label = "";
    private string? titleColor;
    private bool hasFlag;
    private bool isSkipped;
    private string? actionMark;
    private bool hasAutoAdvance;
    private ImageSource? thumbnail;

    public int Number { get; } = number;

    public string Label
    {
        get => label;
        internal set => SetProperty(ref label, value);
    }

    /// <summary>The title's color as <c>#RRGGBB</c>, chosen or automatic; null keeps the title plain (SHOW-009).</summary>
    public string? TitleColor
    {
        get => titleColor;
        internal set => SetProperty(ref titleColor, value);
    }

    /// <summary>A box on the slide overflows, is not in the Template, or has a Timer that isn't alone (decision 12).</summary>
    public bool HasFlag
    {
        get => hasFlag;
        internal set => SetProperty(ref hasFlag, value);
    }

    /// <summary>Marked Skipped in the catalog (SHOW-008): dimmed in the list.</summary>
    public bool IsSkipped
    {
        get => isSkipped;
        internal set => SetProperty(ref isSkipped, value);
    }

    /// <summary>"⏵ 8 s" for an auto-advance, "⚡" for other Actions, both, or null (C5.2 decision 12).</summary>
    public string? ActionMark
    {
        get => actionMark;
        internal set => SetProperty(ref actionMark, value);
    }

    /// <summary>The slide auto-advances: No auto-advance is offered.</summary>
    public bool HasAutoAdvance
    {
        get => hasAutoAdvance;
        internal set => SetProperty(ref hasAutoAdvance, value);
    }

    public ImageSource? Thumbnail
    {
        get => thumbnail;
        internal set => SetProperty(ref thumbnail, value);
    }

    internal RenderModel? Model { get; set; }
}

/// <summary>An entry in one of the editor's drop-downs (Templates, Categories).</summary>
public sealed record EditorChoice<T>(T Value, string Name)
{
    public override string ToString() => Name;
}

/// <summary>
/// The Show editor (C2.3c): the slide list, the selected slide and Text Box, the canvas picture, box commands, undo
/// and redo over whole-Show snapshots (D-2, SAFE-003), and the save and close flows through <see cref="IEditorPrompts"/>.
/// Text editing itself happens in <see cref="SlideTextEditor"/>; its typing pauses arrive in <see cref="SetText"/>.
/// The canvas shows the slide resolved with no Service, so Variables show as markup (VAR-003). C2.4c adds the slide
/// list operations, labels, Skipped marks, the slide Template and the Details fields, each one undo step. A Show may
/// have no slides: the canvas is then empty and the text and box commands do nothing. Use on the UI thread.
/// </summary>
public sealed class ShowEditorViewModel : ObservableObject
{
    public const int UndoSteps = 100;
    public const double MinLineSpacing = 0.8;
    public const double MaxLineSpacing = 2.0;

    /// <summary>Where a new Text Box goes: centered, 60% × 20% of the canvas (decision 7).</summary>
    public static readonly RectRelative NewBoxGeometry = new(0.2, 0.4, 0.6, 0.2);

    /// <summary>Why the Skip check boxes are disabled (SVC-025).</summary>
    public const string SkipReason = "Audio cues need every slide";

    public const string EmptyTitleReason = "A Show needs a title. Type one on the Details tab.";

    /// <summary>Stands in for the current slide while the Show has none.</summary>
    private static readonly Slide NoSlide = new();

    private readonly IShowEditTarget target;
    private readonly LoadedLibrary library;
    private readonly IEditorPrompts prompts;
    private readonly Func<RenderModel, Task<ImageSource?>>? thumbnails;
    private readonly Func<string, MediaImport>? importImage;
    private readonly ScriptureEditing? scripture;
    private readonly Func<IReadOnlyList<string>> tagsInUse;
    private readonly UndoHistory<Show, EditorCaret> history = new(UndoSteps, VersionedFile.Serialize);
    private readonly Dictionary<Slide, SlideInfo> infos = new(ReferenceEqualityComparer.Instance);
    private IReadOnlyList<EditorSlideRow> slides = [];
    private int slideIndex;
    private Id<SlideTextBox>? selectedBoxId;
    private int? selectedPicture;
    private bool selectedWhole;
    private (int Start, int End) caret;
    private string? draftNotice;
    private string? elsewhereNotice;
    private IReadOnlyList<EditorChoice<Id<Template>?>> defaultTemplateChoices = [];
    private IReadOnlyList<EditorChoice<Id<Template>?>> slideTemplateChoices = [];
    private IReadOnlyList<EditorChoice<Id<Category>>> categoryChoices = [];
    private IReadOnlyList<ActionOwnerRow> actionOwners = [];
    private Id<Slide>? actionOwner;
    private ActionListViewModel? actions;
    private Id<Slide>? actionsShown;
    private string tagText = "";
    private IReadOnlyList<string> tagSuggestions = [];
    private string? selectedSuggestion;
    private readonly SlidePaneSetting? slidePane;
    private bool isSlidePaneOpen;

    public ShowEditorViewModel(
        ShowEditSession session,
        LoadedLibrary library,
        IEditorPrompts prompts,
        Func<RenderModel, Task<ImageSource?>>? thumbnails = null,
        Func<string, MediaImport>? importImage = null,
        EditorAudioTools? audio = null)
        : this(new CatalogShowTarget(session), library, prompts, thumbnails, importImage: importImage, audio: audio)
    {
    }

    /// <param name="slideIndex">The slide to open at (C2.5 decision 10).</param>
    /// <param name="importImage">Copies a chosen background image into the Library (LIB-003); null turns Choose image… off.</param>
    /// <param name="audio">The Audio tab's player, file lengths and import (C4.2); null turns playback and Choose file… off.</param>
    /// <param name="scripture">The Library's Bibles for Insert Scripture (C7.3 decision 5); null turns it off.</param>
    /// <param name="tagsInUse">The Catalog's tags, for suggestions and spelling (CAT-008, C10.2 decision 8); null means none.</param>
    /// <param name="slidePane">Where the Slide pane's open state is kept on this computer (C11.3 decision 9); null: open, not kept.</param>
    public ShowEditorViewModel(
        IShowEditTarget target,
        LoadedLibrary library,
        IEditorPrompts prompts,
        Func<RenderModel, Task<ImageSource?>>? thumbnails = null,
        int slideIndex = 0,
        Func<string, MediaImport>? importImage = null,
        EditorAudioTools? audio = null,
        ScriptureEditing? scripture = null,
        Func<IReadOnlyList<string>>? tagsInUse = null,
        SlidePaneSetting? slidePane = null)
    {
        this.slidePane = slidePane;
        isSlidePaneOpen = slidePane?.IsOpen ?? true;
        this.scripture = scripture;
        this.tagsInUse = tagsInUse ?? (() => []);
        this.target = target;
        this.library = library;
        this.prompts = prompts;
        this.thumbnails = thumbnails;
        this.importImage = importImage;
        ClearSlideBackgroundCommand = new RelayCommand(() => SetSlideBackground(null), () => HasSlideBackground);

        draftNotice = target.OfferDraft(prompts);
        Audio = new AudioTabViewModel(() => Show, ChangeDetails, prompts, audio);
        StartOver(slideIndex);
    }

    /// <summary>The editor must show the selected box afresh (undo, redo, another box or slide, a box change) with this caret.</summary>
    public event Action<EditorCaret>? EditorReload;

    public Show Show => target.Show;

    public Id<Show> ShowId => Show.Id;

    public IShowEditTarget Target => target;

    /// <summary>The Audio tab (C4.2). Its changes are undo steps here; <see cref="Refresh"/> refreshes it.</summary>
    public AudioTabViewModel Audio { get; }

    public bool IsDirty => target.IsDirty;

    /// <summary>"Show Editor: Amazing Grace" (or "Show Editor: Welcome (Sunday Service, 6 Dec)" for a Service copy) with a dot while there are unsaved changes (C5.2f decision 3).</summary>
    public string Title => $"Show Editor: {target.Title}";

    /// <summary>A Service copy's Save saves the whole Service, and says so (C2.5 decision 12).</summary>
    public string SaveToolTip => target.SaveToolTip;

    public IReadOnlyList<EditorSlideRow> Slides
    {
        get => slides;
        private set => SetProperty(ref slides, value);
    }

    /// <summary>The slide being edited. Choosing one selects its first Text Box.</summary>
    public int SlideIndex
    {
        get => slideIndex;
        set
        {
            if (value < 0) return; // the list passes -1 while its rows are replaced
            var index = Math.Clamp(value, 0, Math.Max(0, Show.Slides.Length - 1));
            if (index == slideIndex) return;
            slideIndex = index;
            selectedBoxId = CurrentSlide.TextBoxes.FirstOrDefault()?.Id;
            selectedPicture = null;
            selectedWhole = false;
            caret = (0, 0);
            history.Record(Show, Caret); // so undoing the next change comes back here
            Refresh(reloadEditor: true);
        }
    }

    /// <summary>The slide being edited; an empty stand-in while the Show has no slides.</summary>
    public Slide CurrentSlide => HasSlides ? Show.Slides[slideIndex] : NoSlide;

    /// <summary>False for a Show with no slides: the canvas says "No slides" and the text toolbar is disabled.</summary>
    public bool HasSlides => !Show.Slides.IsEmpty;

    /// <summary>The current slide's Text Boxes (not the generated copyright box).</summary>
    public IReadOnlyList<EditorBox> Boxes { get; private set; } = [];

    public EditorBox? SelectedBox => Boxes.FirstOrDefault(b => b.Id == selectedBoxId);

    /// <summary>The Template defaults of the selected box (its Template Box, or the first content box, TPL-027).</summary>
    public TextDefaults SelectedDefaults { get; private set; } = new();

    /// <summary>The selected box as stored on the slide.</summary>
    public SlideTextBox? SelectedTextBox => CurrentSlide.TextBoxes.FirstOrDefault(b => b.Id == selectedBoxId);

    /// <summary>The current slide for the canvas, with the selected box's text left out: the editor draws that one (decision 3).</summary>
    public RenderModel CanvasModel { get; private set; } = null!;

    /// <summary>The canvas aspect, for sizing the canvas.</summary>
    public CanvasAspect Aspect => library.Settings.Canvas;

    /// <summary>
    /// SLD-027, C11.3 decision 2: the Insert menu's entries are enabled only with the cursor in a Text Box (not with no
    /// box or a picture selected).
    /// </summary>
    public bool CanInsert => SelectedTextBox is not null && !selectedWhole;

    /// <summary>
    /// C11.3 decision 13: the selected Text Box is selected as a whole (a click on its frame), not with the cursor in
    /// its text. The toolbar then formats all its text and Delete deletes the box.
    /// </summary>
    public bool IsBoxSelectedWhole => selectedWhole && SelectedTextBox is not null;

    /// <summary>TMR-009: Insert ▸ Timer is offered only in an empty box.</summary>
    public bool CanInsertTimer => SelectedTextBox is { } box && TokenRules.TimerMayBeInserted(box.Content);

    public bool CanUndo => history.CanUndo;

    public bool CanRedo => history.CanRedo;

    /// <summary>Draft restored, file changed elsewhere.</summary>
    public IReadOnlyList<string> Notices => [.. new[] { draftNotice, elsewhereNotice }.OfType<string>()];

    /// <summary>The notice line under the tab row shows only while there is a notice (C11.3 decision 3).</summary>
    public bool HasNotices => draftNotice is not null || elsewhereNotice is not null;

    /// <summary>
    /// The Slide pane (Slide title, Template, Background) on the right of the Slides tab (C11.3 decision 9, LIB-008).
    /// Toggling it is kept on this computer for the next Show Editor; it isn't a change to the Show.
    /// </summary>
    public bool IsSlidePaneOpen
    {
        get => isSlidePaneOpen;
        set
        {
            if (!SetProperty(ref isSlidePaneOpen, value)) return;
            slidePane?.Remember(value);
        }
    }

    /// <summary>The Align drop-down (C11.3 decision 8, SLD-023): "Template (…)" first, the box's value checked.</summary>
    public BoxSettingChoices<HorizontalAlign> HAlignChoices => BoxSettingChoices.HAlign(SelectedTextBox?.HAlign, SelectedDefaults.HAlign);

    public BoxSettingChoices<VerticalAlign> VAlignChoices => BoxSettingChoices.VAlign(SelectedTextBox?.VAlign, SelectedDefaults.VAlign);

    public BoxSettingChoices<double> SpacingChoices => BoxSettingChoices.LineSpacing(SelectedTextBox?.LineSpacing, SelectedDefaults.LineSpacing);

    private EditorCaret Caret => new(slideIndex, selectedBoxId, caret.Start, caret.End, selectedPicture);

    // ---- Selection ----

    /// <summary>
    /// Selects a Text Box on the current slide (null: none, the canvas then shows all text). With
    /// <paramref name="allText"/> (a click on its outline) all its text is selected, so the toolbar formats every run.
    /// </summary>
    public void SelectBox(Id<SlideTextBox>? id, bool allText = false)
    {
        if (id is not null && CurrentSlide.TextBoxes.All(b => b.Id != id)) return;
        if (id == selectedBoxId && !allText && selectedPicture is null && !selectedWhole) return;
        selectedBoxId = id;
        selectedPicture = null;
        selectedWhole = allText && id is not null;
        caret = (0, allText && SelectedTextBox is { } box ? RichTextEdit.Length(box.Content) : 0);
        Refresh(reloadEditor: true);
    }

    /// <summary>A click inside the box selected as a whole: the cursor goes in its text (C11.3 decision 13).</summary>
    public void EnterText()
    {
        if (!selectedWhole) return;
        selectedWhole = false;
        OnPropertyChanged(nameof(IsBoxSelectedWhole));
        OnPropertyChanged(nameof(CanInsert));
    }

    /// <summary>
    /// The Delete key outside a text field (C11.3 decision 12): deletes the box selected as a whole or the selected
    /// picture. False when the cursor is in a Text Box's text, where Delete deletes text.
    /// </summary>
    public bool PressDelete()
    {
        if (!IsBoxSelectedWhole && !IsPictureSelected) return false;
        DeleteBox();
        return true;
    }

    // ---- Text (from the editor) ----

    /// <summary>A typing pause or a command in the editor: the selected box's text and the caret (one undo step, decision 13).</summary>
    public void SetText(RichText text, int start, int end)
    {
        caret = (start, end);
        if (SelectedTextBox is not { } box) return;
        if (RichTextJson.Serialize(box.Content) == RichTextJson.Serialize(text))
        {
            history.Record(Show, Caret); // the caret only
            return;
        }
        ChangeBox(box with { Content = text }, reloadEditor: false);
    }

    /// <summary>A token for the Insert menu, asking for a name where needed. Null when cancelled or not allowed.</summary>
    public Token? MakeToken(TokenChoice choice)
    {
        switch (choice)
        {
            case TokenChoice.Variable:
                return AskName("Variable") is { } variable ? new VariableToken { Name = variable } : null;
            case TokenChoice.Timer:
                return CanInsertTimer && AskName("Timer") is { } timer ? new TimerToken { Name = timer } : null;
            case TokenChoice.ChurchLicense:
                return new ChurchLicenseToken();
            default:
                return new ShowMetadataToken
                {
                    Field = choice switch
                    {
                        TokenChoice.ShowTitle => ShowMetadataField.Title,
                        TokenChoice.Authors => ShowMetadataField.Authors,
                        TokenChoice.Copyright => ShowMetadataField.Copyright,
                        _ => ShowMetadataField.Ccli,
                    },
                };
        }
    }

    /// <summary>
    /// The Insert ▸ Variable list (C3.2 decision 10): the Library list's names and those used on slides (this Show's
    /// draft included), alphabetical, one per name ignoring case. New Variable… is <see cref="TokenChoice.Variable"/>.
    /// </summary>
    public IReadOnlyList<string> InsertVariableNames =>
        ServiceVariables.InsertNames(library.Settings, library.Shows.Where(s => s.Id != Show.Id).Append(Show), library.Services);

    /// <summary>The Insert ▸ Timer list (C5.1c decision 6): the Library's Timers A–Z. Other name… is <see cref="TokenChoice.Timer"/>.</summary>
    public IReadOnlyList<string> InsertTimerNames =>
        [.. library.Settings.Timers.Select(t => t.Name).Order(StringComparer.CurrentCultureIgnoreCase)];

    /// <summary>A Timer from the Insert ▸ Timer list; null where a Timer can't go (TMR-009).</summary>
    public Token? MakeTimerToken(string name) => CanInsertTimer ? new TimerToken { Name = name } : null;

    private string? AskName(string what)
    {
        var name = prompts.AskName(what)?.Trim();
        if (string.IsNullOrEmpty(name)) return null;
        if (VariableNames.IsValid(name)) return name;
        prompts.ShowError($"\"{name}\" can't be a {what} name: use letters, digits and _ only, with no spaces.");
        return null;
    }

    // ---- Text Box commands (decisions 7, 8) ----

    /// <summary>SLD-020: a detached box named after the Template's first content box, centered at 60% × 20%.</summary>
    public void AddTextBox()
    {
        if (!HasSlides) return;
        var box = new SlideTextBox
        {
            Id = Id<SlideTextBox>.New(),
            TemplateBoxName = TemplateBoxes.FirstContent(CurrentTemplate())?.Name,
            Geometry = NewBoxGeometry,
        };
        selectedBoxId = box.Id;
        selectedPicture = null;
        selectedWhole = false;
        caret = (0, 0);
        ChangeSlide(CurrentSlide with { TextBoxes = CurrentSlide.TextBoxes.Add(box) });
    }

    /// <summary>Delete box: the selected Picture Box, else the selected Text Box.</summary>
    public void DeleteBox()
    {
        if (selectedPicture is { } index)
        {
            selectedPicture = null;
            ChangePictures(PictureBoxEditing.Remove(CurrentSlide.PictureBoxes, index));
        }
        else
        {
            DeleteTextBox();
        }
    }

    public void DeleteTextBox()
    {
        if (SelectedTextBox is not { } box) return;
        var remaining = CurrentSlide.TextBoxes.Remove(box);
        selectedBoxId = remaining.FirstOrDefault()?.Id;
        selectedWhole = false;
        caret = (0, 0);
        ChangeSlide(CurrentSlide with { TextBoxes = remaining });
    }

    /// <summary>TPL-023: the box keeps where it is now and can then be moved.</summary>
    public void Detach()
    {
        if (SelectedTextBox is { IsDetached: false } box) ChangeBox(TextBoxBinding.Detach(box, CurrentTemplate()));
    }

    /// <summary>TPL-023: the box's own geometry is dropped and it takes the Template Box's again.</summary>
    public void Reattach()
    {
        if (SelectedTextBox is { IsDetached: true } box) ChangeBox(TextBoxBinding.Reattach(box, CurrentTemplate()));
    }

    /// <summary>
    /// Moves or resizes the selected box (canvas fractions), kept inside the canvas. A box that follows the Template
    /// (TPL-021) asks first (C11.3 decision 15): Detach detaches and moves it as one change; Cancel changes nothing (false).
    /// </summary>
    public bool MoveBox(RectRelative geometry)
    {
        if (SelectedTextBox is not { } box) return false;
        if (!box.IsDetached)
        {
            if (!prompts.AskDetachOnMove()) return false;
            box = TextBoxBinding.Detach(box, CurrentTemplate());
        }
        ChangeBox(box with { Geometry = TemplateEditing.Clamp(geometry) });
        return true;
    }

    /// <summary>SLD-023: null is the Template default.</summary>
    public void SetHAlign(HorizontalAlign? align)
    {
        if (SelectedTextBox is { } box) ChangeBox(box with { HAlign = align });
    }

    public void SetVAlign(VerticalAlign? align)
    {
        if (SelectedTextBox is { } box) ChangeBox(box with { VAlign = align });
    }

    /// <summary>Line spacing 0.8-2.0, or null for the Template default.</summary>
    public void SetLineSpacing(double? spacing)
    {
        if (SelectedTextBox is { } box)
            ChangeBox(box with { LineSpacing = spacing is { } s ? Math.Round(Math.Clamp(s, MinLineSpacing, MaxLineSpacing), 2) : null });
    }

    // ---- Picture Boxes (C3.1M decisions 8, 9; SLD-030, SLD-032) ----

    /// <summary>The current slide's own Picture Boxes; its Template's are drawn but can't be selected (TPL-021).</summary>
    public IReadOnlyList<EditorPicture> Pictures { get; private set; } = [];

    public EditorPicture? SelectedPicture => selectedPicture is { } i && i < Pictures.Count ? Pictures[i] : null;

    public bool IsPictureSelected => SelectedPicture is not null;

    public bool CanAddPicture => HasSlides && importImage is not null;

    /// <summary>
    /// Add picture…: the chosen image is copied into the Library at once (LIB-003) and placed centered as a Fit box
    /// shaped like the image, its longer side <see cref="PictureBoxEditing.NewSize"/> of the canvas, then selected.
    /// </summary>
    public void AddPicture()
    {
        if (!CanAddPicture || prompts.ChoosePicture() is not { } file) return;
        var import = importImage!(file);
        if (import.Path is not { } path)
        {
            prompts.ShowError(import.Error ?? "The image can't be copied into the Library.");
            return;
        }
        var (width, height) = ImageHeader.SizeOf(file);
        var box = new SlidePictureBox { MediaPath = path, Fit = BackgroundFit.Fit, Geometry = PictureBoxEditing.NewGeometry(width, height, Placement.Ratio(Aspect)) };
        selectedBoxId = null;
        caret = (0, 0);
        selectedPicture = CurrentSlide.PictureBoxes.Length;
        ChangePictures(PictureBoxEditing.Add(CurrentSlide.PictureBoxes, box));
    }

    /// <summary>Selects one of the slide's own pictures (no Text Box is then selected), or none.</summary>
    public void SelectPicture(int? index)
    {
        if (index is { } i && (i < 0 || i >= CurrentSlide.PictureBoxes.Length)) return;
        if (index == selectedPicture) return;
        selectedPicture = index;
        selectedWhole = false;
        if (index is not null) selectedBoxId = null;
        caret = (0, 0);
        Refresh(reloadEditor: true);
    }

    /// <summary>Moves or resizes the selected picture, kept inside the canvas with a 2% minimum.</summary>
    public void MovePicture(RectRelative geometry)
    {
        if (selectedPicture is { } index) ChangePictures(PictureBoxEditing.Move(CurrentSlide.PictureBoxes, index, geometry));
    }

    /// <summary>Fit, Fill or Stretch of the selected picture.</summary>
    public BackgroundFit PictureFit
    {
        get => selectedPicture is { } i && i < CurrentSlide.PictureBoxes.Length ? CurrentSlide.PictureBoxes[i].Fit : BackgroundFit.Fit;
        set
        {
            if (selectedPicture is { } index && value != PictureFit) ChangePictures(PictureBoxEditing.SetFit(CurrentSlide.PictureBoxes, index, value));
        }
    }

    private void ChangePictures(ImmutableArray<SlidePictureBox> pictures) => ChangeSlide(CurrentSlide with { PictureBoxes = pictures });

    // ---- Slide list (C2.4 decision 12, SHOW-001, SHOW-002) ----

    /// <summary>TPL-026: a blank slide after the current one (or the first of an empty Show), boxes bound to its Template.</summary>
    public void AddSlide()
    {
        var index = HasSlides ? slideIndex : -1;
        var template = TemplateResolver.Resolve(NoSlide, Show, library.TemplateSet).Template;
        ChangeShow(ShowSlides.AddAfter(Show, index, template), index + 1);
    }

    /// <summary>A copy after the current slide, with new Ids and no Cues (decision 13).</summary>
    public void DuplicateSlide()
    {
        if (HasSlides) ChangeShow(ShowSlides.Duplicate(Show, slideIndex), slideIndex + 1);
    }

    /// <summary>Insert Scripture… is offered (C7.3 decision 5).</summary>
    public bool CanInsertScripture => scripture is not null;

    /// <summary>
    /// SCR-022: the dialog's slides after the current one (or first in an empty Show) as one undo step, the first of them
    /// selected. Cancel changes nothing.
    /// </summary>
    public void InsertScripture()
    {
        if (scripture is null) return;
        var dialog = new InsertScriptureViewModel(Show, library, scripture);
        if (!prompts.AskInsertScripture(dialog) || dialog.Slides.IsEmpty) return;
        var index = HasSlides ? slideIndex : -1;
        ChangeShow(ShowSlides.InsertAfter(Show, index, dialog.Slides), index + 1);
    }

    /// <summary>Removes the current slide and its Cues (decision 13). The last slide may go too.</summary>
    public void DeleteSlide()
    {
        if (HasSlides) ChangeShow(ShowSlides.Delete(Show, slideIndex), Math.Min(slideIndex, Show.Slides.Length - 2));
    }

    public void MoveSlideUp() => MoveSlide(slideIndex, slideIndex - 1);

    public void MoveSlideDown() => MoveSlide(slideIndex, slideIndex + 1);

    /// <summary>
    /// Drag and drop: the slide at <paramref name="from"/> dropped into <paramref name="gap"/> (0 above the first
    /// slide, the slide count below the last), through the same move as the buttons.
    /// </summary>
    public void DropSlide(int from, int gap) => MoveSlide(from, gap > from ? gap - 1 : gap);

    private void MoveSlide(int from, int to)
    {
        if (from < 0 || from >= Show.Slides.Length || to < 0 || to >= Show.Slides.Length || to == from) return;
        ChangeShow(ShowSlides.Move(Show, from, to), to);
    }

    /// <summary>The current slide's label (SHOW-002), never projected.</summary>
    public string SlideLabel
    {
        get => CurrentSlide.Label;
        set
        {
            if (HasSlides && value != CurrentSlide.Label) ChangeShow(ShowSlides.SetLabel(Show, slideIndex, value), slideIndex);
        }
    }

    /// <summary>The Skip menu entry and "Skipped" dimming show: not in a Service item's copy editor (SVC-027).</summary>
    public bool ShowsSkipMarks => target.HasSkipMarks;

    /// <summary>SHOW-008, SVC-025: Skipped marks are refused for a Show whose audio has Cues.</summary>
    public bool CanSkip => SkipRules.CanSkip(Show);

    /// <summary>The reason on the disabled check boxes, or null.</summary>
    public string? SkipToolTip => CanSkip ? null : SkipReason;

    /// <summary>The Skip check box of a row: the catalog default for new Service items (SHOW-008, SVC-027).</summary>
    public void SetSkipped(int index, bool skipped)
    {
        if (!ShowsSkipMarks || index < 0 || index >= Show.Slides.Length) return;
        ChangeDetails(SkipRules.SetSkippedByDefault(Show, Show.Slides[index].Id, skipped).Value);
    }

    /// <summary>The slide Template drop-down: "Show default (…)" first, then every Template by name (decision 15); a deleted one is kept last (TPL-014).</summary>
    public IReadOnlyList<EditorChoice<Id<Template>?>> SlideTemplateChoices => slideTemplateChoices;

    /// <summary>TPL-010: the current slide's override. Boxes stay bound by name; any the Template lacks are flagged (TPL-027).</summary>
    public EditorChoice<Id<Template>?> SelectedSlideTemplate
    {
        get => Pick(slideTemplateChoices, CurrentSlide.TemplateOverrideId);
        set
        {
            if (HasSlides && value is not null && value.Value != CurrentSlide.TemplateOverrideId)
                ChangeShow(ShowSlides.SetTemplateOverride(Show, slideIndex, value.Value), slideIndex);
        }
    }

    // ---- Slide background (C3.1 decision 13, SLD-006) ----

    /// <summary>The current slide has its own background; otherwise its Template's is used.</summary>
    public bool HasSlideBackground => CurrentSlide.BackgroundOverride is not null;

    public bool SlideBackgroundIsImage => CurrentSlide.BackgroundOverride?.Kind == MediaKind.Image;

    public bool CanChooseSlideImage => HasSlides && importImage is not null;

    /// <summary>"Template (Hymns)", "Color #0B2545" or "Image rays.jpg".</summary>
    public string SlideBackgroundDescription => CurrentSlide.BackgroundOverride switch
    {
        null => $"Template ({CurrentTemplate().Name})",
        { Kind: MediaKind.Image } b => "Image " + Path.GetFileName(b.MediaPath?.Value ?? "(none)"),
        { } b => "Color " + (b.ColorHex ?? "#000000"),
    };

    /// <summary>The override's color, or null when it isn't a color (the picker then shows none).</summary>
    public string? SlideBackgroundColor => CurrentSlide.BackgroundOverride is { Kind: MediaKind.SolidColor } b ? b.ColorHex ?? "#000000" : null;

    /// <summary>Fit, Fill or Stretch of an image override.</summary>
    public BackgroundFit SlideBackgroundFit
    {
        get => CurrentSlide.BackgroundOverride?.Fit ?? BackgroundFit.Fill;
        set
        {
            if (CurrentSlide.BackgroundOverride is { Kind: MediaKind.Image } b) SetSlideBackground(b with { Fit = value });
        }
    }

    /// <summary>Template: the slide uses its Template's background again.</summary>
    public IRelayCommand ClearSlideBackgroundCommand { get; }

    public void SetSlideBackgroundColor(string hex)
    {
        if (ColorPicker.Normalize(hex) is { } color)
            SetSlideBackground(new Background { Kind = MediaKind.SolidColor, ColorHex = color, Fit = SlideBackgroundFit });
    }

    /// <summary>The chosen file is copied into the Library at once, so the slide only ever holds a Library path (LIB-003).</summary>
    public void ChooseSlideBackgroundImage()
    {
        if (!CanChooseSlideImage || prompts.ChooseImage() is not { } file) return;
        var import = importImage!(file);
        if (import.Path is not { } path)
        {
            prompts.ShowError(import.Error ?? "The image can't be copied into the Library.");
            return;
        }
        SetSlideBackground(new Background { Kind = MediaKind.Image, MediaPath = path, Fit = SlideBackgroundFit });
    }

    private void SetSlideBackground(Background? background)
    {
        if (HasSlides && background != CurrentSlide.BackgroundOverride)
            ChangeShow(ShowSlides.SetBackgroundOverride(Show, slideIndex, background), slideIndex);
    }

    // ---- Details (decision 14, SHOW-003..005) ----

    /// <summary>Required, but an empty title only stops Save (SHOW-003).</summary>
    public string ShowTitle
    {
        get => Show.Title;
        set => ChangeDetails(Show with { Title = value });
    }

    /// <summary>Changing Kind changes nothing else (decision 14).</summary>
    public ShowKind Kind
    {
        get => Show.Kind;
        set => ChangeDetails(Show with { Kind = value });
    }

    public string Authors
    {
        get => Show.Metadata?.Authors ?? "";
        set => ChangeMetadata(m => m with { Authors = Blank(value) });
    }

    public string Copyright
    {
        get => Show.Metadata?.Copyright ?? "";
        set => ChangeMetadata(m => m with { Copyright = Blank(value) });
    }

    public string CcliNumber
    {
        get => Show.Metadata?.CcliSongNumber ?? "";
        set => ChangeMetadata(m => m with { CcliSongNumber = Blank(value) });
    }

    public bool IsPublicDomain
    {
        get => Show.Metadata?.IsPublicDomain ?? false;
        set => ChangeMetadata(m => m with { IsPublicDomain = value });
    }

    /// <summary>SHOW-004: None, First slide or Last slide.</summary>
    public CopyrightPlacement CopyrightPlacement
    {
        get => Show.CopyrightPlacement;
        set => ChangeDetails(Show with { CopyrightPlacement = value });
    }

    /// <summary>The Categories by name.</summary>
    public IReadOnlyList<EditorChoice<Id<Category>>> CategoryChoices => categoryChoices;

    /// <summary>Null when the Show's Category was deleted (decision 10): the drop-down then asks for one.</summary>
    public EditorChoice<Id<Category>>? SelectedCategory
    {
        get => categoryChoices.FirstOrDefault(c => c.Value == Show.CategoryId);
        set
        {
            if (value is not null) ChangeDetails(Show with { CategoryId = value.Value });
        }
    }

    public bool CategoryMissing => SelectedCategory is null;

    /// <summary>"Category's default (…)" first, then every Template by name (SHOW-005); a deleted one is kept last (TPL-014).</summary>
    public IReadOnlyList<EditorChoice<Id<Template>?>> DefaultTemplateChoices => defaultTemplateChoices;

    public EditorChoice<Id<Template>?> SelectedDefaultTemplate
    {
        get => Pick(defaultTemplateChoices, Show.DefaultTemplateId);
        set
        {
            if (value is not null) ChangeDetails(Show with { DefaultTemplateId = value.Value });
        }
    }

    // ---- Tags (CAT-008, C10.2 decision 10) ----

    /// <summary>The Show's tags, sorted.</summary>
    public IReadOnlyList<string> Tags => Show.Tags;

    /// <summary>The tag box. A comma adds what comes before it (several tags at once), keeping the rest typed.</summary>
    public string TagText
    {
        get => tagText;
        set
        {
            value ??= "";
            var comma = value.LastIndexOf(',');
            if (comma >= 0)
            {
                AddTypedTags(value[..comma]);
                value = value[(comma + 1)..];
            }
            if (!SetProperty(ref tagText, value)) return;
            TagSuggestions = Suggest(value);
        }
    }

    /// <summary>
    /// Tags in use that start with, then contain, the typed text (ignoring case and accents) and aren't on the Show;
    /// empty while nothing is typed.
    /// </summary>
    public IReadOnlyList<string> TagSuggestions
    {
        get => tagSuggestions;
        private set
        {
            if (!SetProperty(ref tagSuggestions, value)) return;
            SelectedSuggestion = null;
            OnPropertyChanged(nameof(HasTagSuggestions));
        }
    }

    public bool HasTagSuggestions => tagSuggestions.Count > 0;

    /// <summary>The suggestion Enter adds instead of the typed text; null for the typed text.</summary>
    public string? SelectedSuggestion
    {
        get => selectedSuggestion;
        set => SetProperty(ref selectedSuggestion, value is not null && tagSuggestions.Contains(value) ? value : null);
    }

    /// <summary>Up and Down in the tag box: through the suggestions, Up from the first going back to the typed text.</summary>
    public void MoveSuggestion(int step)
    {
        if (tagSuggestions.Count == 0) return;
        var index = selectedSuggestion is null ? -1 : tagSuggestions.ToList().IndexOf(selectedSuggestion);
        index = Math.Min(index + step, tagSuggestions.Count - 1);
        SelectedSuggestion = index < 0 ? null : tagSuggestions[index];
    }

    /// <summary>
    /// Enter, or a suggestion clicked: adds that suggestion, else the selected one, else what was typed, as one undo
    /// step, and empties the box.
    /// </summary>
    public void AddTag(string? suggestion = null)
    {
        AddTypedTags(suggestion ?? selectedSuggestion ?? tagText);
        TagText = "";
    }

    /// <summary>The chip's ×: one undo step.</summary>
    public void RemoveTag(string tag) => ChangeDetails(ShowTags.Remove(Show, tag));

    private void AddTypedTags(string typed) => ChangeDetails(ShowTags.Add(Show, typed, tagsInUse()));

    private IReadOnlyList<string> Suggest(string typed)
    {
        var text = ShowTags.Tidy(typed);
        if (text.Length == 0) return [];
        var compare = CultureInfo.InvariantCulture.CompareInfo;
        const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        return [.. tagsInUse()
            .Where(t => !Show.Tags.Contains(t, ShowTags.Comparer) && compare.IndexOf(t, text, options) >= 0)
            .OrderBy(t => compare.IsPrefix(t, text, options) ? 0 : 1)];
    }

    /// <summary>A Details field: one undo step when it changed anything.</summary>
    private void ChangeDetails(Show show)
    {
        if (show != Show) ChangeShow(show, slideIndex);
    }

    private void ChangeMetadata(Func<SongMetadata, SongMetadata> change)
    {
        var before = Show.Metadata ?? new SongMetadata();
        var after = change(before);
        if (after != before) ChangeDetails(Show with { Metadata = after });
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>The choice for an Id; a deleted Template has its own "Missing Template" entry (TPL-014).</summary>
    private static EditorChoice<Id<Template>?> Pick(IReadOnlyList<EditorChoice<Id<Template>?>> choices, Id<Template>? id) =>
        choices.FirstOrDefault(c => c.Value == id) ?? choices[0];

    // ---- Actions (C5.2 decisions 10-12) ----

    /// <summary>The Actions tab's left list: the Show, then each slide by number and title with its mark.</summary>
    public IReadOnlyList<ActionOwnerRow> ActionOwners
    {
        get => actionOwners;
        private set => SetProperty(ref actionOwners, value);
    }

    /// <summary>0 for the Show, n for slide n; follows the slide through moves. Separate from the slide being edited.</summary>
    public int ActionOwnerIndex
    {
        get => actionOwner is { } id ? Show.Slides.ToList().FindIndex(s => s.Id == id) + 1 : 0;
        set
        {
            if (value < 0 || value > Show.Slides.Length || value == ActionOwnerIndex) return; // the list passes -1 while its rows are replaced
            actionOwner = value == 0 ? null : Show.Slides[value - 1].Id;
            RefreshActions();
        }
    }

    /// <summary>The selected owner's Actions; each change is one undo step.</summary>
    public ActionListViewModel Actions => actions!;

    /// <summary>
    /// Auto-advance… on a slide: asks the wait (its current one, else 8 s), then adds Slide displayed, wait, Next slide
    /// or changes the wait of the one it has (decision 12). One undo step.
    /// </summary>
    public void AutoAdvance(int index)
    {
        if (index < 0 || index >= Show.Slides.Length) return;
        var slide = Show.Slides[index];
        var seconds = ActionEditing.AutoAdvanceSeconds(slide) ?? ActionEditing.DefaultAutoAdvanceSeconds;
        if (prompts.AskAutoAdvance(ActionEditing.FormatDelay(TimeSpan.FromSeconds(seconds))) is not { } text) return;
        if (ActionEditing.ParseDelay(text) is not { } delay || delay <= TimeSpan.Zero)
        {
            prompts.ShowError(ActionEditing.BadAutoAdvanceReason);
            return;
        }
        ChangeSlideAt(index, ActionEditing.AutoAdvance(slide, delay.TotalSeconds));
    }

    /// <summary>No auto-advance: removes the slide's auto-advance, keeping its other Actions. One undo step.</summary>
    public void RemoveAutoAdvance(int index)
    {
        if (index >= 0 && index < Show.Slides.Length) ChangeSlideAt(index, ActionEditing.RemoveAutoAdvance(Show.Slides[index]));
    }

    // ---- Slide title colors (C10.2 decisions 5 and 7, SHOW-009) ----

    /// <summary>The disabled Title color menu's tool tip.</summary>
    public const string NoTitleColorReason = "Give the slide a title first";

    /// <summary>Title color is offered: the slide has a title.</summary>
    public bool CanSetTitleColor(int index) =>
        index >= 0 && index < Show.Slides.Length && !string.IsNullOrWhiteSpace(Show.Slides[index].Label);

    /// <summary>The slide's chosen palette name, checked in the menu; null for Automatic.</summary>
    public string? TitleColorOf(int index) =>
        index >= 0 && index < Show.Slides.Length ? SlideTitleColors.Find(Show.Slides[index].LabelColor)?.Name : null;

    /// <summary>Right-click ▸ Title color: <paramref name="name"/> (null for Automatic) on every slide with this title. One undo step.</summary>
    public void SetTitleColor(int index, string? name)
    {
        if (CanSetTitleColor(index)) ChangeDetails(SlideTitleColors.SetForTitle(Show, Show.Slides[index].Label, name));
    }

    private void ChangeSlideAt(int index, Slide slide)
    {
        if (!ReferenceEquals(slide, Show.Slides[index])) ChangeDetails(Show with { Slides = Show.Slides.SetItem(index, slide) });
    }

    private static string? MarkOf(Slide slide)
    {
        var parts = new[]
        {
            ActionEditing.AutoAdvanceSeconds(slide) is { } seconds ? $"⏵ {ActionEditing.FormatDelay(TimeSpan.FromSeconds(seconds))} s" : null,
            ActionEditing.HasOtherActions(slide) ? "⚡" : null,
        }.OfType<string>().ToList();
        return parts.Count == 0 ? null : string.Join(" ", parts);
    }

    /// <summary>The owner list and the selected owner's Actions; the list view-model is kept while the owner stays.</summary>
    private void RefreshActions()
    {
        var owners = new List<ActionOwnerRow> { new("Show", Show.Actions.IsEmpty ? null : "⚡") };
        owners.AddRange(Show.Slides.Select((s, n) => new ActionOwnerRow($"{n + 1}. {ServiceItemRow.SlideText(s, n)}", MarkOf(s))));
        if (!actionOwners.SequenceEqual(owners)) ActionOwners = owners;

        var index = ActionOwnerIndex; // a deleted slide falls back to the Show
        var slide = index > 0 ? Show.Slides[index - 1] : null;
        actionOwner = slide?.Id;
        var heading = slide is null ? "Show Actions" : $"Slide {index} \"{ServiceItemRow.SlideText(slide, index - 1)}\" Actions";

        if (actions is null || actionOwner != actionsShown)
        {
            actionsShown = actionOwner;
            actions = slide is { Id: var slideId }
                ? new ActionListViewModel(ActionLevel.Slide, heading, () => SlideActions(slideId), a => SetSlideActions(slideId, a), ActionTargetsOfShow)
                : new ActionListViewModel(ActionLevel.Show, heading, () => Show.Actions, a => ChangeDetails(Show with { Actions = a }), ActionTargetsOfShow);
            OnPropertyChanged(nameof(Actions));
        }
        else
        {
            actions.Heading = heading;
            actions.Refresh();
        }
        OnPropertyChanged(nameof(ActionOwnerIndex));
    }

    private ImmutableArray<TriggeredAction> SlideActions(Id<Slide> id) => Show.Slides.FirstOrDefault(s => s.Id == id)?.Actions ?? [];

    private void SetSlideActions(Id<Slide> id, ImmutableArray<TriggeredAction> changed)
    {
        var index = Show.Slides.ToList().FindIndex(s => s.Id == id);
        if (index >= 0) ChangeSlideAt(index, Show.Slides[index] with { Actions = changed });
    }

    private ActionTargets ActionTargetsOfShow() => new(false, ActionTargets.SlidesOf(Show), [], ActionTargets.TimersOf(library.Settings));

    // ---- Undo (D-2, SAFE-003) ----

    public void Undo() => Restore(history.Undo());

    public void Redo() => Restore(history.Redo());

    private void Restore(UndoSnapshot<Show, EditorCaret>? snapshot)
    {
        if (snapshot is null) return;
        ChangeDraft(snapshot.Value);
        Select(snapshot.Caret);
        Refresh(reloadEditor: true);
    }

    // ---- Drafts, Save and close (decision 14) ----

    /// <summary>Called every few seconds: autosaves when due (SAFE-002).</summary>
    public void Tick() => target.AutosaveIfDue();

    /// <summary>The window lost focus: autosave now (SAFE-002).</summary>
    public void Deactivated() => target.AutosaveNow();

    /// <summary>Saves through the overwrite check. True when the Show is saved (LIB-006).</summary>
    public bool Save()
    {
        if (string.IsNullOrWhiteSpace(Show.Title))
        {
            prompts.ShowError(EmptyTitleReason);
            return false;
        }
        var end = target.Save(prompts);
        switch (end)
        {
            case SaveEnd.Saved:
                elsewhereNotice = null;
                draftNotice = null;
                Refresh(reloadEditor: false);
                return true;

            case SaveEnd.Reloaded or SaveEnd.SavedAsCopy:
                elsewhereNotice = null;
                StartOver();
                return end == SaveEnd.SavedAsCopy;

            default:
                return false;
        }
    }

    /// <summary>True when the window may close: no changes, saved, or discarded (SAFE-001).</summary>
    public bool ConfirmClose() => target.ConfirmClose(prompts, Save);

    /// <summary>
    /// LIB-007: a change to what is edited from elsewhere is not loaded under the editor, only noted by the target.
    /// Template, Category and settings changes re-resolve the slides.
    /// </summary>
    public void OnLibraryChanged(LibraryChanges changes)
    {
        if (target.NoticeFor(changes) is { } notice)
            elsewhereNotice = notice;
        if (changes.Templates || changes.Categories || changes.Settings)
            infos.Clear();
        Refresh(reloadEditor: changes.Templates || changes.Categories);
    }

    // ---- Internals ----

    private void ChangeBox(SlideTextBox box, bool reloadEditor = true) =>
        ChangeSlide(CurrentSlide with { TextBoxes = CurrentSlide.TextBoxes.Replace(SelectedTextBox!, box) }, reloadEditor);

    private void ChangeSlide(Slide slide, bool reloadEditor = true)
    {
        if (!HasSlides) return;
        var show = Show with { Slides = Show.Slides.SetItem(slideIndex, slide) };
        ChangeDraft(show);
        history.Record(show, Caret);
        Refresh(reloadEditor);
    }

    /// <summary>A whole-Show change (slide list, label, Details) as one undo step, then shows slide <paramref name="index"/>.</summary>
    private void ChangeShow(Show show, int index)
    {
        var sameSlide = HasSlides && index == slideIndex && index < show.Slides.Length && show.Slides[index].Id == CurrentSlide.Id;
        ChangeDraft(show);
        if (!sameSlide) Select(new EditorCaret(index, FirstBox(index), 0, 0));
        history.Record(show, Caret);
        Refresh(reloadEditor: !sameSlide);
    }

    /// <summary>
    /// Puts the changed Show in the draft. Slides are resolved once and kept by reference; a change to the Show's own
    /// fields (Template, Category, copyright, title) or to which slide is first or last re-resolves them all.
    /// </summary>
    private void ChangeDraft(Show show)
    {
        var old = Show;
        if (show with { Slides = old.Slides } != old
            || !ReferenceEquals(show.Slides.FirstOrDefault(), old.Slides.FirstOrDefault())
            || !ReferenceEquals(show.Slides.LastOrDefault(), old.Slides.LastOrDefault()))
        {
            infos.Clear();
        }
        target.Change(show);
    }

    private Id<SlideTextBox>? FirstBox(int index) =>
        index >= 0 && index < Show.Slides.Length ? Show.Slides[index].TextBoxes.FirstOrDefault()?.Id : null;

    /// <summary>A fresh start: after opening, Reload or Save as copy. The history starts again (its Show Ids may differ).</summary>
    private void StartOver(int slide = 0)
    {
        infos.Clear();
        Slides = [.. Show.Slides.Select((_, n) => new EditorSlideRow(n + 1))];
        slide = Math.Clamp(slide, 0, Math.Max(0, Show.Slides.Length - 1));
        Select(new EditorCaret(slide, FirstBox(slide), 0, 0));
        history.Reset(Show, Caret);
        Refresh(reloadEditor: true);
    }

    private void Select(EditorCaret target)
    {
        slideIndex = Math.Clamp(target.SlideIndex, 0, Math.Max(0, Show.Slides.Length - 1));
        selectedBoxId = target.Box;
        selectedPicture = target.Picture;
        selectedWhole = false;
        caret = (target.Start, target.End);
    }

    private Template CurrentTemplate() => TemplateResolver.Resolve(CurrentSlide, Show, library.TemplateSet).Template;

    private void Refresh(bool reloadEditor)
    {
        if (Slides.Count != Show.Slides.Length)
            Slides = [.. Show.Slides.Select((_, n) => n < Slides.Count ? Slides[n] : new EditorSlideRow(n + 1))];

        var used = new HashSet<Slide>(ReferenceEqualityComparer.Instance);
        for (var i = 0; i < Show.Slides.Length; i++)
        {
            var slide = Show.Slides[i];
            used.Add(slide);
            var info = InfoFor(slide);
            var row = Slides[i];
            row.Label = slide.Label;
            row.TitleColor = SlideTitleColors.Of(slide)?.Hex;
            row.HasFlag = info.Boxes.Any(b => b.HasFlag);
            row.IsSkipped = ShowsSkipMarks && slide.SkippedByDefault;
            row.ActionMark = MarkOf(slide);
            row.HasAutoAdvance = ActionEditing.AutoAdvanceSeconds(slide) is not null;
            if (!ReferenceEquals(row.Model, info.Model)) LoadThumbnail(row, info.Model);
        }
        foreach (var stale in infos.Keys.Where(s => !used.Contains(s)).ToList())
            infos.Remove(stale);
        RefreshChoices();

        var current = InfoFor(CurrentSlide);
        Boxes = current.Boxes;
        if (selectedBoxId is { } id && Boxes.All(b => b.Id != id))
            selectedBoxId = Boxes.FirstOrDefault()?.Id;
        Pictures = [.. CurrentSlide.PictureBoxes.Select((p, i) => new EditorPicture(i, p.Geometry))];
        if (selectedPicture >= Pictures.Count) selectedPicture = null;
        SelectedDefaults = DefaultsFor(SelectedTextBox);
        CanvasModel = current.Model with
        {
            TextBoxes = [.. current.Model.TextBoxes.Select(b => b.SourceId is { } source && source == selectedBoxId ? b with { Paragraphs = [] } : b)],
        };

        foreach (var name in new[]
                 {
                     nameof(Show), nameof(ShowId), nameof(IsDirty), nameof(Title), nameof(SaveToolTip), nameof(SlideIndex), nameof(Boxes), nameof(SelectedBox),
                     nameof(SelectedTextBox), nameof(SelectedDefaults), nameof(HAlignChoices), nameof(VAlignChoices), nameof(SpacingChoices), nameof(CanvasModel), nameof(CanInsertTimer), nameof(CanInsert), nameof(IsBoxSelectedWhole),
                     nameof(CanUndo), nameof(CanRedo), nameof(Notices), nameof(HasNotices), nameof(Aspect), nameof(CurrentSlide),
                     nameof(HasSlides), nameof(SlideLabel),
                     nameof(Pictures), nameof(SelectedPicture), nameof(IsPictureSelected), nameof(CanAddPicture), nameof(PictureFit),
                     nameof(CanSkip), nameof(SkipToolTip), nameof(SelectedSlideTemplate), nameof(HasSlideBackground),
                     nameof(SlideBackgroundIsImage), nameof(CanChooseSlideImage), nameof(SlideBackgroundDescription),
                     nameof(SlideBackgroundColor), nameof(SlideBackgroundFit), nameof(ShowTitle), nameof(Kind), nameof(Authors),
                     nameof(Copyright), nameof(CcliNumber), nameof(IsPublicDomain), nameof(CopyrightPlacement), nameof(SelectedCategory),
                     nameof(CategoryMissing), nameof(SelectedDefaultTemplate), nameof(Tags),
                 })
        {
            OnPropertyChanged(name);
        }
        ClearSlideBackgroundCommand.NotifyCanExecuteChanged();
        Audio.Refresh();
        RefreshActions();
        if (reloadEditor) EditorReload?.Invoke(Caret);
    }

    /// <summary>Rebuilds the drop-down lists, raising a change only when one differs (a new list resets the drop-down).</summary>
    private void RefreshChoices()
    {
        var templates = library.TemplateSet.Templates.Values.OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        string NameOf(Show show) => TemplateResolver.Resolve(NoSlide, show, library.TemplateSet).Template.Name;
        string categoryDefault = NameOf(Show with { DefaultTemplateId = null }), showDefault = NameOf(Show);

        Update(ref defaultTemplateChoices, TemplateChoiceList.Build($"Category's default ({categoryDefault})", templates, Show.DefaultTemplateId, categoryDefault),
            nameof(DefaultTemplateChoices));
        Update(ref slideTemplateChoices, TemplateChoiceList.Build($"Show default ({showDefault})", templates, CurrentSlide.TemplateOverrideId, showDefault),
            nameof(SlideTemplateChoices));
        Update(ref categoryChoices, [.. library.Categories.Select(c => new EditorChoice<Id<Category>>(c.Id, c.Name))], nameof(CategoryChoices));
    }

    private void Update<T>(ref IReadOnlyList<T> field, IReadOnlyList<T> value, string name)
    {
        if (field.SequenceEqual(value)) return;
        field = value;
        OnPropertyChanged(name);
    }

    private TextDefaults DefaultsFor(SlideTextBox? box)
    {
        var template = CurrentTemplate();
        var templateBox = (box?.TemplateBoxName is { } name ? TemplateBoxes.Find(template, name) : null) ?? TemplateBoxes.FirstContent(template);
        return templateBox?.Defaults ?? new TextDefaults();
    }

    private SlideInfo InfoFor(Slide slide)
    {
        if (infos.TryGetValue(slide, out var info)) return info;

        var model = SlideResolver.Resolve(slide, new ResolutionContext
        {
            Templates = library.TemplateSet,
            Library = library.Settings,
            Show = Show,
            Position = SlidePosition.For(Show, slide, null),
        });
        var canvas = Placement.CanvasSize(new PixelSize(1920, 1080), library.Settings.Canvas);
        var notFound = model.Problems.OfType<TemplateBoxNotFound>().Select(p => p.TextBoxId).ToHashSet();
        var boxes = slide.TextBoxes
            .Select(box => (Source: box, Render: model.TextBoxes.FirstOrDefault(r => r.SourceId == box.Id)))
            .Where(pair => pair.Render is not null)
            .Select(pair => new EditorBox(
                pair.Source.Id,
                pair.Source.TemplateBoxName,
                pair.Render!.Geometry,
                pair.Source.IsDetached,
                TextLayout.Layout(pair.Render, canvas).Overflows, // SLD-028
                notFound.Contains(pair.Source.Id), // TPL-027
                !TokenRules.TimerIsAlone(pair.Source.Content))) // TMR-009
            .ToImmutableArray();
        info = new SlideInfo(model, boxes);
        infos[slide] = info;
        return info;
    }

    private async void LoadThumbnail(EditorSlideRow row, RenderModel model)
    {
        row.Model = model;
        if (thumbnails is null) return;
        try
        {
            var image = await thumbnails(model);
            if (ReferenceEquals(row.Model, model)) row.Thumbnail = image;
        }
        catch (Exception)
        {
            // A missing thumbnail is cosmetic; the provider logs its own failures.
        }
    }

    private sealed record SlideInfo(RenderModel Model, ImmutableArray<EditorBox> Boxes);
}
