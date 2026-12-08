using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Engine;

/// <summary>What a <see cref="ServiceOperations"/> call did.</summary>
public abstract record ServiceResult
{
    private ServiceResult()
    {
    }

    /// <summary>Done. <see cref="ServiceId"/> is the new Service (Create, Duplicate).</summary>
    public sealed record Done(Id<Service>? ServiceId = null) : ServiceResult;

    /// <summary>The file changed or was deleted elsewhere since it was loaded (LIB-006). Nothing more was written.</summary>
    public sealed record ChangedElsewhere : ServiceResult;

    /// <summary>Not allowed (presenting, or open in an editor). Nothing was written.</summary>
    public sealed record Refused(string Reason) : ServiceResult;

    public sealed record Failed(string Message) : ServiceResult;
}

/// <summary>
/// The Services window's changes (SVC-003, LIB-013, C2.5 decisions 4 and 5). Successful changes go into the
/// <see cref="LoadedLibrary"/> and are reported to <c>onChanged</c> as our own. Use on the UI thread.
/// </summary>
public sealed class ServiceOperations(
    ILibrary library,
    LoadedLibrary loaded,
    IDraftStore drafts,
    Func<Id<Service>, bool> isPresenting,
    Func<Id<Service>, bool> isOpenInEditor,
    Action<LibraryChanges> onChanged)
{
    public const string EmptyNameReason = "Type a name for the Service.";
    public const string PresentingReason = "Stop presenting first.";
    public const string OpenInEditorReason = "Close its Service Editor first.";

    /// <summary>An empty Service, saved at once (SVC-003).</summary>
    public ServiceResult Create(string name, DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(name)) return new ServiceResult.Refused(EmptyNameReason);
        return SaveNew(new Service { Id = Id<Service>.New(), Name = name.Trim(), Date = date });
    }

    /// <summary>
    /// A copy with new item Ids and no state file, so it starts in Rehearse (SVC-003, <see cref="ServiceCopying.Duplicate"/>).
    /// The original is read from disk, as saved; allowed while it is open or presenting.
    /// </summary>
    public ServiceResult Duplicate(Id<Service> id, string name, DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(name)) return new ServiceResult.Refused(EmptyNameReason);
        var file = library.Services.Load(id);
        return file switch
        {
            null => new ServiceResult.ChangedElsewhere(),
            { Result: { Status: LoadStatus.Ok, Value: { } service } } => SaveNew(ServiceCopying.Duplicate(service, name.Trim(), date)),
            _ => new ServiceResult.Failed(file.Result.Error ?? "The Service can't be read."),
        };
    }

    /// <summary>
    /// A new Service from a Service Template, saved at once (SVC-003, <see cref="ServiceCopying.FromTemplate"/>). The template is
    /// read from disk, as saved, so its skip lists come as saved.
    /// </summary>
    public ServiceResult CreateFromTemplate(Id<ServiceTemplate> templateId, string name, DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(name)) return new ServiceResult.Refused(EmptyNameReason);
        var file = library.ServiceTemplates.Load(templateId);
        return file switch
        {
            null => new ServiceResult.ChangedElsewhere(),
            { Result: { Status: LoadStatus.Ok, Value: { } template } } => SaveNew(ServiceCopying.FromTemplate(template, name.Trim(), date)),
            _ => new ServiceResult.Failed(file.Result.Error ?? "The Service Template can't be read."),
        };
    }

    /// <summary>Deletes the Service file, its draft and its state file (LIB-013, decision 5).</summary>
    public ServiceResult Delete(Id<Service> id)
    {
        if (isPresenting(id)) return new ServiceResult.Refused(PresentingReason);
        if (isOpenInEditor(id)) return new ServiceResult.Refused(OpenInEditorReason);

        if (library.Services.Load(id) is { } file)
        {
            var result = library.Services.Delete(id, file.Stamp);
            if (!result.Succeeded) return Failure(result);
        }

        drafts.Discard(DraftKind.Service, id.Value);
        library.ServiceStates.Delete(id);
        loaded.Remove(id);
        onChanged(LibraryChanges.Own(id));
        return new ServiceResult.Done();
    }

    private ServiceResult SaveNew(Service service)
    {
        service = service with { Items = ShowTitles.Refresh(service.Items, loaded.FindShow) }; // SVC-026
        var result = library.Services.Save(service, null);
        if (!result.Succeeded) return Failure(result);
        loaded.Put(service);
        onChanged(LibraryChanges.Own(service.Id));
        return new ServiceResult.Done(service.Id);
    }

    private static ServiceResult Failure(SaveResult result) => result.Outcome == SaveOutcome.Conflict
        ? new ServiceResult.ChangedElsewhere()
        : new ServiceResult.Failed(result.Problems is { Count: > 0 } problems ? string.Join(" ", problems) : result.Error ?? result.Outcome.ToString());
}
