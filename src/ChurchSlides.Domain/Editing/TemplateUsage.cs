using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Domain.Editing;

/// <summary>How many slides, in how many Shows, use a Template Box (C3.1 decision 8).</summary>
public sealed record BoxUse(int Slides, int Shows);

/// <summary>
/// Everything that names a Template by Id, for the delete warning (TPL-002, C3.1 decision 10): the Library default,
/// Category defaults, catalog Shows (Show default or a slide's override), and Services and Service Templates whose items
/// hold a Show copy, a Scripture Item or an item override that names it. Deleting leaves all of them as they are; they
/// fall through the resolution order (TPL-010, TPL-014).
/// </summary>
public sealed record TemplateUsage(
    bool LibraryDefault,
    IReadOnlyList<Category> Categories,
    IReadOnlyList<Show> Shows,
    IReadOnlyList<Service> Services,
    IReadOnlyList<ServiceTemplate> ServiceTemplates)
{
    public bool IsEmpty => !LibraryDefault && Categories.Count == 0 && Shows.Count == 0 && Services.Count == 0 && ServiceTemplates.Count == 0;

    public static TemplateUsage Of(
        Id<Template> id,
        LibrarySettings settings,
        IEnumerable<Category> categories,
        IEnumerable<Show> shows,
        IEnumerable<Service> services,
        IEnumerable<ServiceTemplate> serviceTemplates)
    {
        bool InShow(Show? show) => show is not null && (show.DefaultTemplateId == id || show.Slides.Any(s => s.TemplateOverrideId == id));
        bool InItems(IEnumerable<ServiceItem> items) => items.Any(item => item.TemplateOverrideId == id || item switch
        {
            ShowCopyItem copy => InShow(copy.LocalShow),
            ScriptureItem scripture => scripture.Scripture.TemplateId == id || InShow(scripture.Generated),
            _ => false,
        });

        return new(
            settings.DefaultTemplateId == id,
            [.. categories.Where(c => c.DefaultTemplateId == id)],
            [.. shows.Where(InShow)],
            [.. services.Where(s => InItems(s.Items))],
            [.. serviceTemplates.Where(t => InItems(t.Items))]);
    }

    /// <summary>
    /// The text boxes (bound or detached) named <paramref name="boxName"/>, ignoring case, on slides of
    /// <paramref name="shows"/> that resolve to <paramref name="template"/> (TPL-010, TPL-027).
    /// </summary>
    public static BoxUse BoundBoxes(Template template, string boxName, IEnumerable<Show> shows, TemplateSet set)
    {
        int slides = 0, showCount = 0;
        foreach (var show in shows)
        {
            var here = show.Slides.Count(slide =>
                slide.TextBoxes.Any(b => string.Equals(b.TemplateBoxName, boxName, StringComparison.OrdinalIgnoreCase))
                && TemplateResolver.Resolve(slide, show, set).Template.Id == template.Id);
            slides += here;
            if (here > 0) showCount++;
        }

        return new(slides, showCount);
    }
}
