using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Import;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Engine;

/// <summary>What a <see cref="CatalogOperations"/> call did.</summary>
public abstract record CatalogResult
{
    private CatalogResult()
    {
    }

    /// <summary>
    /// Done. <see cref="ShowId"/> is the new Show (Create, Duplicate), <see cref="CategoryId"/> the new Category
    /// (AddCategory), <see cref="TemplateId"/> the new Template (<see cref="TemplateOperations"/> Create, Duplicate).
    /// </summary>
    public sealed record Done(Id<Show>? ShowId = null, Id<Category>? CategoryId = null, Id<Template>? TemplateId = null) : CatalogResult;

    /// <summary>The file changed or was deleted elsewhere since it was loaded (LIB-006). Nothing more was written.</summary>
    public sealed record ChangedElsewhere : CatalogResult;

    /// <summary>Not allowed (a rule or a Show open in an editor). Nothing was written.</summary>
    public sealed record Refused(string Reason) : CatalogResult;

    public sealed record Failed(string Message) : CatalogResult;
}

/// <summary>A Show that couldn't be saved by an import, and why.</summary>
public sealed record ImportFailure(string Title, string Message);

/// <summary>
/// What <see cref="CatalogOperations.Import"/> did (C10.8 decision 10): the new Shows, the titles skipped (already in the
/// Catalog, a second show with one title, or no slides) and the saves that failed.
/// </summary>
public sealed record ImportResult(IReadOnlyList<Id<Show>> Imported, IReadOnlyList<string> Skipped, IReadOnlyList<ImportFailure> Failed);

/// <summary>
/// The Catalog's changes to Shows and Categories (CAT-002, CAT-007, C2.4 decisions 4-9). Each change loads the file
/// fresh and saves it with its stamp, so it applies to what is on disk now (LIB-006). Successful changes go into the
/// <see cref="LoadedLibrary"/> and are reported to <c>onChanged</c> as our own (decision 16). A Show open in an editor
/// can only be duplicated (decision 6). Use on the UI thread.
/// </summary>
public sealed class CatalogOperations(
    ILibrary library,
    LoadedLibrary loaded,
    IDraftStore drafts,
    Func<Id<Show>, bool> isOpenInEditor,
    Action<LibraryChanges> onChanged)
{
    public const string OpenInEditorReason = "Open in the Show Editor; change it there.";
    public const string EmptyTitleReason = "Type a title for the Show.";
    public const string NoSlidesReason = "Paste the words first.";

    public static string CloseEditorReason(string title) => $"Close the Show Editor for \"{title}\" first.";

    /// <summary>A new Show with one blank slide, saved at once (decision 4, TPL-026, SHOW-004).</summary>
    public CatalogResult Create(string title, ShowKind kind, Id<Category> categoryId)
    {
        if (string.IsNullOrWhiteSpace(title)) return new CatalogResult.Refused(EmptyTitleReason);
        var show = ShowFactory.New(title, kind, categoryId, loaded.TemplateSet);
        return SaveNew(show);
    }

    /// <summary>IMP-003: a new Show from pasted text, saved at once (C10.7 decision 10). Nothing links it back to the text (DEC-008).</summary>
    public CatalogResult CreateFromText(string title, ShowKind kind, Id<Category> categoryId, ShowText text)
    {
        if (string.IsNullOrWhiteSpace(title)) return new CatalogResult.Refused(EmptyTitleReason);
        if (text.Slides.IsEmpty) return new CatalogResult.Refused(NoSlidesReason);
        return SaveNew(ShowFactory.FromText(title, kind, categoryId, text, loaded.TemplateSet));
    }

    /// <summary>IMP-001 (C10.8 decision 9): a Show with this title (trimmed, ignoring case) is already in the Catalog.</summary>
    public bool TitleInCatalog(string title) => loaded.Shows.Any(s => SameTitle(s.Title, title));

    private static bool SameTitle(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// IMP-001 (C10.8 decisions 8-10): each FreeShow show saved as a new Show of the batch's Kind and Category. A title
    /// already in the Catalog, or already imported in this batch, is skipped, as is a show with no slides. The files are
    /// written off the UI thread, reporting how many are done to <paramref name="progress"/>; then the new Shows go into
    /// the loaded Library and are reported once as our own. A failed save is listed and the rest carry on. Start on the
    /// UI thread.
    /// </summary>
    public async Task<ImportResult> Import(IReadOnlyList<FreeShowShow> shows, ShowKind kind, Id<Category> categoryId, IProgress<int>? progress = null)
    {
        var titles = new HashSet<string>(loaded.Shows.Select(s => s.Title.Trim()), StringComparer.OrdinalIgnoreCase);
        var tags = loaded.Shows.SelectMany(s => s.Tags).Distinct(ShowTags.Comparer).ToList();
        var templates = loaded.TemplateSet;

        var (saved, skipped, failed) = await Task.Run(() =>
        {
            var saved = new List<Show>();
            var skipped = new List<string>();
            var failed = new List<ImportFailure>();
            for (var i = 0; i < shows.Count; i++)
            {
                var title = shows[i].Title.Trim();
                if (shows[i].Slides.IsEmpty || !titles.Add(title))
                {
                    skipped.Add(title);
                }
                else if (ShowFactory.FromImport(shows[i], kind, categoryId, templates, tags) is var show
                         && library.Shows.Save(show, null) is { Succeeded: false } result)
                {
                    titles.Remove(title);
                    failed.Add(new ImportFailure(title, Problem(result)));
                }
                else
                {
                    saved.Add(show);
                    tags.AddRange(show.Tags.Where(t => !tags.Contains(t, ShowTags.Comparer)));
                }
                progress?.Report(i + 1);
            }
            return (saved, skipped, failed);
        });

        foreach (var show in saved) loaded.Put(show);
        if (saved.Count > 0) onChanged(LibraryChanges.Own(saved.Select(s => s.Id)));
        return new ImportResult([.. saved.Select(s => s.Id)], skipped, failed);
    }

    /// <summary>An independent copy titled "… (copy)" (DEC-005, decision 5). Allowed while the Show is open in an editor.</summary>
    public CatalogResult Duplicate(Id<Show> id)
    {
        if (LoadShow(id, out var file) is { } problem) return problem;
        var show = file!.Result.Value!;
        return SaveNew(ShowCopying.Duplicate(show) with { Title = show.Title + " (copy)" });
    }

    public CatalogResult Rename(Id<Show> id, string title) =>
        string.IsNullOrWhiteSpace(title)
            ? new CatalogResult.Refused(EmptyTitleReason)
            : ChangeShow(id, show => show with { Title = title.Trim() });

    /// <summary>Change Category (CAT-007).</summary>
    public CatalogResult Recategorize(Id<Show> id, Id<Category> categoryId) =>
        ChangeShow(id, show => show with { CategoryId = categoryId });

    /// <summary>Deletes the Show's file and any draft of it (CAT-007, decision 7). Services that refer to it are left alone.</summary>
    public CatalogResult Delete(Id<Show> id)
    {
        if (isOpenInEditor(id)) return new CatalogResult.Refused(OpenInEditorReason);
        var file = library.Shows.Load(id);
        if (file is not null)
        {
            var result = library.Shows.Delete(id, file.Stamp);
            if (!result.Succeeded) return Failure(result);
        }

        drafts.Discard(DraftKind.Show, id.Value);
        loaded.Remove(id);
        onChanged(LibraryChanges.Own([id]));
        return new CatalogResult.Done();
    }

    /// <summary>What to list in the delete warning (CAT-007): Services from memory, Service Templates from disk (they aren't loaded).</summary>
    public ShowUsage UsageOf(Id<Show> id)
    {
        var templates = library.ServiceTemplates.LoadAll().Select(f => f.Result.Value).OfType<ServiceTemplate>();
        return ShowUsage.ReferencesTo(id, loaded.Services, templates);
    }

    public CatalogResult AddCategory(string name) => ChangeCategories(list => CategoryEditing.Add(list, name));

    public CatalogResult RenameCategory(Id<Category> id, string name) => ChangeCategories(list => CategoryEditing.Rename(list, id, name));

    /// <summary>TPL-012, TPL-013: a Category's default Template, null for none (the Library default). Scripture too (SCR-013).</summary>
    public CatalogResult SetCategoryTemplate(Id<Category> id, Id<Template>? templateId) =>
        ChangeCategories(list => CategoryEditing.SetDefaultTemplate(list, id, templateId));

    /// <summary>
    /// CAT-002: moves the Category's Shows to <paramref name="moveTo"/>, saving each, then saves the list. A Show open in
    /// an editor stops it before anything is written. Placeholders and Services are never rewritten (decision 9).
    /// </summary>
    public CatalogResult DeleteCategory(Id<Category> id, Id<Category> moveTo)
    {
        if (!CategoryEditing.CanRemove(id)) return new CatalogResult.Refused(CategoryEditing.ScriptureReason);
        if (moveTo == id || loaded.Categories.All(c => c.Id != moveTo))
            return new CatalogResult.Refused("Choose another Category for its Shows.");

        var shows = loaded.Shows.Where(s => s.CategoryId == id).ToList();
        if (shows.FirstOrDefault(s => isOpenInEditor(s.Id)) is { } open)
            return new CatalogResult.Refused(CloseEditorReason(open.Title));

        var moved = new List<Id<Show>>();
        foreach (var show in shows)
        {
            var result = ApplyToShow(show.Id, s => s.CategoryId == id ? s with { CategoryId = moveTo } : s);
            if (result is not CatalogResult.Done)
            {
                if (moved.Count > 0) onChanged(LibraryChanges.Own(moved));
                return result;
            }
            moved.Add(show.Id);
        }

        return ChangeCategories(list => CategoryEditing.Remove(list, id), moved);
    }

    private CatalogResult ChangeShow(Id<Show> id, Func<Show, Show> change)
    {
        if (isOpenInEditor(id)) return new CatalogResult.Refused(OpenInEditorReason);
        var result = ApplyToShow(id, change);
        if (result is CatalogResult.Done) onChanged(LibraryChanges.Own([id]));
        return result;
    }

    /// <summary>Loads fresh, changes, saves with the stamp and puts it in the loaded Library. Doesn't report.</summary>
    private CatalogResult ApplyToShow(Id<Show> id, Func<Show, Show> change)
    {
        if (LoadShow(id, out var file) is { } problem) return problem;
        var show = change(file!.Result.Value!);
        var result = library.Shows.Save(show, file.Stamp);
        if (!result.Succeeded) return Failure(result);
        loaded.Put(show);
        return new CatalogResult.Done();
    }

    private CatalogResult SaveNew(Show show)
    {
        var result = library.Shows.Save(show, null);
        if (!result.Succeeded) return Failure(result);
        loaded.Put(show);
        onChanged(LibraryChanges.Own([show.Id]));
        return new CatalogResult.Done(ShowId: show.Id);
    }

    private CatalogResult ChangeCategories(Func<CategoryList, CategoryEditResult> change, IReadOnlyCollection<Id<Show>>? shows = null)
    {
        var file = library.Categories.Load();
        if (file.Result is not { Status: LoadStatus.Ok, Value: { } list })
            return new CatalogResult.Failed(file.Result.Error ?? "The Category list can't be changed.");

        var edit = change(list);
        if (!edit.Succeeded) return new CatalogResult.Refused(edit.RefusedReason!);
        var result = library.Categories.Save(edit.List, file.Stamp);
        if (!result.Succeeded)
        {
            if (shows is { Count: > 0 }) onChanged(LibraryChanges.Own(shows));
            return Failure(result);
        }

        loaded.PutCategories(edit.List);
        onChanged(LibraryChanges.Own(shows ?? [], categories: true));
        return new CatalogResult.Done(CategoryId: edit.CategoryId);
    }

    /// <summary>Null when the Show loaded and may be changed.</summary>
    private CatalogResult? LoadShow(Id<Show> id, out LoadedFile<Show>? file)
    {
        file = library.Shows.Load(id);
        return file switch
        {
            null => new CatalogResult.ChangedElsewhere(),
            { Result: { Status: LoadStatus.Ok, Value: not null } } => null,
            { Result.IsReadOnly: true } => new CatalogResult.Failed("The Show was saved by a newer version of ChurchSlides and can't be changed by this one."),
            _ => new CatalogResult.Failed(file.Result.Error ?? "The Show can't be read."),
        };
    }

    internal static CatalogResult Failure(SaveResult result) => result.Outcome == SaveOutcome.Conflict
        ? new CatalogResult.ChangedElsewhere()
        : new CatalogResult.Failed(Problem(result));

    private static string Problem(SaveResult result) =>
        result.Problems is { Count: > 0 } problems ? string.Join(" ", problems) : result.Error ?? result.Outcome.ToString();
}
