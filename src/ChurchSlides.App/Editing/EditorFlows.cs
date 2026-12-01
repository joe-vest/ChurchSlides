using ChurchSlides.Engine;

namespace ChurchSlides.App.Editing;

/// <summary>How <see cref="EditorFlows.Save{T}"/> ended.</summary>
public enum SaveEnd
{
    Saved,

    /// <summary>Changed elsewhere; the operator took the version on disk. Nothing was saved.</summary>
    Reloaded,

    /// <summary>Changed elsewhere; the edits were saved as a new object, which the session now edits.</summary>
    SavedAsCopy,

    NotSaved,
}

/// <summary>
/// The found-draft, Save and close flows every editor shares (SAFE-001, LIB-006, ARCH 8.1, C2.5 decision 15), over an
/// <see cref="EditSession{T}"/> and the editor's prompts.
/// </summary>
internal static class EditorFlows
{
    /// <summary>Asks whether to restore a draft found when opening. The notice to show, or null when none was restored.</summary>
    /// <param name="noun">"Show" or "Service".</param>
    public static string? OfferDraft<T>(EditSession<T> session, IEditorPrompts prompts, string title, string noun)
        where T : class
    {
        if (session.FoundDraft is null) return null;
        var stale = session.DraftIsStale;
        if (!prompts.AskRestoreDraft(title, stale))
        {
            session.Discard();
            return null;
        }
        session.RestoreDraft();
        return stale
            ? $"Unsaved changes were restored from a draft. The {noun} was changed elsewhere since; Save offers Reload or Save as copy."
            : "Unsaved changes were restored from a draft.";
    }

    /// <summary>Saves through the overwrite check, offering Reload or Save as copy on a conflict (LIB-006).</summary>
    public static SaveEnd Save<T>(EditSession<T> session, IEditorPrompts prompts, string title)
        where T : class
    {
        switch (session.Save())
        {
            case EditSaveResult.Saved:
                return SaveEnd.Saved;

            case EditSaveResult.ChangedElsewhere:
                switch (prompts.AskChangedElsewhere(title))
                {
                    case ConflictChoice.Reload:
                        if (session.Reload() is { } problem)
                        {
                            prompts.ShowError(problem);
                            return SaveEnd.NotSaved;
                        }
                        return SaveEnd.Reloaded;

                    case ConflictChoice.SaveAsCopy:
                        if (session.SaveAsCopy() is EditSaveResult.Failed copyFailed)
                        {
                            prompts.ShowError(copyFailed.Message);
                            return SaveEnd.NotSaved;
                        }
                        return SaveEnd.SavedAsCopy;

                    default:
                        return SaveEnd.NotSaved;
                }

            case EditSaveResult.Failed failed:
                prompts.ShowError(failed.Message);
                return SaveEnd.NotSaved;

            default:
                return SaveEnd.NotSaved;
        }
    }

    /// <summary>True when the window may close: no changes, saved through <paramref name="save"/>, or discarded (SAFE-001).</summary>
    public static bool ConfirmClose<T>(EditSession<T> session, IEditorPrompts prompts, string title, Func<bool> save)
        where T : class
    {
        if (!session.IsDirty)
        {
            session.Discard();
            return true;
        }
        switch (prompts.AskSaveChanges(title))
        {
            case CloseChoice.Save:
                return save();
            case CloseChoice.Discard:
                session.Discard();
                return true;
            default:
                return false;
        }
    }
}
