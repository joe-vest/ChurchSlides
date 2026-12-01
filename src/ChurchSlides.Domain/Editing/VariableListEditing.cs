using System.Collections.Immutable;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Domain.Editing;

/// <summary>The outcome of a change to the Library Variable list. When refused, <see cref="Settings"/> is the unchanged input.</summary>
public sealed record VariableListEditResult(LibrarySettings Settings, string? RefusedReason = null)
{
    public bool Succeeded => RefusedReason is null;
}

/// <summary>
/// The Library Variable list (VAR-009, C3.2 decision 3): names with a kind and, for Text, choices. Removing a name only
/// drops its kind and choices; tokens using it keep working as Text. No rename.
/// </summary>
public static class VariableListEditing
{
    public const string BadNameReason = "Variable names can only use letters, digits and underscores, with no spaces.";

    public static string DuplicateReason(string name) => $"There is already a Variable called \"{name}\".";

    public static VariableListEditResult Add(LibrarySettings settings, string name)
    {
        name = name.Trim();
        if (!VariableNames.IsValid(name)) return new(settings, BadNameReason);
        if (ServiceVariables.Find(settings, name) is { } other) return new(settings, DuplicateReason(other.Name));
        return new(settings with { Variables = settings.Variables.Add(new VariableDefinition { Name = name, Kind = VariableKind.Text }) });
    }

    public static LibrarySettings Remove(LibrarySettings settings, string name) =>
        settings with { Variables = [.. settings.Variables.Where(d => !VariableNames.Comparer.Equals(d.Name, name))] };

    /// <summary>Long text has no choices, so setting it drops them.</summary>
    public static LibrarySettings SetKind(LibrarySettings settings, string name, VariableKind kind) =>
        Change(settings, name, d => d with { Kind = kind, Choices = kind == VariableKind.Text ? d.Choices : [] });

    /// <summary>Choices trimmed, blank and repeated ones (ignoring case) dropped, in the order given. Ignored for Long text.</summary>
    public static LibrarySettings SetChoices(LibrarySettings settings, string name, IEnumerable<string> choices) =>
        Change(settings, name, d => d.Kind == VariableKind.Text
            ? d with { Choices = [.. choices.Select(c => c.Trim()).Where(c => c.Length > 0).Distinct(StringComparer.CurrentCultureIgnoreCase)] }
            : d);

    private static LibrarySettings Change(LibrarySettings settings, string name, Func<VariableDefinition, VariableDefinition> change) =>
        ServiceVariables.Find(settings, name) is { } definition
            ? settings with { Variables = settings.Variables.Replace(definition, change(definition)) }
            : settings;
}
