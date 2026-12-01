using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>Where a Template is used (C3.1a decisions 8 and 10; TPL-002, TPL-027).</summary>
public class TemplateUsageTests
{
    private static readonly Id<Template> Used = I<Template>(7);

    private static TemplateUsage Of(
        LibrarySettings? settings = null,
        IEnumerable<Category>? categories = null,
        IEnumerable<Show>? shows = null,
        IEnumerable<Service>? services = null,
        IEnumerable<ServiceTemplate>? serviceTemplates = null) =>
        TemplateUsage.Of(Used, settings ?? new LibrarySettings(), categories ?? [], shows ?? [], services ?? [], serviceTemplates ?? []);

    private static Show Plain(int n) => ShowOf([SlideOf(1, Box(Rich(Run("x"))))]) with { Id = I<Show>(n), Title = $"Show {n}" };

    private static Service ServiceOf(params ServiceItem[] items) => ServiceWith() with { Items = [.. items] };

    [Fact]
    public void TPL_002_an_unused_template_is_empty()
    {
        var usage = Of(
            new LibrarySettings { DefaultTemplateId = I<Template>(1) },
            [new Category { Id = I<Category>(1), Name = "Hymns", DefaultTemplateId = I<Template>(1) }],
            [Plain(1)],
            [ServiceOf(new ShowReferenceItem { Id = I<ServiceItem>(1), ShowId = I<Show>(1) })]);

        Assert.True(usage.IsEmpty);
    }

    [Fact]
    public void TPL_002_finds_the_library_default_and_a_category_default()
    {
        var hymns = new Category { Id = I<Category>(1), Name = "Hymns", DefaultTemplateId = Used };
        var usage = Of(new LibrarySettings { DefaultTemplateId = Used }, [hymns, new Category { Id = I<Category>(2), Name = "Other" }]);

        Assert.True(usage.LibraryDefault);
        Assert.Equal([hymns], usage.Categories);
        Assert.False(usage.IsEmpty);
    }

    [Fact]
    public void TPL_002_finds_a_show_default_and_a_slide_override()
    {
        var byDefault = Plain(1) with { DefaultTemplateId = Used };
        var byOverride = Plain(2) with { Slides = [SlideOf(1) with { TemplateOverrideId = Used }] };

        var usage = Of(shows: [byDefault, byOverride, Plain(3)]);

        Assert.Equal([byDefault.Id, byOverride.Id], usage.Shows.Select(s => s.Id));
    }

    [Fact]
    public void TPL_002_finds_a_show_copy_and_a_scripture_item_in_services_and_a_service_template()
    {
        var copy = ServiceOf(new ShowCopyItem { Id = I<ServiceItem>(1), LocalShow = Plain(1) with { DefaultTemplateId = Used } }) with { Id = I<Service>(1) };
        var scripture = ServiceOf(new ScriptureItem
        {
            Id = I<ServiceItem>(2),
            Scripture = new ScriptureSpec { BibleId = "kjv", Reference = "John 3:16", TemplateId = Used },
        }) with
        { Id = I<Service>(2) };
        var generated = ServiceOf(new ScriptureItem
        {
            Id = I<ServiceItem>(3),
            Scripture = new ScriptureSpec { BibleId = "kjv", Reference = "John 3:16" },
            Generated = Plain(5) with { Slides = [SlideOf(1) with { TemplateOverrideId = Used }] },
        }) with
        { Id = I<Service>(3) };
        var unrelated = ServiceOf(new ShowCopyItem { Id = I<ServiceItem>(4), LocalShow = Plain(4) }) with { Id = I<Service>(4) };
        var blueprint = new ServiceTemplate
        {
            Id = I<ServiceTemplate>(1),
            Name = "Sunday",
            Items = [new ScriptureItem { Id = I<ServiceItem>(5), Scripture = new ScriptureSpec { BibleId = "kjv", Reference = "", TemplateId = Used } }],
        };

        var usage = Of(services: [copy, scripture, generated, unrelated], serviceTemplates: [blueprint]);

        Assert.Equal([copy.Id, scripture.Id, generated.Id], usage.Services.Select(s => s.Id));
        Assert.Equal([blueprint.Id], usage.ServiceTemplates.Select(t => t.Id));
    }

    [Fact]
    public void TPL_027_bound_boxes_counts_only_slides_that_resolve_to_the_template_and_use_the_box()
    {
        var template = Tpl(7);
        var other = Tpl(8);
        var set = Set([template, other], libraryDefault: template.Id);
        Slide Verse(int n, string box) => SlideOf(n, Box(Rich(Run("x")), name: box));

        var a = Plain(1) with { Slides = [Verse(1, "body"), Verse(2, "BODY"), Verse(3, "other")] };
        var b = Plain(2) with { Slides = [Verse(1, "body")] };
        var elsewhere = Plain(3) with { DefaultTemplateId = other.Id, Slides = [Verse(1, "body")] };
        var overridden = Plain(4) with { Slides = [Verse(1, "body") with { TemplateOverrideId = other.Id }] };

        var count = TemplateUsage.BoundBoxes(template, "Body", [a, b, elsewhere, overridden], set);

        Assert.Equal(new BoxUse(Slides: 3, Shows: 2), count);
    }
}
