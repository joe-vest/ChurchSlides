using System.Collections.Immutable;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using ChurchSlides.Engine;
using ChurchSlides.Rendering;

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

    void ShowError(string message);
}

/// <summary>Where the caret was: slide, Text Box and offsets in its text (C2.3 decision 13).</summary>
public sealed record EditorCaret(int SlideIndex, Id<SlideTextBox>? Box, int Start, int End);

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
    private bool hasFlag;
    private ImageSource? thumbnail;

    public int Number { get; } = number;

    public string Label
    {
        get => label;
        internal set => SetProperty(ref label, value);
    }

    /// <summary>A box on the slide overflows, is not in the Template, or has a Timer that isn't alone (decision 12).</summary>
    public bool HasFlag
    {
        get => hasFlag;
        internal set => SetProperty(ref hasFlag, value);
    }

    public ImageSource? Thumbnail
    {
        get => thumbnail;
        internal set => SetProperty(ref thumbnail, value);
    }

    internal RenderModel? Model { get; set; }
}

/// <summary>
/// The Show editor (C2.3c): the slide list, the selected slide and Text Box, the canvas picture, box commands, undo
/// and redo over whole-Show snapshots (D-2, SAFE-003), and the save and close flows through <see cref="IEditorPrompts"/>.
/// Text editing itself happens in <see cref="SlideTextEditor"/>; its typing pauses arrive in <see cref="SetText"/>.
/// The canvas shows the slide resolved with no Service, so Variables show as markup (VAR-003). Use on the UI thread.
/// </summary>
public sealed class ShowEditorViewModel : ObservableObject
{
    public const int UndoSteps = 100;
    public const double MinLineSpacing = 0.8;
    public const double MaxLineSpacing = 2.0;

    /// <summary>Where a new Text Box goes: centered, 60% × 20% of the canvas (decision 7).</summary>
    public static readonly RectRelative NewBoxGeometry = new(0.2, 0.4, 0.6, 0.2);

    private readonly ShowEditSession session;
    private readonly LoadedLibrary library;
    private readonly IEditorPrompts prompts;
    private readonly Func<RenderModel, Task<ImageSource?>>? thumbnails;
    private readonly UndoHistory<Show, EditorCaret> history = new(UndoSteps, VersionedFile.Serialize);
    private readonly Dictionary<Slide, SlideInfo> infos = new(ReferenceEqualityComparer.Instance);
    private IReadOnlyList<EditorSlideRow> slides = [];
    private int slideIndex;
    private Id<SlideTextBox>? selectedBoxId;
    private (int Start, int End) caret;
    private string? draftNotice;
    private string? elsewhereNotice;

    public ShowEditorViewModel(ShowEditSession session, LoadedLibrary library, IEditorPrompts prompts, Func<RenderModel, Task<ImageSource?>>? thumbnails = null)
    {
        this.session = session;
        this.library = library;
        this.prompts = prompts;
        this.thumbnails = thumbnails;

        if (session.FoundDraft is not null)
        {
            var stale = session.DraftIsStale;
            if (prompts.AskRestoreDraft(session.Draft.Title, stale))
            {
                session.RestoreDraft();
                draftNotice = stale
                    ? "Unsaved changes were restored from a draft. The Show was changed elsewhere since; Save offers Reload or Save as copy."
                    : "Unsaved changes were restored from a draft.";
            }
            else
            {
                session.Discard();
            }
        }
        StartOver();
    }

    /// <summary>The editor must show the selected box afresh (undo, redo, another box or slide, a box change) with this caret.</summary>
    public event Action<EditorCaret>? EditorReload;

    public Show Show => session.Draft;

    public Id<Show> ShowId => session.Id;

    public bool IsDirty => session.IsDirty;

    /// <summary>"Amazing Grace" with a dot while there are unsaved changes.</summary>
    public string Title => Show.Title + (IsDirty ? " ●" : "");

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
            var index = Math.Clamp(value, 0, Math.Max(0, Show.Slides.Length - 1));
            if (index == slideIndex) return;
            slideIndex = index;
            selectedBoxId = CurrentSlide.TextBoxes.FirstOrDefault()?.Id;
            caret = (0, 0);
            Refresh(reloadEditor: true);
        }
    }

    public Slide CurrentSlide => Show.Slides[slideIndex];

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

    /// <summary>TMR-009: Insert ▸ Timer is offered only in an empty box.</summary>
    public bool CanInsertTimer => SelectedTextBox is { } box && TokenRules.TimerMayBeInserted(box.Content);

    public bool CanUndo => history.CanUndo;

    public bool CanRedo => history.CanRedo;

    /// <summary>Draft restored, file changed elsewhere.</summary>
    public IReadOnlyList<string> Notices => [.. new[] { draftNotice, elsewhereNotice }.OfType<string>()];

    private EditorCaret Caret => new(slideIndex, selectedBoxId, caret.Start, caret.End);

    // ---- Selection ----

    /// <summary>
    /// Selects a Text Box on the current slide (null: none, the canvas then shows all text). With
    /// <paramref name="allText"/> (a click on its outline) all its text is selected, so the toolbar formats every run.
    /// </summary>
    public void SelectBox(Id<SlideTextBox>? id, bool allText = false)
    {
        if (id is not null && CurrentSlide.TextBoxes.All(b => b.Id != id)) return;
        if (id == selectedBoxId && !allText) return;
        selectedBoxId = id;
        caret = (0, allText && SelectedTextBox is { } box ? RichTextEdit.Length(box.Content) : 0);
        Refresh(reloadEditor: true);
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
        var box = new SlideTextBox
        {
            Id = Id<SlideTextBox>.New(),
            TemplateBoxName = TemplateBoxes.FirstContent(CurrentTemplate())?.Name,
            Geometry = NewBoxGeometry,
        };
        selectedBoxId = box.Id;
        caret = (0, 0);
        ChangeSlide(CurrentSlide with { TextBoxes = CurrentSlide.TextBoxes.Add(box) });
    }

    public void DeleteTextBox()
    {
        if (SelectedTextBox is not { } box) return;
        var remaining = CurrentSlide.TextBoxes.Remove(box);
        selectedBoxId = remaining.FirstOrDefault()?.Id;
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

    /// <summary>Moves or resizes a detached box (canvas fractions). A bound box refuses (TPL-021): false.</summary>
    public bool MoveBox(RectRelative geometry)
    {
        if (SelectedTextBox is not { IsDetached: true } box) return false;
        var w = Math.Clamp(geometry.Width, 0.02, 1);
        var h = Math.Clamp(geometry.Height, 0.02, 1);
        ChangeBox(box with { Geometry = new RectRelative(Math.Clamp(geometry.X, 0, 1 - w), Math.Clamp(geometry.Y, 0, 1 - h), w, h) });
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

    // ---- Undo (D-2, SAFE-003) ----

    public void Undo() => Restore(history.Undo());

    public void Redo() => Restore(history.Redo());

    private void Restore(UndoSnapshot<Show, EditorCaret>? snapshot)
    {
        if (snapshot is null) return;
        session.Change(snapshot.Value);
        Select(snapshot.Caret);
        Refresh(reloadEditor: true);
    }

    // ---- Drafts, Save and close (decision 14) ----

    /// <summary>Called every few seconds: autosaves when due (SAFE-002).</summary>
    public void Tick() => session.AutosaveIfDue();

    /// <summary>The window lost focus: autosave now (SAFE-002).</summary>
    public void Deactivated() => session.AutosaveNow();

    /// <summary>Saves through the overwrite check. True when the Show is saved (LIB-006).</summary>
    public bool Save()
    {
        switch (session.Save())
        {
            case EditSaveResult.Saved:
                elsewhereNotice = null;
                draftNotice = null;
                Refresh(reloadEditor: false);
                return true;

            case EditSaveResult.ChangedElsewhere:
                switch (prompts.AskChangedElsewhere(Show.Title))
                {
                    case ConflictChoice.Reload:
                        if (session.Reload() is { } problem)
                        {
                            prompts.ShowError(problem);
                            return false;
                        }
                        elsewhereNotice = null;
                        StartOver();
                        return false;

                    case ConflictChoice.SaveAsCopy:
                        if (session.SaveAsCopy() is EditSaveResult.Failed copyFailed)
                        {
                            prompts.ShowError(copyFailed.Message);
                            return false;
                        }
                        elsewhereNotice = null;
                        StartOver();
                        return true;

                    default:
                        return false;
                }

            case EditSaveResult.Failed failed:
                prompts.ShowError(failed.Message);
                return false;

            default:
                return false;
        }
    }

    /// <summary>True when the window may close: no changes, saved, or discarded (SAFE-001).</summary>
    public bool ConfirmClose()
    {
        if (!session.IsDirty)
        {
            session.Discard();
            return true;
        }
        switch (prompts.AskSaveChanges(Show.Title))
        {
            case CloseChoice.Save:
                return Save();
            case CloseChoice.Discard:
                session.Discard();
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// LIB-007: a change to this Show from elsewhere is not loaded under the editor, only noted; our own saves aren't
    /// (C2.4 decision 16). Template, Category and settings changes re-resolve the slides.
    /// </summary>
    public void OnLibraryChanged(LibraryChanges changes)
    {
        if (!changes.IsOwn && changes.Shows.Contains(ShowId))
            elsewhereNotice = "This Show was changed elsewhere. Your edits are kept; Save offers Reload or Save as copy.";
        if (changes.Templates || changes.Categories || changes.Settings)
            infos.Clear();
        Refresh(reloadEditor: changes.Templates || changes.Categories);
    }

    // ---- Internals ----

    private void ChangeBox(SlideTextBox box, bool reloadEditor = true) =>
        ChangeSlide(CurrentSlide with { TextBoxes = CurrentSlide.TextBoxes.Replace(SelectedTextBox!, box) }, reloadEditor);

    private void ChangeSlide(Slide slide, bool reloadEditor = true)
    {
        var show = Show with { Slides = Show.Slides.SetItem(slideIndex, slide) };
        session.Change(show);
        history.Record(show, Caret);
        Refresh(reloadEditor);
    }

    /// <summary>A fresh start: after opening, Reload or Save as copy. The history starts again (its Show Ids may differ).</summary>
    private void StartOver()
    {
        infos.Clear();
        Slides = [.. Show.Slides.Select((_, n) => new EditorSlideRow(n + 1))];
        Select(new EditorCaret(0, Show.Slides.FirstOrDefault()?.TextBoxes.FirstOrDefault()?.Id, 0, 0));
        history.Reset(Show, Caret);
        Refresh(reloadEditor: true);
    }

    private void Select(EditorCaret target)
    {
        slideIndex = Math.Clamp(target.SlideIndex, 0, Math.Max(0, Show.Slides.Length - 1));
        selectedBoxId = target.Box;
        caret = (target.Start, target.End);
    }

    private Template CurrentTemplate() => TemplateResolver.Resolve(CurrentSlide, Show, library.TemplateSet).Template;

    private void Refresh(bool reloadEditor)
    {
        if (Slides.Count != Show.Slides.Length)
            Slides = [.. Show.Slides.Select((_, n) => new EditorSlideRow(n + 1))];

        var used = new HashSet<Slide>(ReferenceEqualityComparer.Instance);
        for (var i = 0; i < Show.Slides.Length; i++)
        {
            var slide = Show.Slides[i];
            used.Add(slide);
            var info = InfoFor(slide);
            var row = Slides[i];
            row.Label = slide.Label;
            row.HasFlag = info.Boxes.Any(b => b.HasFlag);
            if (!ReferenceEquals(row.Model, info.Model)) LoadThumbnail(row, info.Model);
        }
        foreach (var stale in infos.Keys.Where(s => !used.Contains(s)).ToList())
            infos.Remove(stale);

        var current = InfoFor(CurrentSlide);
        Boxes = current.Boxes;
        if (selectedBoxId is { } id && Boxes.All(b => b.Id != id))
            selectedBoxId = Boxes.FirstOrDefault()?.Id;
        SelectedDefaults = DefaultsFor(SelectedTextBox);
        CanvasModel = current.Model with
        {
            TextBoxes = [.. current.Model.TextBoxes.Select(b => b.SourceId is { } source && source == selectedBoxId ? b with { Paragraphs = [] } : b)],
        };

        foreach (var name in new[]
                 {
                     nameof(Show), nameof(ShowId), nameof(IsDirty), nameof(Title), nameof(SlideIndex), nameof(Boxes), nameof(SelectedBox),
                     nameof(SelectedTextBox), nameof(SelectedDefaults), nameof(CanvasModel), nameof(CanInsertTimer), nameof(CanUndo),
                     nameof(CanRedo), nameof(Notices), nameof(Aspect),
                 })
        {
            OnPropertyChanged(name);
        }
        if (reloadEditor) EditorReload?.Invoke(Caret);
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
