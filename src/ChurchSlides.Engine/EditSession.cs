using ChurchSlides.Domain;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Engine;

/// <summary>What <see cref="EditSession{T}.Save"/> and <see cref="EditSession{T}.SaveAsCopy"/> did.</summary>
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
/// One Library object open in an editor (ARCH 8.1, C2.3 decision 14, C2.5 decision 16). Edits go to <see cref="Draft"/>,
/// autosaved to the draft store (never the Library) every 30 s and on demand (SAFE-001, SAFE-002). <see cref="Save"/>
/// goes through the repository's overwrite check (LIB-006). A successful save removes the draft and calls
/// <c>onSaved</c> so the app can update what it presents (C2.3 decision 15). Not thread-safe: use on the UI thread.
/// </summary>
public abstract class EditSession<T> where T : class
{
    public static readonly TimeSpan AutosaveInterval = TimeSpan.FromSeconds(30);

    private readonly IObjectRepository<T> repository;
    private readonly DraftKind kind;
    private readonly string noun;
    private readonly IDraftStore drafts;
    private readonly IClock clock;
    private readonly Action<T>? onSaved;
    private string savedJson;
    private FileStamp? stamp;
    private DateTimeOffset firstUnsavedChange;
    private bool changedSinceAutosave;
    private Draft? found;

    /// <param name="noun">"Show" or "Service", for the messages.</param>
    private protected EditSession(IObjectRepository<T> repository, DraftKind kind, string noun, IDraftStore drafts, IClock clock, Action<T>? onSaved, LoadedFile<T> file)
    {
        this.repository = repository;
        this.kind = kind;
        this.noun = noun;
        this.drafts = drafts;
        this.clock = clock;
        this.onSaved = onSaved;
        stamp = file.Stamp;
        Draft = file.Result.Value!;
        savedJson = VersionedFile.Serialize(Draft);
    }

    /// <summary>The object as edited so far.</summary>
    public T Draft { get; private set; }

    /// <summary>The object differs from what was loaded or last saved.</summary>
    public bool IsDirty { get; private set; }

    /// <summary>An unsaved draft found when opening, until <see cref="RestoreDraft"/> or <see cref="Discard"/>.</summary>
    public T? FoundDraft { get; private set; }

    /// <summary>The found draft was made from an older version of the file: saving it will report a conflict.</summary>
    public bool DraftIsStale => found is { } d && !Same(d.BaseStamp, stamp);

    /// <summary>The Guid of the object's Id, which names its file and draft.</summary>
    private protected abstract Guid IdOf(T value);

    /// <summary>The object as a new one for Save as copy (new Ids, a "(copy)" name).</summary>
    private protected abstract T AsCopy(T value);

    /// <summary>
    /// What is written in place of <paramref name="value"/> on Save and Save as copy: the value itself, or (a Service) with
    /// its Show titles brought up to date (SVC-026). It becomes the draft without making it dirty or adding an undo step.
    /// </summary>
    private protected virtual T BeforeSave(T value) => value;

    /// <summary>
    /// Loads an object to open. Null, with <paramref name="problem"/> set, when it is missing, unreadable or from a newer
    /// version of the app (LIB-004).
    /// </summary>
    private protected static LoadedFile<T>? Load(IObjectRepository<T> repository, Id<T> id, string noun, out string? problem)
    {
        problem = null;
        var file = repository.Load(id);
        if (file is { Result: { Status: LoadStatus.Ok, Value: not null } }) return file;
        problem = file switch
        {
            null => $"The {noun} is not in the Library.",
            { Result.IsReadOnly: true } => $"The {noun} was saved by a newer version of ChurchSlides and can't be edited by this one.",
            _ => file.Result.Error ?? $"The {noun} can't be read.",
        };
        return null;
    }

    /// <summary>Looks for an unsaved draft that differs from the loaded object (call once, after construction).</summary>
    private protected void LookForDraft()
    {
        if (drafts.Load(kind, IdOf(Draft)) is { } draft && LeftoverDrafts.Differing<T>(draft, savedJson) is { } value)
        {
            found = draft;
            FoundDraft = value;
        }
    }

    public void Change(T value)
    {
        Draft = value;
        IsDirty = VersionedFile.Serialize(value) != savedJson;
        if (!changedSinceAutosave) firstUnsavedChange = clock.Now;
        changedSinceAutosave = true;
    }

    /// <summary>Carries on from the found draft. Its base stamp is kept, so a file changed since gives a conflict on Save.</summary>
    public void RestoreDraft()
    {
        if (found is null || FoundDraft is null) return;
        stamp = found.BaseStamp;
        var value = FoundDraft;
        found = null;
        FoundDraft = null;
        Change(value);
    }

    /// <summary>Removes the draft file (and any found draft). The object in memory is unchanged.</summary>
    public void Discard()
    {
        found = null;
        FoundDraft = null;
        changedSinceAutosave = false;
        drafts.Discard(kind, IdOf(Draft));
    }

    /// <summary>Autosaves once 30 s have passed since the first change not yet autosaved (SAFE-002).</summary>
    public SaveResult? AutosaveIfDue() =>
        changedSinceAutosave && clock.Now - firstUnsavedChange >= AutosaveInterval ? AutosaveNow() : null;

    /// <summary>
    /// Writes the draft if anything changed since the last autosave (SAFE-001). An object back to its saved state has
    /// its draft removed instead. Null when there was nothing to do.
    /// </summary>
    public SaveResult? AutosaveNow()
    {
        if (!changedSinceAutosave) return null;
        changedSinceAutosave = false;
        return IsDirty
            ? drafts.Save(kind, IdOf(Draft), VersionedFile.Serialize(Draft), stamp)
            : drafts.Discard(kind, IdOf(Draft));
    }

    public EditSaveResult Save()
    {
        var value = BeforeSave(Draft);
        var result = repository.Save(value, stamp);
        return result.Outcome switch
        {
            SaveOutcome.Saved or SaveOutcome.Unchanged => Saved(Draft = value, result.Stamp),
            SaveOutcome.Conflict => new EditSaveResult.ChangedElsewhere(),
            _ => Failure(result),
        };
    }

    /// <summary>Writes the draft as a new object (new Ids, name + " (copy)") and carries on editing that (LIB-006).</summary>
    public EditSaveResult SaveAsCopy()
    {
        var copy = AsCopy(BeforeSave(Draft));
        var result = repository.Save(copy, null);
        if (!result.Succeeded) return Failure(result);

        drafts.Discard(kind, IdOf(Draft));
        Draft = copy;
        return Saved(copy, result.Stamp);
    }

    /// <summary>Takes the version on disk, dropping the edits and the draft. Returns a problem, or null when done.</summary>
    public string? Reload()
    {
        var file = repository.Load(new Id<T>(IdOf(Draft)));
        if (file is not { Result: { Status: LoadStatus.Ok, Value: { } value } })
            return file is null ? $"The {noun} was deleted elsewhere. Save as copy keeps your changes." : file.Result.Error ?? $"The {noun} can't be read.";

        Discard();
        stamp = file.Stamp;
        savedJson = VersionedFile.Serialize(value);
        Draft = value;
        IsDirty = false;
        return null;
    }

    private EditSaveResult.Saved Saved(T value, FileStamp? newStamp)
    {
        stamp = newStamp;
        savedJson = VersionedFile.Serialize(value);
        IsDirty = false;
        Discard();
        onSaved?.Invoke(value);
        return new EditSaveResult.Saved();
    }

    private static EditSaveResult.Failed Failure(SaveResult result) =>
        new(result.Problems is { Count: > 0 } problems ? string.Join(" ", problems) : result.Error ?? result.Outcome.ToString());

    private static bool Same(FileStamp? a, FileStamp? b) => a is null ? b is null : a.SameContentAs(b);
}
