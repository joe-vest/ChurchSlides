using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>New Shows, Categories and where a Show is used (C2.4a; SHOW-004, TPL-010, TPL-026, CAT-002, CAT-007, CAT-010).</summary>
public class CatalogEditingTests
{
    private static readonly CategoryList Hymns = BuiltInCategories.EnsureIn(new CategoryList
    {
        Categories = [new Category { Id = I<Category>(1), Name = "Hymns" }],
    });

    // ---- ShowFactory --------------------------------------------------------------------

    [Theory]
    [InlineData(ShowKind.Song, CopyrightPlacement.FirstSlide)]
    [InlineData(ShowKind.Presentation, CopyrightPlacement.None)]
    public void SHOW_004_a_new_show_gets_the_kinds_copyright_placement(ShowKind kind, CopyrightPlacement expected)
    {
        var show = ShowFactory.New("New", kind, I<Category>(1), Set([Tpl(1)], libraryDefault: I<Template>(1)));

        Assert.Equal(expected, show.CopyrightPlacement);
        Assert.Equal(kind, show.Kind);
        Assert.Equal("New", show.Title);
        Assert.Equal(I<Category>(1), show.CategoryId);
        Assert.False(show.Id.IsEmpty);
        Assert.Null(show.DefaultTemplateId);
    }

    [Fact]
    public void TPL_010_TPL_026_a_new_shows_slide_uses_the_boxes_of_the_categorys_default_template()
    {
        var lyrics = Tpl(2) with
        {
            Boxes = [new TemplateBox { Name = "lyrics", Geometry = new RectRelative(0, 0, 1, 0.5) }, .. Tpl(2).Boxes.Where(b => b.IsCopyrightBox)],
        };
        var set = Set([Tpl(1), lyrics], libraryDefault: I<Template>(1), categoryDefault: I<Template>(2));

        var show = ShowFactory.New("New", ShowKind.Song, I<Category>(1), set);

        var slide = Assert.Single(show.Slides);
        Assert.Equal(["lyrics"], slide.TextBoxes.Select(b => b.TemplateBoxName));
        Assert.Null(slide.TemplateOverrideId);
    }

    [Fact]
    public void A_new_show_trims_its_title()
    {
        Assert.Equal("Grace", ShowFactory.New("  Grace ", ShowKind.Song, I<Category>(1), TemplateSet.Empty).Title);
    }

    // ---- CategoryEditing ----------------------------------------------------------------

    [Fact]
    public void CAT_002_add_gives_a_new_id_and_a_trimmed_name()
    {
        var result = CategoryEditing.Add(Hymns, " Worship ");

        Assert.True(result.Succeeded);
        var added = result.List.Categories.Single(c => c.Id == result.CategoryId);
        Assert.Equal("Worship", added.Name);
        Assert.Equal(3, result.List.Categories.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("hymns")]
    [InlineData("SCRIPTURE")]
    public void CAT_002_empty_and_duplicate_names_are_refused(string name)
    {
        var result = CategoryEditing.Add(Hymns, name);

        Assert.False(result.Succeeded);
        Assert.Same(Hymns, result.List);
    }

    [Fact]
    public void CAT_002_rename_to_its_own_name_in_another_case_is_allowed_but_not_to_another_categorys()
    {
        Assert.Equal("HYMNS", CategoryEditing.Rename(Hymns, I<Category>(1), "HYMNS").List.Categories.Single(c => c.Id == I<Category>(1)).Name);
        Assert.False(CategoryEditing.Rename(Hymns, I<Category>(1), "Scripture").Succeeded);
        Assert.False(CategoryEditing.Rename(Hymns, I<Category>(1), " ").Succeeded);
    }

    [Fact]
    public void CAT_010_scripture_can_be_renamed_but_not_removed()
    {
        var renamed = CategoryEditing.Rename(Hymns, BuiltInCategories.ScriptureId, "Bible readings");
        Assert.True(renamed.Succeeded);
        Assert.Equal("Bible readings", renamed.List.Categories.Single(c => c.Id == BuiltInCategories.ScriptureId).Name);

        var removed = CategoryEditing.Remove(Hymns, BuiltInCategories.ScriptureId);
        Assert.False(removed.Succeeded);
        Assert.Equal(CategoryEditing.ScriptureReason, removed.RefusedReason);
        Assert.False(CategoryEditing.CanRemove(BuiltInCategories.ScriptureId));
    }

    [Fact]
    public void CAT_002_remove_drops_the_category()
    {
        var result = CategoryEditing.Remove(Hymns, I<Category>(1));

        Assert.True(result.Succeeded);
        Assert.Equal([BuiltInCategories.ScriptureId], result.List.Categories.Select(c => c.Id));
    }

    [Fact]
    public void Rename_or_remove_of_an_unknown_category_is_refused()
    {
        Assert.False(CategoryEditing.Rename(Hymns, I<Category>(9), "X").Succeeded);
        Assert.False(CategoryEditing.Remove(Hymns, I<Category>(9)).Succeeded);
    }

    // ---- ShowUsage ----------------------------------------------------------------------

    [Fact]
    public void CAT_007_usage_lists_services_and_service_templates_with_a_reference_not_ones_with_a_copy()
    {
        var song = Verses(2);
        var reference = ShowItems.AddReference(song);
        var copy = ShowCopying.Fork(ShowItems.AddReference(song), song);
        var other = ShowItems.AddReference(song with { Id = I<Show>(2) });
        Service Svc(int n, params ServiceItem[] items) => ServiceWith() with { Id = I<Service>(n), Name = $"S{n}", Items = [.. items] };
        ServiceTemplate Tmpl(int n, params ServiceItem[] items) => new() { Id = I<ServiceTemplate>(n), Name = $"T{n}", Items = [.. items] };

        var usage = ShowUsage.ReferencesTo(
            song.Id,
            [Svc(1, reference), Svc(2, copy), Svc(3, other), Svc(4, other, reference)],
            [Tmpl(1, reference), Tmpl(2, copy)]);

        Assert.Equal(["S1", "S4"], usage.Services.Select(s => s.Name));
        Assert.Equal(["T1"], usage.ServiceTemplates.Select(t => t.Name));
        Assert.False(usage.IsEmpty);
        Assert.True(ShowUsage.ReferencesTo(I<Show>(9), [Svc(1, reference)], []).IsEmpty);
    }

    // ---- TPL-012: a Category's default Template (C3.1a) --------------------------------

    [Fact]
    public void TPL_012_set_default_template_sets_and_clears_it_scripture_included()
    {
        var set = CategoryEditing.SetDefaultTemplate(Hymns, BuiltInCategories.ScriptureId, I<Template>(4));
        var cleared = CategoryEditing.SetDefaultTemplate(set.List, BuiltInCategories.ScriptureId, null);

        Assert.True(set.Succeeded);
        Assert.Equal(I<Template>(4), set.List.Categories.Single(c => c.Id == BuiltInCategories.ScriptureId).DefaultTemplateId);
        Assert.Null(cleared.List.Categories.Single(c => c.Id == BuiltInCategories.ScriptureId).DefaultTemplateId);
    }

    [Fact]
    public void TPL_012_set_default_template_on_an_unknown_category_is_refused() =>
        Assert.False(CategoryEditing.SetDefaultTemplate(Hymns, I<Category>(99), I<Template>(4)).Succeeded);
}
