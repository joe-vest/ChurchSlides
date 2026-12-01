using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Editing;

/// <summary>
/// The outcome of a change to the Category list. When refused, <see cref="List"/> is the unchanged input.
/// <see cref="CategoryId"/> is the Category acted on (the new one for Add).
/// </summary>
public sealed record CategoryEditResult(CategoryList List, Id<Category> CategoryId, string? RefusedReason = null)
{
    public bool Succeeded => RefusedReason is null;
}

/// <summary>
/// Adding, renaming and removing Categories (CAT-002, CAT-010). Names are required and unique, ignoring case, so the
/// filters and drop-downs are never ambiguous (C2.4 decision 8). Moving a removed Category's Shows is the caller's job.
/// </summary>
public static class CategoryEditing
{
    public const string ScriptureReason = "The Scripture Category is built in.";
    public const string EmptyNameReason = "Type a name for the Category.";
    public const string UnknownReason = "That Category isn't in the Library.";

    public static string DuplicateReason(string name) => $"There is already a Category called \"{name}\".";

    /// <summary>CAT-010: every Category but Scripture may be removed.</summary>
    public static bool CanRemove(Id<Category> id) => id != BuiltInCategories.ScriptureId;

    public static CategoryEditResult Add(CategoryList list, string name)
    {
        var id = Id<Category>.New();
        if (NameProblem(list, null, name) is { } problem) return new(list, id, problem);
        return new(list with { Categories = list.Categories.Add(new Category { Id = id, Name = name.Trim() }) }, id);
    }

    public static CategoryEditResult Rename(CategoryList list, Id<Category> id, string name)
    {
        if (list.Categories.FirstOrDefault(c => c.Id == id) is not { } category) return new(list, id, UnknownReason);
        if (NameProblem(list, id, name) is { } problem) return new(list, id, problem);
        return new(list with { Categories = list.Categories.Replace(category, category with { Name = name.Trim() }) }, id);
    }

    public static CategoryEditResult Remove(CategoryList list, Id<Category> id)
    {
        if (!CanRemove(id)) return new(list, id, ScriptureReason);
        if (list.Categories.All(c => c.Id != id)) return new(list, id, UnknownReason);
        return new(list with { Categories = [.. list.Categories.Where(c => c.Id != id)] }, id);
    }

    /// <summary>TPL-012: the Category's default Template; null clears it, so the Library default applies.</summary>
    public static CategoryEditResult SetDefaultTemplate(CategoryList list, Id<Category> id, Id<Template>? templateId)
    {
        if (list.Categories.FirstOrDefault(c => c.Id == id) is not { } category) return new(list, id, UnknownReason);
        return new(list with { Categories = list.Categories.Replace(category, category with { DefaultTemplateId = templateId }) }, id);
    }

    private static string? NameProblem(CategoryList list, Id<Category>? self, string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0) return EmptyNameReason;
        return list.Categories.FirstOrDefault(c => c.Id != self && string.Equals(c.Name, trimmed, StringComparison.CurrentCultureIgnoreCase)) is { } other
            ? DuplicateReason(other.Name)
            : null;
    }
}
