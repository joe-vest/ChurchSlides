using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Domain.Editing;

/// <summary>New Shows made in the Catalog (C2.4 decision 4).</summary>
public static class ShowFactory
{
    /// <summary>
    /// A Show with one blank slide whose boxes come from the Template the Show resolves to (TPL-010, TPL-026), and the
    /// Kind's copyright placement (SHOW-004).
    /// </summary>
    public static Show New(string title, ShowKind kind, Id<Category> categoryId, TemplateSet templates)
    {
        var show = new Show
        {
            Id = Id<Show>.New(),
            Title = title.Trim(),
            Kind = kind,
            CategoryId = categoryId,
            CopyrightPlacement = Show.DefaultCopyrightPlacement(kind),
        };
        var template = TemplateResolver.Resolve(new Slide(), show, templates).Template;
        return ShowSlides.AddAfter(show, -1, template);
    }
}
