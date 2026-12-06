using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.App.Tests.Templates;

/// <summary>The Templates window's view-model against the sample Library (C3.1b, decisions 2, 9 and 10).</summary>
public sealed class TemplatesViewModelTests : IDisposable
{
    private readonly TemplatesHarness h = new();

    public void Dispose() => h.Dispose();

    [Fact]
    public void TPL_002_lists_the_templates_by_name_with_where_each_is_the_default() => Assert.Equal(
        [("Hymns", "Default for: Hymns"), ("Plain", "Default for: Library"), ("Scripture", "Default for: Scripture"), ("Worship", "Default for: Worship")],
        h.ViewModel.Items.Select(r => (r.Name, r.DefaultFor)));

    [Fact]
    public void TPL_001_new_saves_a_copy_of_the_plain_template_selects_it_and_opens_it()
    {
        h.ViewModel.NewCommand.Execute(null);

        var created = h.Named("New Template");
        Assert.Equal(created.Id, h.ViewModel.Selected!.Id);
        Assert.Equal([created.Id], h.Opened);
        Assert.Equal(TemplateResolver.Fallback.Boxes, created.Boxes);
        Assert.Equal("", h.ViewModel.Selected.DefaultFor);
    }

    [Fact]
    public void TPL_002_duplicate_adds_a_copy_and_selects_it()
    {
        h.ViewModel.Selected = h.ViewModel.Items.Single(r => r.Name == "Hymns");
        h.ViewModel.DuplicateCommand.Execute(null);
        Assert.Equal("Hymns (copy)", h.ViewModel.Selected!.Name);
        Assert.Equal(5, h.ViewModel.Items.Count);
    }

    [Fact]
    public void TPL_002_rename_asks_for_a_name_and_refuses_one_taken() => WithSelected("Plain", () =>
    {
        h.Prompts.Texts.Enqueue("Hymns");
        h.ViewModel.RenameCommand.Execute(null);
        Assert.Contains("There is already a Template called \"Hymns\".", h.Prompts.Errors);

        h.Prompts.Texts.Enqueue("Announcements");
        h.ViewModel.RenameCommand.Execute(null);
        Assert.Equal("Announcements", h.ViewModel.Selected!.Name);
    });

    [Fact]
    public void TPL_002_edit_opens_the_selected_template() => WithSelected("Worship", () =>
    {
        h.ViewModel.EditCommand.Execute(null);
        Assert.Equal([h.Named("Worship").Id], h.Opened);
    });

    [Fact]
    public void TPL_002_delete_lists_where_the_template_is_used_and_deletes_it_when_confirmed() => WithSelected("Hymns", () =>
    {
        var id = h.Named("Hymns").Id;
        h.Prompts.Confirms.Enqueue(false);
        h.ViewModel.DeleteCommand.Execute(null);
        var question = Assert.Single(h.Prompts.Asked);
        Assert.Contains("Category default: Hymns", question, StringComparison.Ordinal);
        Assert.NotNull(h.Library.Templates.Load(id));

        h.Prompts.Confirms.Enqueue(true);
        h.ViewModel.DeleteCommand.Execute(null);
        Assert.Null(h.Library.Templates.Load(id));
        Assert.DoesNotContain(h.ViewModel.Items, r => r.Name == "Hymns");
        Assert.Null(h.ViewModel.Selected);
    });

    [Fact]
    public void TPL_002_an_unused_template_asks_only_to_confirm() => WithSelected("Plain", () =>
    {
        h.ViewModel.NewCommand.Execute(null);
        h.Prompts.Confirms.Enqueue(true);
        h.ViewModel.DeleteCommand.Execute(null);
        Assert.Equal("Delete the Template \"New Template\"?\n\nThis can't be undone in ChurchSlides.", Assert.Single(h.Prompts.Asked));
    });

    [Fact]
    public void TPL_002_delete_and_rename_are_off_while_the_template_is_open_in_an_editor() => WithSelected("Plain", () =>
    {
        h.OpenInEditor.Add(h.ViewModel.Selected!.Id);
        h.ViewModel.Selected = h.ViewModel.Items[0];
        h.ViewModel.Selected = h.ViewModel.Items.Single(r => r.Name == "Plain"); // CanExecute is re-read on selection

        Assert.False(h.ViewModel.DeleteCommand.CanExecute(null));
        Assert.False(h.ViewModel.RenameCommand.CanExecute(null));
        Assert.True(h.ViewModel.DuplicateCommand.CanExecute(null));
        Assert.Equal(ChurchSlides.App.Templates.TemplatesViewModel.OpenInEditorReason, h.ViewModel.DisabledReason);
    });

    [Fact]
    public void TPL_002_the_list_follows_library_changes_keeping_the_selection() => WithSelected("Plain", () =>
    {
        h.Loaded.Put(h.Named("Plain") with { Name = "Plain dark" });
        h.ViewModel.OnLibraryChanged();
        Assert.Equal("Plain dark", h.ViewModel.Selected!.Name);
    });

    private void WithSelected(string name, Action test)
    {
        h.ViewModel.Selected = h.ViewModel.Items.Single(r => r.Name == name);
        test();
    }
}
