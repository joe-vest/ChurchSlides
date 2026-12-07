using ChurchSlides.App.Services;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Text;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Services;

/// <summary>
/// Placeholders and Service Templates in the Service editor (C3.3b decisions 8-10, 3-5). Sample Service items: 3 a
/// Placeholder "Response song" (Category Worship), 4 a missing Show; Service Template "Sunday Morning".
/// </summary>
public sealed class ServicePlaceholderTests : IDisposable
{
    private const int ResponseSong = 4;

    private readonly ServicesHarness h = new();

    public void Dispose() => h.Dispose();

    private Id<Category> CategoryNamed(string name) => h.Loaded.Categories.Single(c => c.Name == name).Id;

    private static RichText Text(string text) => new() { Paragraphs = [new Paragraph { Inlines = [new TextRun { Text = text }] }] };

    /// <summary>A new Service from the template, opened in an editor.</summary>
    private ServiceEditorViewModel FromTemplate()
    {
        var made = Assert.IsType<ServiceResult.Done>(h.Operations.CreateFromTemplate(SampleLibrary.ServiceTemplateId, "Sunday Morning", new DateOnly(2026, 12, 13)));
        return h.Edit(made.ServiceId);
    }

    [Fact]
    public void SVC_002_add_placeholder_inserts_after_the_selection_as_one_undo_step()
    {
        var vm = h.Edit();
        vm.ItemIndex = 1;
        h.Prompts.Placeholders.Enqueue(new PlaceholderSpec { Label = "  Offering song ", KindFilter = ShowKind.Song });

        vm.AddPlaceholder();

        var added = Assert.IsType<PlaceholderItem>(vm.Service.Items[2]);
        Assert.Equal("Offering song", added.Placeholder.Label);
        Assert.Equal(ShowKind.Song, added.Placeholder.KindFilter);
        Assert.Equal(2, vm.ItemIndex);
        Assert.Equal("Empty Placeholder", vm.Items[2].Status);
        Assert.True(vm.IsDirty);

        vm.Undo();
        Assert.Equal(12, vm.Service.Items.Length);
        vm.Redo();
        Assert.IsType<PlaceholderItem>(vm.Service.Items[2]);
    }

    [Fact]
    public void SVC_002_NewShowForService_without_a_Placeholder_inserts_New_Show_after_the_selection()
    {
        var vm = h.Edit();
        vm.ItemIndex = 1;

        vm.NewShowForService();

        var added = Assert.IsType<ShowCopyItem>(vm.Service.Items[2]);
        Assert.Null(added.OriginShowId);
        Assert.Null(added.FilledFrom);
        Assert.Equal("New Show", added.LocalShow.Title);
        Assert.Single(added.LocalShow.Slides);
        Assert.Equal(2, vm.ItemIndex);
        Assert.Single(vm.Slides);
        Assert.True(vm.CanEditSlides);
        Assert.False(vm.CanRevert);
        Assert.Equal(ServiceItemRow.ServiceOnlyNote, vm.Items[2].CopyNote);

        Assert.True(vm.Save());
        Assert.IsType<ShowCopyItem>(h.OnDisk(vm.ServiceId).Items[2]);

        vm.Undo();
        Assert.Equal(12, vm.Service.Items.Length);
    }

    [Fact]
    public void SVC_036_NewShowForService_fills_the_selected_Placeholder_in_place_as_one_undo_step()
    {
        var vm = h.Edit();
        vm.ItemIndex = ResponseSong;
        var placeholder = Assert.IsType<PlaceholderItem>(vm.Service.Items[ResponseSong]);

        vm.NewShowForService();

        var filled = Assert.IsType<ShowCopyItem>(vm.Service.Items[ResponseSong]);
        Assert.Equal(placeholder.Id, filled.Id);
        Assert.Equal(placeholder.Placeholder, filled.FilledFrom);
        Assert.Equal("Response song", filled.LocalShow.Title);
        Assert.Equal(CategoryNamed("Worship"), filled.LocalShow.CategoryId);
        Assert.Null(filled.OriginShowId);
        Assert.Equal(12, vm.Service.Items.Length);
        Assert.Equal(ResponseSong, vm.ItemIndex);
        Assert.Equal("for Response song", vm.Items[ResponseSong].FillsNote);
        Assert.Equal(ServiceItemRow.ServiceOnlyNote, vm.Items[ResponseSong].CopyNote);
        Assert.True(vm.CanEditSlides);
        Assert.False(vm.CanRevert);
        Assert.True(vm.CanClear);
        Assert.False(vm.IsFilling);

        vm.Undo();
        Assert.Equal(placeholder, vm.Service.Items[ResponseSong]);
        Assert.True(vm.IsFilling);
    }

    [Fact]
    public void SVC_036_fill_panel_button_shows_only_while_filling()
    {
        var vm = h.Edit();
        vm.ItemIndex = 0;
        Assert.False(vm.IsFilling);

        vm.ItemIndex = ResponseSong;

        Assert.True(vm.IsFilling);
        Assert.Equal("Fills \"Response song\" with an empty Show for this Service only", vm.NewShowFillToolTip);
    }

    [Fact]
    public void SVC_036_Clear_on_a_new_Show_asks_with_its_title_and_Cancel_keeps_it()
    {
        var vm = FromTemplate();
        var index = vm.Service.Items.ToList().FindIndex(i => i is PlaceholderItem { Placeholder.Label: "Sermon" });
        vm.ItemIndex = index;
        vm.NewShowForService();

        h.Prompts.Confirms.Enqueue(false);
        vm.ClearToPlaceholder();
        Assert.IsType<ShowCopyItem>(vm.Service.Items[index]);
        Assert.Equal("\"Sermon\" exists only in this Service. If you clear to placeholder, its slides will be lost.", h.Prompts.Asked[^1]);

        h.Prompts.Confirms.Enqueue(true);
        vm.ClearToPlaceholder();
        Assert.Equal("Sermon", Assert.IsType<PlaceholderItem>(vm.Service.Items[index]).Placeholder.Label);
    }

    [Fact]
    public void SVC_002_add_placeholder_cancel_and_an_empty_label_change_nothing()
    {
        var vm = h.Edit();
        h.Prompts.Placeholders.Enqueue(null);
        vm.AddPlaceholder();
        h.Prompts.Placeholders.Enqueue(new PlaceholderSpec { Label = "   " });
        vm.AddPlaceholder();

        Assert.Equal(12, vm.Service.Items.Length);
        Assert.Equal(["A Placeholder needs a label."], h.Prompts.Errors);
        Assert.False(vm.IsDirty);
    }

    [Fact]
    public void SVC_031_edit_placeholder_keeps_the_item_and_changes_label_and_filters()
    {
        var vm = h.Edit();
        vm.ItemIndex = ResponseSong;
        var id = vm.Service.Items[ResponseSong].Id;
        h.Prompts.Placeholders.Enqueue(new PlaceholderSpec { Label = "Closing song", CategoryFilter = CategoryNamed("Hymns") });

        vm.EditPlaceholder();

        var edited = Assert.IsType<PlaceholderItem>(vm.Service.Items[ResponseSong]);
        Assert.Equal(id, edited.Id);
        Assert.Equal("Closing song", edited.Placeholder.Label);
        Assert.Equal("Fill \"Closing song\"", vm.Search.FillLine);
    }

    [Fact]
    public void SVC_031_selecting_a_placeholder_presets_and_locks_its_filters()
    {
        var vm = h.Edit();
        vm.Search.Text = "grace";
        vm.ItemIndex = ResponseSong;

        Assert.True(vm.IsFilling);
        Assert.Equal("Fill", vm.AddButtonText);
        Assert.Equal("Fill \"Response song\"", vm.Search.FillLine);
        Assert.Equal("", vm.Search.Text);
        Assert.Equal(CategoryNamed("Worship"), vm.Search.Category.Id);
        Assert.False(vm.Search.CanChangeCategory);
        Assert.Null(vm.Search.Kind.Kind);
        Assert.True(vm.Search.CanChangeKind); // a filter left at Any stays changeable
    }

    [Fact]
    public void SVC_032_a_category_placeholder_lists_only_that_category()
    {
        var vm = FromTemplate();
        vm.ItemIndex = vm.Service.Items.ToList().FindIndex(i => i is PlaceholderItem { Placeholder.Label: "Communion liturgy" });

        Assert.Equal(["Communion liturgy A", "Communion liturgy B"], vm.Search.Results.Select(r => r.Title).Order());
    }

    [Fact]
    public void SVC_031_a_kind_placeholder_locks_the_kind_and_leaves_the_category_free()
    {
        var vm = FromTemplate();
        vm.ItemIndex = vm.Service.Items.ToList().FindIndex(i => i is PlaceholderItem { Placeholder.Label: "Opening song" });

        Assert.Equal(ShowKind.Song, vm.Search.Kind.Kind);
        Assert.False(vm.Search.CanChangeKind);
        Assert.True(vm.Search.CanChangeCategory);
        Assert.All(vm.Search.Results, r => Assert.Equal("Song", r.Kind));
    }

    [Fact]
    public void SVC_031_fill_replaces_the_placeholder_in_place_as_one_undo_step()
    {
        var vm = h.Edit();
        vm.ItemIndex = ResponseSong;
        var id = vm.Service.Items[ResponseSong].Id;
        var song = h.ShowTitled("Morning Light");
        vm.Search.Text = "morning";
        Assert.Equal(song.Id, vm.Search.Selected?.ShowId);

        vm.AddSelectedShow();

        var filled = Assert.IsType<ShowReferenceItem>(vm.Service.Items[ResponseSong]);
        Assert.Equal(id, filled.Id);
        Assert.Equal(song.Id, filled.ShowId);
        Assert.Equal("Response song", filled.FilledFrom?.Label);
        Assert.Equal(12, vm.Service.Items.Length);
        Assert.Equal(ResponseSong, vm.ItemIndex);
        Assert.Equal("Morning Light", vm.Items[ResponseSong].Title);
        Assert.Equal("for Response song", vm.Items[ResponseSong].FillsNote);
        Assert.False(vm.IsFilling);

        vm.Undo();
        Assert.IsType<PlaceholderItem>(vm.Service.Items[ResponseSong]);
        Assert.True(vm.IsFilling);
    }

    [Fact]
    public void SVC_031_selecting_another_item_restores_the_search()
    {
        var vm = h.Edit();
        vm.Search.Text = "light";
        vm.Search.Kind = vm.Search.Kinds[1];
        vm.ItemIndex = ResponseSong;
        Assert.Equal("", vm.Search.Text);

        vm.ItemIndex = 0;

        Assert.Null(vm.Search.FillLine);
        Assert.Equal("light", vm.Search.Text);
        Assert.Equal(ShowKind.Song, vm.Search.Kind.Kind);
        Assert.Null(vm.Search.Category.Id);
        Assert.True(vm.Search.CanChangeCategory);
        Assert.Equal("Add", vm.AddButtonText);
    }

    [Fact]
    public void SVC_031_a_placeholder_whose_category_was_deleted_treats_it_as_any_and_says_so()
    {
        var vm = h.Edit();
        vm.ItemIndex = ResponseSong;
        h.Prompts.Placeholders.Enqueue(new PlaceholderSpec { Label = "Old", CategoryFilter = Id<Category>.New() });
        vm.EditPlaceholder();

        Assert.Equal("Fill \"Old\" (its Category was deleted)", vm.Search.FillLine);
        Assert.Null(vm.Search.Category.Id);
        Assert.True(vm.Search.CanChangeCategory);
    }

    [Fact]
    public void SVC_033_Clear_on_a_Show_Reference_does_not_ask_and_gives_the_slot_back_with_the_same_id()
    {
        var vm = h.Edit();
        vm.ItemIndex = ResponseSong;
        vm.Search.Text = "morning";
        vm.AddSelectedShow();
        var id = vm.Service.Items[ResponseSong].Id;
        Assert.True(vm.CanClear);

        vm.ClearToPlaceholder();

        var cleared = Assert.IsType<PlaceholderItem>(vm.Service.Items[ResponseSong]);
        Assert.Equal(id, cleared.Id);
        Assert.Equal("Response song", cleared.Placeholder.Label);
        Assert.Empty(h.Prompts.Asked); // a reference needs no confirmation
        Assert.False(vm.CanClear);
    }

    [Fact]
    public void SVC_033_clear_on_a_show_copy_asks_first_and_cancel_keeps_the_copy()
    {
        var vm = FromTemplate();
        var index = vm.Service.Items.ToList().FindIndex(i => i is PlaceholderItem { Placeholder.Label: "Communion liturgy" });
        vm.ItemIndex = index;
        vm.AddSelectedShow();
        var copy = h.EditCopy(vm, index);
        copy.SetText(Text("Our own words"), 13, 13);
        ((ServiceShowCopyTarget)copy.Target).Close();
        var forked = Assert.IsType<ShowCopyItem>(vm.Service.Items[index]);
        Assert.Equal("Communion liturgy", forked.FilledFrom?.Label);

        h.Prompts.Confirms.Enqueue(false);
        vm.ClearToPlaceholder();
        Assert.IsType<ShowCopyItem>(vm.Service.Items[index]);
        Assert.Contains("If you clear to placeholder, you will lose the changes you made to these slides.", h.Prompts.Asked[^1]);

        h.Prompts.Confirms.Enqueue(true);
        vm.ClearToPlaceholder();
        Assert.IsType<PlaceholderItem>(vm.Service.Items[index]);
    }

    [Fact]
    public void SVC_033_clear_is_refused_while_the_copy_is_open()
    {
        var vm = FromTemplate();
        var index = vm.Service.Items.ToList().FindIndex(i => i is PlaceholderItem { Placeholder.Label: "Communion liturgy" });
        vm.ItemIndex = index;
        vm.AddSelectedShow();
        h.EditCopy(vm, index);

        Assert.False(vm.CanClear);
        Assert.Equal(ServiceEditorViewModel.CopyOpenReason, vm.ClearToolTip);
        vm.ClearToPlaceholder();
        Assert.IsNotType<PlaceholderItem>(vm.Service.Items[index]);
    }

    [Fact]
    public void SVC_005_save_as_template_lists_left_out_items_presets_the_source_name_and_saves_the_draft()
    {
        var made = Assert.IsType<ServiceResult.Done>(h.Operations.CreateFromTemplate(SampleLibrary.ServiceTemplateId, "This week", new DateOnly(2026, 12, 13)));
        var vm = h.Edit(made.ServiceId);
        vm.SetVariable("preacher", "Pastor Sam");
        h.Prompts.TemplateNames.Enqueue("Evening");

        vm.SaveAsServiceTemplate();

        Assert.Equal("Sunday Morning", h.Prompts.LastTemplateNamePreset); // the template it came from
        Assert.Empty(h.Prompts.LastLeftOut);
        var saved = h.Loaded.ServiceTemplates.Single(t => t.Name == "Evening");
        Assert.Equal(vm.Service.Items.Length, saved.Items.Length);
        Assert.All(saved.Variables, v => Assert.Equal("", v.Value ?? ""));
        Assert.Contains("Saved as Service Template \"Evening\".", vm.Notices);
        Assert.True(vm.IsDirty); // the Service itself is not saved by it
    }

    [Fact]
    public void SVC_005_save_as_template_names_the_items_that_will_be_left_out()
    {
        h.Loaded.Remove(h.ShowTitled("Welcome").Id); // the Welcome copy's catalog Show is gone
        var vm = h.Edit();
        h.Prompts.TemplateNames.Enqueue(null);

        vm.SaveAsServiceTemplate();

        Assert.Equal("Sunday Service", h.Prompts.LastTemplateNamePreset); // not from a template: its own name
        Assert.Single(h.Prompts.LastLeftOut);
        Assert.Equal(LeftOutItem.OriginDeleted, h.Prompts.LastLeftOut[0].Reason);
        Assert.Single(h.Loaded.ServiceTemplates); // cancelled: nothing saved
    }

    [Fact]
    public void SVC_005_save_as_with_an_existing_name_asks_to_replace_and_keeps_the_templates_id()
    {
        var vm = h.Edit();
        var before = h.Loaded.ServiceTemplates.Single().Items.Length;
        h.Prompts.TemplateNames.Enqueue("sunday morning");
        h.Prompts.Confirms.Enqueue(false);

        vm.SaveAsServiceTemplate();

        Assert.Contains("Replace \"sunday morning\"?", h.Prompts.Asked[^1]);
        Assert.Equal("Sunday Morning", h.Loaded.ServiceTemplates.Single().Name);
        Assert.Equal(before, h.Loaded.ServiceTemplates.Single().Items.Length);

        h.Prompts.TemplateNames.Enqueue("sunday morning");
        h.Prompts.Confirms.Enqueue(true);
        vm.SaveAsServiceTemplate();

        var replaced = h.Loaded.ServiceTemplates.Single();
        Assert.Equal(SampleLibrary.ServiceTemplateId, replaced.Id);
        Assert.Equal("sunday morning", replaced.Name);
        Assert.Equal(vm.Service.Items.Length, replaced.Items.Length);
    }
}
