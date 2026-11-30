using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Engine;

/// <summary>What <see cref="ShowEditSession.Save"/> and <see cref="ShowEditSession.SaveAsCopy"/> did.</summary>
public abstract record EditSaveResult
{
    private EditSaveResult()
    {
    }

    public sealed record Saved : EditSaveResult;

    /// <summary>The file changed (or was deleted) elsewhere since it was loaded (LIB-006). Nothing was written.</summary>
    public sealed record ChangedElsewhere : EditSaveResult;

    public sealed record Failed(string Message) : EditSaveResult;
}

/// <summary>
/// One Show open in the editor (ARCH 8.1, C2.3 decision 14). Edits go to <see cref="Draft"/>, autosaved to the draft
/// store (never the Library) every 30 s and on demand (SAFE-001, SAFE-002). <see cref="Save"/> goes through the
/// repository's overwrite check (LIB-006). A successful save removes the draft and calls <c>onSaved</c> so the app can
/// update what it presents (C2.3 decision 15). Not thread-safe: use on the UI thread.
/// </summary>
public sealed class ShowEditSession
{
    public static readonly TimeSpan AutosaveInterval = TimeSpan.FromSeconds(30);

    private readonly ILibrary library;
    private readonly IDraftStore drafts;
    private readonly IClock clock;
    private readonly Action<Show>? onSaved;
    private string savedJson;
    private FileStamp? stamp;
    private DateTimeOffset firstUnsavedChange;
    private bool changedSinceAutosave;
    private Draft? found;

    private ShowEditSession(ILibrary library, IDraftStore drafts, IClock clock, Action<Show>? onSaved, Show show, FileStamp? stamp)
    {
        this.library = library;
        this.drafts = drafts;
        this.clock = clock;
        this.onSaved = onSaved;
        this.stamp = stamp;
        savedJson = VersionedFile.Serialize(show);
        Draft = show;
    }

    /// <summary>
    /// Loads the catalog Show and looks for a draft of it. Null, with <paramref name="problem"/> set, when the Show is
    /// missing, unreadable or from a newer version of the app (LIB-004).
    /// </summary>
    public static ShowEditSession? Open(ILibrary library, IDraftStore drafts, Id<Show> id, IClock clock, Action<Show>? onSaved, out string? problem)
    {
        problem = null;
        var file = library.Shows.Load(id);
        if (file is not { Result: { Status: LoadStatus.Ok, Value: { } show } })
        {
            problem = file switch
            {
                null => "The Show is not in the Library.",
                { Result.IsReadOnly: true } => "The Show was saved by a newer version of ChurchSlides and can't be edited by this one.",
                _ => file.Result.Error ?? "The Show can't be read.",
            };
            return null;
        }

        var session = new ShowEditSession(library, drafts, clock, onSaved, show, file.Stamp);
        if (drafts.Load(DraftKind.Show, id.Value) is { } draft && VersionedFile.Deserialize<Show>(draft.Text).Value is { } draftShow
            && VersionedFile.Serialize(draftShow) != session.savedJson)
        {
            session.found = draft;
            session.FoundDraft = draftShow;
        }
        return session;
    }

    public Id<Show> Id => Draft.Id;

    /// <summary>The Show as edited so far.</summary>
    public Show Draft { get; private set; }

    /// <summary>The Show differs from what was loaded or last saved.</summary>
    public bool IsDirty { get; private set; }

    /// <summary>An unsaved draft found when opening, until <see cref="RestoreDraft"/> or <see cref="Discard"/>.</summary>
    public Show? FoundDraft { get; private set; }

    /// <summary>The found draft was made from an older version of the file: saving it will report a conflict.</summary>
    public bool DraftIsStale => found is { } d && !Same(d.BaseStamp, stamp);

    public void Change(Show show)
    {
        Draft = show;
        IsDirty = VersionedFile.Serialize(show) != savedJson;
        if (!changedSinceAutosave) firstUnsavedChange = clock.Now;
        changedSinceAutosave = true;
    }

    /// <summary>Carries on from the found draft. Its base stamp is kept, so a file changed since gives a conflict on Save.</summary>
    public void RestoreDraft()
    {
        if (found is null || FoundDraft is null) return;
        stamp = found.BaseStamp;
        var show = FoundDraft;
        found = null;
        FoundDraft = null;
        Change(show);
    }

    /// <summary>Removes the draft file (and any found draft). The Show in memory is unchanged.</summary>
    public void Discard()
    {
        found = null;
        FoundDraft = null;
        changedSinceAutosave = false;
        drafts.Discard(DraftKind.Show, Id.Value);
    }

    /// <summary>Autosaves once 30 s have passed since the first change not yet autosaved (SAFE-002).</summary>
    public SaveResult? AutosaveIfDue() =>
        changedSinceAutosave && clock.Now - firstUnsavedChange >= AutosaveInterval ? AutosaveNow() : null;

    /// <summary>
    /// Writes the draft if anything changed since the last autosave (SAFE-001). A Show back to its saved state has its
    /// draft removed instead. Null when there was nothing to do.
    /// </summary>
    public SaveResult? AutosaveNow()
    {
        if (!changedSinceAutosave) return null;
        changedSinceAutosave = false;
        return IsDirty
            ? drafts.Save(DraftKind.Show, Id.Value, VersionedFile.Serialize(Draft), stamp)
            : drafts.Discard(DraftKind.Show, Id.Value);
    }

    public EditSaveResult Save()
    {
        var result = library.Shows.Save(Draft, stamp);
        return result.Outcome switch
        {
            SaveOutcome.Saved or SaveOutcome.Unchanged => Saved(Draft, result.Stamp),
            SaveOutcome.Conflict => new EditSaveResult.ChangedElsewhere(),
            _ => Failure(result),
        };
    }

    /// <summary>Writes the draft as a new Show (new Ids, title + " (copy)") and carries on editing that (LIB-006).</summary>
    public EditSaveResult SaveAsCopy()
    {
        var copy = ShowCopying.Duplicate(Draft) with { Title = Draft.Title + " (copy)" };
        var result = library.Shows.Save(copy, null);
        if (!result.Succeeded) return Failure(result);

        drafts.Discard(DraftKind.Show, Id.Value);
        Draft = copy;
        return Saved(copy, result.Stamp);
    }

    /// <summary>Takes the version on disk, dropping the edits and the draft. Returns a problem, or null when done.</summary>
    public string? Reload()
    {
        var file = library.Shows.Load(Id);
        if (file is not { Result: { Status: LoadStatus.Ok, Value: { } show } })
            return file is null ? "The Show was deleted elsewhere. Save as copy keeps your changes." : file.Result.Error ?? "The Show can't be read.";

        Discard();
        stamp = file.Stamp;
        savedJson = VersionedFile.Serialize(show);
        Draft = show;
        IsDirty = false;
        return null;
    }

    private EditSaveResult.Saved Saved(Show show, FileStamp? newStamp)
    {
        stamp = newStamp;
        savedJson = VersionedFile.Serialize(show);
        IsDirty = false;
        Discard();
        onSaved?.Invoke(show);
        return new EditSaveResult.Saved();
    }

    private static EditSaveResult.Failed Failure(SaveResult result) =>
        new(result.Problems is { Count: > 0 } problems ? string.Join(" ", problems) : result.Error ?? result.Outcome.ToString());

    private static bool Same(FileStamp? a, FileStamp? b) => a is null ? b is null : a.SameContentAs(b);
}
