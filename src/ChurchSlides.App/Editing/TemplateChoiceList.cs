using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Editing;

/// <summary>The entries of a Template drop-down.</summary>
internal static class TemplateChoiceList
{
    /// <summary>
    /// <paramref name="first"/> (no Template of its own), then <paramref name="templates"/>. A <paramref name="current"/>
    /// Template that no longer exists is kept as a last entry of its own, naming what is <paramref name="used"/> instead,
    /// so the choice can be seen and cleared (TPL-014, C11.2 decision 6).
    /// </summary>
    public static List<EditorChoice<Id<Template>?>> Build(string first, IEnumerable<Template> templates, Id<Template>? current, string used)
    {
        List<EditorChoice<Id<Template>?>> choices = [new(null, first), .. templates.Select(t => new EditorChoice<Id<Template>?>(t.Id, t.Name))];
        if (current is not null && choices.All(c => c.Value != current))
            choices.Add(new(current, $"Missing Template ({used} is used)"));
        return choices;
    }
}
