using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Engine;

/// <summary>One Template open in the Template editor (C3.1 decision 3). See <see cref="EditSession{T}"/>.</summary>
public sealed class TemplateEditSession : EditSession<Template>
{
    private readonly LoadedLibrary loaded;

    private TemplateEditSession(ILibrary library, LoadedLibrary loaded, IDraftStore drafts, IClock clock, Action<Template>? onSaved, LoadedFile<Template> file)
        : base(library.Templates, DraftKind.Template, "Template", drafts, clock, onSaved, file) => this.loaded = loaded;

    /// <summary>
    /// Loads the Template and looks for a draft of it. Null, with <paramref name="problem"/> set, when the Template is
    /// missing, unreadable or from a newer version of the app (LIB-004). <paramref name="loaded"/> gives the names a
    /// Save as copy must avoid.
    /// </summary>
    public static TemplateEditSession? Open(ILibrary library, LoadedLibrary loaded, IDraftStore drafts, Id<Template> id, IClock clock, Action<Template>? onSaved, out string? problem)
    {
        if (Load(library.Templates, id, "Template", out problem) is not { } file) return null;
        var session = new TemplateEditSession(library, loaded, drafts, clock, onSaved, file);
        session.LookForDraft();
        return session;
    }

    public Id<Template> Id => Draft.Id;

    private protected override Guid IdOf(Template value) => value.Id.Value;

    private protected override Template AsCopy(Template value) => TemplateEditing.Duplicate(value, loaded.Templates);
}
