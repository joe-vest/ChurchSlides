using ChurchSlides.App.Catalog;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Catalog;

/// <summary>The Categories dialog (C2.4b decision 8; CAT-002, CAT-010).</summary>
public sealed class CategoriesViewModelTests : IDisposable
{
    private readonly CatalogHarness h = new();
    private readonly CategoriesViewModel vm;

    public CategoriesViewModelTests() => vm = h.ViewModel.NewCategories();

    public void Dispose() => h.Dispose();

    private void Select(string name) => vm.Selected = vm.Items.Single(c => c.Name == name);

    [Fact]
    public void CAT_002_lists_the_categories_by_name()
    {
        Assert.Equal(["Communion liturgy", "Hymns", "Scripture", "Welcome", "Worship"], vm.Items.Select(c => c.Name));
        Assert.False(vm.RenameCommand.CanExecute(null)); // nothing selected yet
    }

    [Fact]
    public void CAT_002_add_asks_for_a_name_and_selects_the_new_category()
    {
        h.Prompts.Texts.Enqueue("Christmas");

        vm.AddCommand.Execute(null);

        Assert.Equal("Christmas", vm.Selected?.Name);
        Assert.Contains(h.Library.Categories.Load().Result.Value!.Categories, c => c.Name == "Christmas");
        Assert.Contains(h.ViewModel.Search.Categories, c => c.Label == "Christmas"); // the Catalog's filter follows
    }

    [Fact]
    public void CAT_002_a_duplicate_name_is_refused_with_the_reason()
    {
        h.Prompts.Texts.Enqueue("hymns");

        vm.AddCommand.Execute(null);

        Assert.Single(h.Prompts.Errors);
        Assert.Equal(5, vm.Items.Count);
    }

    [Fact]
    public void CAT_010_scripture_can_be_renamed_but_its_delete_is_disabled_with_the_reason()
    {
        Select("Scripture");

        Assert.False(vm.DeleteCommand.CanExecute(null));
        Assert.Equal(CategoryEditing.ScriptureReason, vm.DeleteDisabledReason);
        h.Prompts.Texts.Enqueue("Bible");
        vm.RenameCommand.Execute(null);

        Assert.Equal("Bible", vm.Selected?.Name);
        Assert.Equal(BuiltInCategories.ScriptureId, vm.Selected?.Id);
        Select("Hymns");
        Assert.True(vm.DeleteCommand.CanExecute(null));
        Assert.Null(vm.DeleteDisabledReason);
    }

    [Fact]
    public void CAT_002_deleting_a_used_category_asks_for_the_target_and_moves_the_shows()
    {
        var hymns = h.CategoryNamed("Hymns");
        var worship = h.CategoryNamed("Worship");
        Select("Hymns");
        h.Prompts.Categories.Enqueue(worship);

        vm.DeleteCommand.Execute(null);

        Assert.Contains("2 Shows", Assert.Single(h.Prompts.Asked));
        Assert.Equal(worship, h.Library.Shows.Load(SampleLibrary.AmazingGraceId)!.Result.Value!.CategoryId);
        Assert.DoesNotContain(vm.Items, c => c.Id == hymns);
        Assert.Null(vm.Selected);
    }

    [Fact]
    public void CAT_002_cancelling_the_target_question_deletes_nothing()
    {
        Select("Hymns");
        h.Prompts.Categories.Enqueue(null);

        vm.DeleteCommand.Execute(null);

        Assert.Equal(5, vm.Items.Count);
        Assert.Equal(h.CategoryNamed("Hymns"), h.Library.Shows.Load(SampleLibrary.AmazingGraceId)!.Result.Value!.CategoryId);
    }

    [Fact]
    public void CAT_002_an_unused_category_is_deleted_after_a_plain_question()
    {
        h.Prompts.Texts.Enqueue("Christmas");
        vm.AddCommand.Execute(null);
        h.Prompts.Confirms.Enqueue(true);

        vm.DeleteCommand.Execute(null);

        Assert.DoesNotContain(vm.Items, c => c.Name == "Christmas");
    }

    [Fact]
    public void Decision_8_a_show_open_in_an_editor_blocks_the_delete()
    {
        h.OpenInEditor.Add(SampleLibrary.AmazingGraceId);
        Select("Hymns");
        h.Prompts.Categories.Enqueue(h.CategoryNamed("Worship"));

        vm.DeleteCommand.Execute(null);

        Assert.Equal([CatalogOperations.CloseEditorReason("Amazing Grace")], h.Prompts.Errors);
        Assert.Contains(vm.Items, c => c.Name == "Hymns");
    }

    [Fact]
    public void TPL_012_the_default_template_drop_down_starts_with_the_library_default_then_every_template()
    {
        Select("Welcome");

        Assert.Equal(["None (the Library default: Plain)", "Hymns", "Plain", "Scripture", "Worship"], vm.TemplateChoices.Select(c => c.Name));
        Assert.Null(vm.SelectedTemplate?.Value);
        Select("Hymns");
        Assert.Equal("Hymns", vm.SelectedTemplate?.Name);
    }

    [Fact]
    public void TPL_012_choosing_a_default_template_saves_the_category_list_at_once()
    {
        Select("Welcome");

        vm.SelectedTemplate = vm.TemplateChoices.Single(c => c.Name == "Worship");

        var worship = h.Loaded.Templates.Single(t => t.Name == "Worship").Id;
        var saved = h.Library.Categories.Load().Result.Value!.Categories.Single(c => c.Name == "Welcome");
        Assert.Equal(worship, saved.DefaultTemplateId);
        Assert.Equal(worship, h.Loaded.TemplateSet.Categories[saved.Id].DefaultTemplateId);
        Assert.Equal("Welcome", vm.Selected?.Name);
        Assert.Equal("Worship", vm.SelectedTemplate?.Name);
        Assert.Empty(h.Prompts.Errors);
    }

    [Fact]
    public void TPL_012_none_clears_the_category_default()
    {
        Select("Hymns");

        vm.SelectedTemplate = vm.TemplateChoices[0];

        Assert.Null(h.Library.Categories.Load().Result.Value!.Categories.Single(c => c.Name == "Hymns").DefaultTemplateId);
        Assert.Null(vm.SelectedTemplate?.Value);
    }

    [Fact]
    public void TPL_012_SCR_013_the_scripture_category_takes_a_default_template_too()
    {
        Select("Scripture");

        vm.SelectedTemplate = vm.TemplateChoices.Single(c => c.Name == "Hymns");

        Assert.Equal(
            h.Loaded.Templates.Single(t => t.Name == "Hymns").Id,
            h.Loaded.TemplateSet.Categories[BuiltInCategories.ScriptureId].DefaultTemplateId);
    }

    [Fact]
    public void TPL_014_a_deleted_default_template_shows_as_missing()
    {
        var gone = new Id<Template>(Guid.NewGuid());
        Assert.IsType<CatalogResult.Done>(h.Operations.SetCategoryTemplate(h.CategoryNamed("Welcome"), gone));
        vm.Refresh();
        Select("Welcome");

        Assert.Equal("Missing Template (Plain is used)", vm.SelectedTemplate?.Name);
        Assert.Equal(gone, vm.SelectedTemplate?.Value);
    }

    [Fact]
    public void TPL_012_no_selection_has_no_template_choice()
    {
        Assert.Null(vm.SelectedTemplate);
        Assert.False(vm.CanChooseTemplate);
        Select("Hymns");
        Assert.True(vm.CanChooseTemplate);
    }
}
