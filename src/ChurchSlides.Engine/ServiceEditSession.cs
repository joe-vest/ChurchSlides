using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Engine;

/// <summary>One Service open in the Service editor (C2.5). See <see cref="EditSession{T}"/>.</summary>
public sealed class ServiceEditSession : EditSession<Service>
{
    private readonly Func<Id<Show>, Show?> findShow;

    private ServiceEditSession(
        ILibrary library, IDraftStore drafts, IClock clock, Action<Service>? onSaved, Func<Id<Show>, Show?> findShow, LoadedFile<Service> file)
        : base(library.Services, DraftKind.Service, "Service", drafts, clock, onSaved, file)
    {
        this.findShow = findShow;
    }

    /// <summary>
    /// Loads the Service and looks for a draft of it. Null, with <paramref name="problem"/> set, when the Service is
    /// missing, unreadable or from a newer version of the app (LIB-004). <paramref name="findShow"/> gives the Show titles
    /// written on save (SVC-026).
    /// </summary>
    public static ServiceEditSession? Open(
        ILibrary library, IDraftStore drafts, Id<Service> id, IClock clock, Action<Service>? onSaved, Func<Id<Show>, Show?> findShow, out string? problem)
    {
        if (Load(library.Services, id, "Service", out problem) is not { } file) return null;
        var session = new ServiceEditSession(library, drafts, clock, onSaved, findShow, file);
        session.LookForDraft();
        return session;
    }

    public Id<Service> Id => Draft.Id;

    private protected override Guid IdOf(Service value) => value.Id.Value;

    /// <summary>A duplicate (new item Ids, no state file, so Rehearse) named "… (copy)" (LIB-006).</summary>
    private protected override Service AsCopy(Service value) => ServiceCopying.Duplicate(value, value.Name + " (copy)", value.Date);

    private protected override Service BeforeSave(Service value) => value with { Items = ShowTitles.Refresh(value.Items, findShow) };
}
