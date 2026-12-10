using ChurchSlides.Domain.Import;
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
        return WithSlides(show, templates, text.Slides.Select(s => (s.Label, s.Lines.IsEmpty ? RichText.Empty : RichTextEdit.FromPlainText(string.Join("\n", s.Lines)))));
    }

    /// <summary>
    /// IMP-001 (C10.8 decisions 6-8a): as <see cref="New"/>, with the FreeShow show's slides made like new slides (TPL-026)
    /// and their text in the first content box (TPL-027), its metadata, and its FreeShow category's name as the one Tag
    /// (CAT-008), spelled as a Tag already in use.
    /// </summary>
    public static Show FromImport(FreeShowShow source, ShowKind kind, Id<Category> categoryId, TemplateSet templates, IEnumerable<string> tagsInUse)
    {
        if (source.Slides.IsEmpty) throw new ArgumentException("The show has no slides.", nameof(source));

        var show = New(source.Title, kind, categoryId, templates) with { Metadata = source.Metadata };
        if (source.CategoryName is { } tag) show = ShowTags.Add(show, tag, tagsInUse);

        var made = WithSlides(show, templates, source.Slides.Select(s => (s.Label, s.Content)));
        return made with
        {
            Slides = [.. made.Slides.Zip(source.Slides, (slide, s) => slide with { LabelColor = s.LabelColor, SkippedByDefault = s.SkippedByDefault })],
        };
    }

    /// <summary>Replaces the Show's slides with new ones made from the Template it resolves to, each with its content in the first content box.</summary>
    private static Show WithSlides(Show show, TemplateSet templates, IEnumerable<(string Label, RichText Content)> slides)
    {
        var template = TemplateResolver.Resolve(new Slide(), show, templates).Template;
        var contentBox = TemplateBoxes.FirstContent(template)?.Name;
        return show with { Slides = [.. slides.Select(s => SlideFrom(s.Label, s.Content, template, contentBox))] };
    }

    private static Slide SlideFrom(string label, RichText content, Template template, string? contentBox)
    {
        var slide = SlideFactory.CreateBlank(template, label);
        if (content.Paragraphs.IsEmpty || contentBox is null) return slide;
        return slide with
        {
            TextBoxes = [.. slide.TextBoxes.Select(b => b.TemplateBoxName == contentBox ? b with { Content = content } : b)],
        };
    }
}
