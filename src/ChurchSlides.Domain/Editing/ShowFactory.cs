using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;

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

    /// <summary>
    /// IMP-003 (C10.7 decisions 7-8): as <see cref="New"/>, but with the parsed slides, each made like a new slide
    /// (TPL-026) with its lines in the first content box (TPL-027) as plain paste puts them, and the footer's metadata.
    /// </summary>
    public static Show FromText(string title, ShowKind kind, Id<Category> categoryId, ShowText text, TemplateSet templates)
    {
        if (text.Slides.IsEmpty) throw new ArgumentException("The text gives no slides.", nameof(text));

        var show = New(title, kind, categoryId, templates);
        if (text.Authors is not null || text.Copyright is not null || text.CcliSongNumber is not null)
        {
            show = show with
            {
                Metadata = new SongMetadata { Authors = text.Authors, Copyright = text.Copyright, CcliSongNumber = text.CcliSongNumber },
            };
        }
        var template = TemplateResolver.Resolve(new Slide(), show, templates).Template;
        var contentBox = TemplateBoxes.FirstContent(template)?.Name;
        return show with { Slides = [.. text.Slides.Select(s => SlideFrom(s, template, contentBox))] };
    }

    private static Slide SlideFrom(TextSlide source, Template template, string? contentBox)
    {
        var slide = SlideFactory.CreateBlank(template, source.Label);
        if (source.Lines.IsEmpty || contentBox is null) return slide;

        var content = RichTextEdit.FromPlainText(string.Join("\n", source.Lines));
        return slide with
        {
            TextBoxes = [.. slide.TextBoxes.Select(b => b.TemplateBoxName == contentBox ? b with { Content = content } : b)],
        };
    }
}
