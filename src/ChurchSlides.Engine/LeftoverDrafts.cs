using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Engine;

/// <summary>An unsaved draft waiting for its editor (SAFE-004). <see cref="Name"/> is the object's name in the Library.</summary>
public sealed record LeftoverDraft(DraftKind Kind, Guid Id, string Name);

/// <param name="Waiting">Drafts that differ from their Library object, by kind then name: the Home notice lists them.</param>
/// <param name="Gone">Drafts whose object is no longer in the Library (<c>show/{id}.json</c>): logged and left in place.</param>
/// <param name="Problems">Damaged draft files: logged.</param>
public sealed record LeftoverDraftsResult(IReadOnlyList<LeftoverDraft> Waiting, IReadOnlyList<string> Gone, IReadOnlyList<string> Problems);

/// <summary>
/// Finds the drafts left from an earlier run (SAFE-004, C9.1 decision 4). A draft counts when its object is in the
/// Library and differs from it, the test each editor uses when it opens (<see cref="Differing{T}"/>). Restoring stays in
/// the editors.
/// </summary>
public static class LeftoverDrafts
{
    public static LeftoverDraftsResult Find(IDraftStore drafts, LoadedLibrary library)
    {
        var listing = drafts.List();
        var waiting = new List<LeftoverDraft>();
        var gone = new List<string>();
        var problems = listing.Problems.ToList();

        foreach (var draft in listing.Drafts)
        {
            var (saved, name) = draft.Kind switch
            {
                DraftKind.Show => library.FindShow(new(draft.Id)) is { } s ? Check(draft, s, s.Title) : default,
                DraftKind.Service => library.FindService(new(draft.Id)) is { } s ? Check(draft, s, s.Name) : default,
                DraftKind.Template => library.Templates.FirstOrDefault(t => t.Id.Value == draft.Id) is { } t ? Check(draft, t, t.Name) : default,
                DraftKind.ServiceTemplate => library.FindServiceTemplate(new(draft.Id)) is { } t ? Check(draft, t, t.Name) : default,
                _ => default,
            };
            var file = $"{draft.Kind.ToString().ToLowerInvariant()}/{draft.Id}.json";
            switch (saved)
            {
                case null:
                    gone.Add(file);
                    break;
                case Found.Differs:
                    waiting.Add(new(draft.Kind, draft.Id, name!));
                    break;
                case Found.Unreadable:
                    problems.Add($"{file}: the draft can't be read.");
                    break;
            }
        }

        return new([.. waiting.OrderBy(d => d.Kind).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)], gone, problems);
    }

    /// <summary>
    /// The draft's object when it reads and differs from <paramref name="savedJson"/> (the saved object's
    /// <see cref="VersionedFile"/> text); null when it is the same or can't be read.
    /// </summary>
    public static T? Differing<T>(Draft draft, string savedJson) where T : class =>
        VersionedFile.Deserialize<T>(draft.Text).Value is { } value && VersionedFile.Serialize(value) != savedJson ? value : null;

    private enum Found { Same, Differs, Unreadable }

    private static (Found?, string?) Check<T>(Draft draft, T saved, string name) where T : class =>
        (Differing<T>(draft, VersionedFile.Serialize(saved)) is not null ? Found.Differs
            : VersionedFile.Deserialize<T>(draft.Text).Value is null ? Found.Unreadable : Found.Same, name);
}
