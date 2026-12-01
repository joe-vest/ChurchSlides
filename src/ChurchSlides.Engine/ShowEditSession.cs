using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Engine;

/// <summary>One catalog Show open in the Show editor (C2.3c). See <see cref="EditSession{T}"/>.</summary>
public sealed class ShowEditSession : EditSession<Show>
{
    private ShowEditSession(ILibrary library, IDraftStore drafts, IClock clock, Action<Show>? onSaved, LoadedFile<Show> file)
        : base(library.Shows, DraftKind.Show, "Show", drafts, clock, onSaved, file)
    {
    }

    /// <summary>
    /// Loads the catalog Show and looks for a draft of it. Null, with <paramref name="problem"/> set, when the Show is
    /// missing, unreadable or from a newer version of the app (LIB-004).
    /// </summary>
    public static ShowEditSession? Open(ILibrary library, IDraftStore drafts, Id<Show> id, IClock clock, Action<Show>? onSaved, out string? problem)
    {
        if (Load(library.Shows, id, "Show", out problem) is not { } file) return null;
        var session = new ShowEditSession(library, drafts, clock, onSaved, file);
        session.LookForDraft();
        return session;
    }

    public Id<Show> Id => Draft.Id;

    private protected override Guid IdOf(Show value) => value.Id.Value;

    private protected override Show AsCopy(Show value) => ShowCopying.Duplicate(value) with { Title = value.Title + " (copy)" };
}
