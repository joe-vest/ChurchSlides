using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Editing;

/// <summary>
/// What the Show editor edits (C2.5 decisions 10-12): a catalog Show through its own <see cref="ShowEditSession"/>, or a
/// Service item's Show inside the Service editor's draft. The editor owns the slides, undo and prompts; the target owns
/// the draft, saving and closing.
/// </summary>
public interface IShowEditTarget
{
    /// <summary>The Show as edited so far.</summary>
    Show Show { get; }

    /// <summary>There are unsaved changes (for a Service copy, anywhere in the Service).</summary>
    bool IsDirty { get; }

    /// <summary>What is open, for the window title after the screen name, with a dot while there are unsaved changes.</summary>
    string Title { get; }

    /// <summary>The Save button's tooltip.</summary>
    string SaveToolTip { get; }

    /// <summary>
    /// The Show's own Skipped marks count here (SHOW-008): true for a catalog Show. A Service item's copy has its own
    /// skips in the Service editor, so the marks are hidden (SVC-027).
    /// </summary>
    bool HasSkipMarks { get; }

    void Change(Show show);

    /// <summary>Offers a draft found when opening. The notice to show, or null.</summary>
    string? OfferDraft(IEditorPrompts prompts);

    SaveEnd Save(IEditorPrompts prompts);

    /// <summary>True when the window may close (SAFE-001).</summary>
    bool ConfirmClose(IEditorPrompts prompts, Func<bool> save);

    void AutosaveIfDue();

    void AutosaveNow();

    /// <summary>The notice for a Library change that touches what is edited, or null.</summary>
    string? NoticeFor(LibraryChanges changes);
}

/// <summary>A catalog Show, edited through its own session, draft and Save (C2.3).</summary>
public sealed class CatalogShowTarget(ShowEditSession session) : IShowEditTarget
{
    public Show Show => session.Draft;

    public bool IsDirty => session.IsDirty;

    public string Title => Show.Title + (IsDirty ? " ●" : "");

    public string SaveToolTip => "Ctrl+S";

    public bool HasSkipMarks => true;

    public void Change(Show show) => session.Change(show);

    public string? OfferDraft(IEditorPrompts prompts) => EditorFlows.OfferDraft(session, prompts, Show.Title, "Show");

    public SaveEnd Save(IEditorPrompts prompts) => EditorFlows.Save(session, prompts, Show.Title);

    public bool ConfirmClose(IEditorPrompts prompts, Func<bool> save) => EditorFlows.ConfirmClose(session, prompts, Show.Title, save);

    public void AutosaveIfDue() => session.AutosaveIfDue();

    public void AutosaveNow() => session.AutosaveNow();

    /// <summary>LIB-007: a change from elsewhere is not loaded under the editor, only noted; our own saves aren't (C2.4 decision 16).</summary>
    public string? NoticeFor(LibraryChanges changes) =>
        !changes.IsOwn && changes.Shows.Contains(session.Id)
            ? "This Show was changed elsewhere. Your edits are kept; Save offers Reload or Save as copy."
            : null;
}
