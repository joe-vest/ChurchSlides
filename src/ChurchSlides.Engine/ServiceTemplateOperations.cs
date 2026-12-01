using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Storage;

namespace ChurchSlides.Engine;

/// <summary>What a <see cref="ServiceTemplateOperations"/> call did.</summary>
public abstract record ServiceTemplateResult
{
    private ServiceTemplateResult()
    {
    }

    /// <summary>Done. <see cref="LeftOut"/> lists the items Save as left out (SVC-005).</summary>
    public sealed record Done(Id<ServiceTemplate>? TemplateId = null, IReadOnlyList<LeftOutItem>? LeftOut = null) : ServiceTemplateResult;

    /// <summary>Another Service Template has this name (ignoring case). The caller may ask to replace it (decision 5).</summary>
    public sealed record NameInUse(Id<ServiceTemplate> ExistingId) : ServiceTemplateResult;

    /// <summary>The file changed or was deleted elsewhere since it was loaded (LIB-006). Nothing more was written.</summary>
    public sealed record ChangedElsewhere : ServiceTemplateResult;

    public sealed record Refused(string Reason) : ServiceTemplateResult;

    public sealed record Failed(string Message) : ServiceTemplateResult;
}

/// <summary>
/// Saving, renaming and deleting Service Templates (SVC-003, SVC-005, C3.3 decisions 1, 5 and 7). There is no editor:
/// a template is made from a Service and replaced by saving again under the same name. Changes load the file fresh and save
/// with its stamp (LIB-006), go into the <see cref="LoadedLibrary"/> and are reported to <c>onChanged</c> as our own.
/// Services made from a template are never touched (SVC-035). Use on the UI thread.
/// </summary>
public sealed class ServiceTemplateOperations(ILibrary library, LoadedLibrary loaded, Action<LibraryChanges> onChanged)
{
    public const string EmptyNameReason = "Type a name for the Service Template.";

    /// <summary>
    /// Makes a Service Template from <paramref name="service"/> (as it is now, maybe unsaved). A name in use gives
    /// <see cref="ServiceTemplateResult.NameInUse"/> unless <paramref name="replace"/>, which keeps that template's Id.
    /// </summary>
    public ServiceTemplateResult SaveFromService(Service service, string name, bool replace)
    {
        if (string.IsNullOrWhiteSpace(name)) return new ServiceTemplateResult.Refused(EmptyNameReason);
        name = name.Trim();

        var existing = FindByName(name, except: null);
        if (existing is not null && !replace) return new ServiceTemplateResult.NameInUse(existing.Id);

        var made = ServiceCopying.ToTemplate(service, name, loaded.FindShow, existing?.Id);
        FileStamp? stamp = null;
        if (existing is not null)
        {
            if (library.ServiceTemplates.Load(existing.Id) is not { } file) return new ServiceTemplateResult.ChangedElsewhere();
            stamp = file.Stamp;
        }

        var result = library.ServiceTemplates.Save(made.Template, stamp);
        if (!result.Succeeded) return Failure(result);
        Changed(made.Template);
        return new ServiceTemplateResult.Done(made.Template.Id, made.LeftOut);
    }

    public ServiceTemplateResult Rename(Id<ServiceTemplate> id, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return new ServiceTemplateResult.Refused(EmptyNameReason);
        name = name.Trim();
        if (FindByName(name, except: id) is { } clash) return new ServiceTemplateResult.NameInUse(clash.Id);

        var file = library.ServiceTemplates.Load(id);
        if (file is null) return new ServiceTemplateResult.ChangedElsewhere();
        if (file.Result is not { Status: LoadStatus.Ok, Value: { } template })
            return new ServiceTemplateResult.Failed(file.Result.Error ?? "The Service Template can't be read.");

        var renamed = template with { Name = name };
        var result = library.ServiceTemplates.Save(renamed, file.Stamp);
        if (!result.Succeeded) return Failure(result);
        Changed(renamed);
        return new ServiceTemplateResult.Done(id);
    }

    /// <summary>Deletes the file. Services made from it are kept (decision 7).</summary>
    public ServiceTemplateResult Delete(Id<ServiceTemplate> id)
    {
        if (library.ServiceTemplates.Load(id) is { } file)
        {
            var result = library.ServiceTemplates.Delete(id, file.Stamp);
            if (!result.Succeeded) return Failure(result);
        }

        loaded.Remove(id);
        onChanged(LibraryChanges.OwnServiceTemplates());
        return new ServiceTemplateResult.Done();
    }

    private ServiceTemplate? FindByName(string name, Id<ServiceTemplate>? except) =>
        loaded.ServiceTemplates.FirstOrDefault(t => t.Id != except && string.Equals(t.Name.Trim(), name, StringComparison.CurrentCultureIgnoreCase));

    private void Changed(ServiceTemplate template)
    {
        loaded.Put(template);
        onChanged(LibraryChanges.OwnServiceTemplates());
    }

    private static ServiceTemplateResult Failure(SaveResult result) => result.Outcome == SaveOutcome.Conflict
        ? new ServiceTemplateResult.ChangedElsewhere()
        : new ServiceTemplateResult.Failed(result.Problems is { Count: > 0 } problems ? string.Join(" ", problems) : result.Error ?? result.Outcome.ToString());
}
