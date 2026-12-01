using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Engine;

/// <summary>
/// The Templates window's changes (TPL-002, C3.1 decisions 2, 9 and 10), shaped like <see cref="CatalogOperations"/>:
/// each change loads the file fresh and saves it with its stamp (LIB-006), goes into the <see cref="LoadedLibrary"/> and
/// is reported to <c>onChanged</c> as our own. A Template open in an editor can only be duplicated. Use on the UI thread.
/// </summary>
public sealed class TemplateOperations(
    ILibrary library,
    LoadedLibrary loaded,
    IDraftStore drafts,
    Func<Id<Template>, bool> isOpenInEditor,
    Action<LibraryChanges> onChanged)
{
    /// <summary>A copy of the built-in plain Template named "New Template" (or "New Template 2" …), saved at once (decision 9).</summary>
    public CatalogResult Create() =>
        SaveNew(TemplateEditing.New(TemplateEditing.UniqueName(TemplateEditing.DefaultName, loaded.Templates)));

    /// <summary>An independent copy named "… (copy)" of what is on disk. Allowed while the Template is open in an editor.</summary>
    public CatalogResult Duplicate(Id<Template> id) =>
        LoadTemplate(id, out var file) ?? SaveNew(TemplateEditing.Duplicate(file!.Result.Value!, loaded.Templates));

    public CatalogResult Rename(Id<Template> id, string name)
    {
        if (isOpenInEditor(id)) return Refused(id);
        if (LoadTemplate(id, out var file) is { } problem) return problem;

        var edit = TemplateEditing.Rename(file!.Result.Value!, name, loaded.Templates);
        if (!edit.Succeeded) return new CatalogResult.Refused(edit.RefusedReason!);
        var result = library.Templates.Save(edit.Template, file.Stamp);
        if (!result.Succeeded) return CatalogOperations.Failure(result);
        return Changed(edit.Template);
    }

    /// <summary>
    /// Deletes the Template's file and any draft of it (decision 10). Every reference is left as it is and falls
    /// through the resolution order (TPL-010, TPL-014). Refused while it is open in an editor.
    /// </summary>
    public CatalogResult Delete(Id<Template> id)
    {
        if (isOpenInEditor(id)) return Refused(id);
        if (library.Templates.Load(id) is { } file)
        {
            var result = library.Templates.Delete(id, file.Stamp);
            if (!result.Succeeded) return CatalogOperations.Failure(result);
        }

        drafts.Discard(DraftKind.Template, id.Value);
        loaded.Remove(id);
        onChanged(LibraryChanges.OwnTemplates());
        return new CatalogResult.Done();
    }

    /// <summary>What to list in the delete warning (TPL-002): Service Templates from disk (they aren't loaded), the rest from memory.</summary>
    public TemplateUsage UsageOf(Id<Template> id)
    {
        var serviceTemplates = library.ServiceTemplates.LoadAll().Select(f => f.Result.Value).OfType<ServiceTemplate>();
        return TemplateUsage.Of(id, loaded.Settings, loaded.Categories, loaded.Shows, loaded.Services, serviceTemplates);
    }

    /// <summary>The catalog slides that use a box of this Template, for the rename and remove warnings (decision 8).</summary>
    public BoxUse BoxUse(Template template, string boxName) =>
        TemplateUsage.BoundBoxes(template, boxName, loaded.Shows, loaded.TemplateSet);

    /// <summary>Brings a chosen background image into <c>media/images/</c> (LIB-003, decision 6). The editor calls it at Save.</summary>
    public MediaImport ImportBackground(string path) => MediaFiles.Import(library.Layout, path, MediaFileKind.Image);

    private CatalogResult SaveNew(Template template)
    {
        var result = library.Templates.Save(template, null);
        if (!result.Succeeded) return CatalogOperations.Failure(result);
        Changed(template);
        return new CatalogResult.Done(TemplateId: template.Id);
    }

    private CatalogResult.Done Changed(Template template)
    {
        loaded.Put(template);
        onChanged(LibraryChanges.OwnTemplates());
        return new CatalogResult.Done();
    }

    private CatalogResult.Refused Refused(Id<Template> id) =>
        new(CatalogOperations.CloseEditorReason(loaded.TemplateSet.Templates.GetValueOrDefault(id)?.Name ?? "the Template"));

    /// <summary>Null when the Template loaded and may be changed.</summary>
    private CatalogResult? LoadTemplate(Id<Template> id, out LoadedFile<Template>? file)
    {
        file = library.Templates.Load(id);
        return file switch
        {
            null => new CatalogResult.ChangedElsewhere(),
            { Result: { Status: LoadStatus.Ok, Value: not null } } => null,
            { Result.IsReadOnly: true } => new CatalogResult.Failed("The Template was saved by a newer version of ChurchSlides and can't be changed by this one."),
            _ => new CatalogResult.Failed(file.Result.Error ?? "The Template can't be read."),
        };
    }
}
