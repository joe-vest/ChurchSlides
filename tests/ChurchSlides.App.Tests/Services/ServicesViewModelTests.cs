using ChurchSlides.App.Services;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Services;

/// <summary>The Services window's list and buttons (C2.5b decisions 3-5; SVC-003, SVC-004, LIB-013).</summary>
public sealed class ServicesViewModelTests : IDisposable
{
    private readonly ServicesHarness h = new();

    private ServicesViewModel Vm => h.ViewModel;

    public void Dispose() => h.Dispose();

    [Fact]
    public void SVC_004_services_are_listed_newest_first_with_day_date_and_name()
    {
        h.Operations.Create("Advent Carols", new DateOnly(2026, 12, 20));
        h.Operations.Create("Harvest", new DateOnly(2026, 10, 4));

        Assert.Equal(["Sun 20 Dec 2026  Advent Carols", "Sun 6 Dec 2026  Sunday Service", "Sun 4 Oct 2026  Harvest"], Vm.Services.Select(s => s.Label));
    }

    [Fact]
    public void SVC_003_new_presets_the_coming_sunday_saves_an_empty_service_selects_and_opens_it()
    {
        h.Prompts.NewServices.Enqueue(new NewServiceAnswer("Evening Service", new DateOnly(2026, 12, 6), null));

        Vm.NewCommand.Execute(null);

        Assert.Equal(("", new DateOnly(2026, 12, 6)), (h.Prompts.LastNew!.Value.Name, h.Prompts.LastNew.Value.Date));
        var created = h.Loaded.Services.Single(s => s.Name == "Evening Service");
        Assert.Empty(h.OnDisk(created.Id).Items);
        Assert.Equal(created.Id, Vm.Selected?.Id);
        Assert.Equal([created.Id], h.Opened);
    }

    [Fact]
    public void SVC_003_new_on_a_sunday_presets_the_next_sunday_and_cancel_does_nothing()
    {
        h.Clock.Now = new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero);
        h.Prompts.NewServices.Enqueue(null);

        Vm.NewCommand.Execute(null);

        Assert.Equal(new DateOnly(2026, 12, 20), h.Prompts.LastNew?.Date);
        Assert.Single(h.Loaded.Services);
        Assert.Empty(h.Opened);
    }

    [Fact]
    public void SVC_003_an_empty_name_is_refused_with_the_reason()
    {
        h.Prompts.NewServices.Enqueue(new NewServiceAnswer("  ", new DateOnly(2026, 12, 6), null));

        Vm.NewCommand.Execute(null);

        Assert.Equal([ServiceOperations.EmptyNameReason], h.Prompts.Errors);
        Assert.Single(h.Loaded.Services);
    }

    [Fact]
    public void SVC_003_new_offers_blank_and_each_service_template()
    {
        h.Prompts.NewServices.Enqueue(null);

        Vm.NewCommand.Execute(null);

        Assert.Equal(["Sunday Morning"], h.Prompts.LastNew!.Value.Templates.Select(t => t.Name));
        Assert.Null(h.Prompts.LastNew.Value.StartFrom); // the sample Service was not made from a template: Blank
        Assert.Equal("", h.Prompts.LastNew.Value.Name);
    }

    [Fact]
    public void SVC_003_new_presets_the_template_of_the_newest_service_and_its_name()
    {
        h.Operations.CreateFromTemplate(SampleLibrary.ServiceTemplateId, "Advent", new DateOnly(2026, 12, 20));
        h.Prompts.NewServices.Enqueue(null);

        Vm.NewCommand.Execute(null);

        Assert.Equal(SampleLibrary.ServiceTemplateId, h.Prompts.LastNew!.Value.StartFrom);
        Assert.Equal("Sunday Morning", h.Prompts.LastNew.Value.Name);
    }

    [Fact]
    public void SVC_003_new_from_a_service_template_saves_the_service_with_its_placeholders_and_opens_it()
    {
        h.Prompts.NewServices.Enqueue(new NewServiceAnswer("Sunday Morning", new DateOnly(2026, 12, 13), SampleLibrary.ServiceTemplateId));

        Vm.NewCommand.Execute(null);

        var created = h.Loaded.Services.Single(s => s.Date == new DateOnly(2026, 12, 13));
        Assert.Equal(SampleLibrary.ServiceTemplateId, created.CreatedFromServiceTemplateId);
        Assert.Contains(h.OnDisk(created.Id).Items, i => i is PlaceholderItem { Placeholder.Label: "Opening song" });
        Assert.Equal(created.Id, Vm.Selected?.Id);
        Assert.Equal([created.Id], h.Opened);
    }

    [Fact]
    public void SVC_003_template_rename_and_delete_with_confirm()
    {
        Assert.Equal(["Sunday Morning"], Vm.ServiceTemplates.Select(t => t.Name));
        Assert.Equal("Sunday Morning", Vm.SelectedTemplate?.Name);

        h.Prompts.Texts.Enqueue("Weekly");
        Vm.RenameTemplateCommand.Execute(null);
        Assert.Equal(["Weekly"], Vm.ServiceTemplates.Select(t => t.Name));
        Assert.Equal("Weekly", h.Library.ServiceTemplates.Load(SampleLibrary.ServiceTemplateId)!.Result.Value!.Name);

        h.Operations.CreateFromTemplate(SampleLibrary.ServiceTemplateId, "Made from it", new DateOnly(2026, 12, 20));
        h.Prompts.Confirms.Enqueue(false);
        Vm.DeleteTemplateCommand.Execute(null);
        Assert.Single(Vm.ServiceTemplates);

        h.Prompts.Confirms.Enqueue(true);
        Vm.DeleteTemplateCommand.Execute(null);
        Assert.Empty(Vm.ServiceTemplates);
        Assert.False(Vm.DeleteTemplateCommand.CanExecute(null));
        Assert.Contains(h.Loaded.Services, s => s.Name == "Made from it"); // Services made from it are kept
    }

    [Fact]
    public void SVC_003_duplicate_presets_the_name_and_the_next_sunday_and_selects_the_copy_without_opening_it()
    {
        h.Prompts.Names.Enqueue(new ServiceNameAnswer("Sunday Service", new DateOnly(2026, 12, 13)));

        Vm.DuplicateCommand.Execute(null);

        Assert.Equal(("Sunday Service", new DateOnly(2026, 12, 13)), h.Prompts.LastPreset);
        var copy = h.Loaded.Services.Single(s => s.Date == new DateOnly(2026, 12, 13));
        var original = h.OnDisk(SampleLibrary.ServiceId);
        Assert.Equal(original.Items.Length, copy.Items.Length);
        Assert.Empty(copy.Items.Select(i => i.Id).Intersect(original.Items.Select(i => i.Id)));
        Assert.Equal(ServiceMode.Rehearse, h.Library.ServiceStates.Load(copy.Id).State.Mode);
        Assert.Equal(copy.Id, Vm.Selected?.Id);
        Assert.Equal("Sun 13 Dec 2026  Sunday Service", Vm.Services[0].Label);
        Assert.Empty(h.Opened);
    }

    [Fact]
    public void SVC_003_LIB_013_delete_confirms_then_removes_the_service_and_does_nothing_on_cancel()
    {
        h.Prompts.Confirms.Enqueue(false);
        Vm.DeleteCommand.Execute(null);
        Assert.Contains("Delete \"Sunday Service\" (Sun 6 Dec 2026)?", h.Prompts.Asked[0]);
        Assert.Single(h.Loaded.Services);

        h.Prompts.Confirms.Enqueue(true);
        Vm.DeleteCommand.Execute(null);

        Assert.Empty(h.Loaded.Services);
        Assert.Null(h.Library.Services.Load(SampleLibrary.ServiceId));
        Assert.Empty(Vm.Services);
        Assert.Null(Vm.Selected);
        Assert.False(Vm.DeleteCommand.CanExecute(null));
        Assert.False(Vm.EditCommand.CanExecute(null));
        Assert.False(Vm.DuplicateCommand.CanExecute(null));
        Assert.True(Vm.NewCommand.CanExecute(null));
    }

    [Fact]
    public void SVC_003_delete_is_refused_while_presenting_without_asking()
    {
        h.Presenting.Add(SampleLibrary.ServiceId);

        Vm.DeleteCommand.Execute(null);

        Assert.Equal([ServiceOperations.PresentingReason], h.Prompts.Errors);
        Assert.Empty(h.Prompts.Asked);
        Assert.Single(h.Loaded.Services);
    }

    [Fact]
    public void SVC_003_delete_is_refused_while_open_in_an_editor_which_comes_forward()
    {
        h.OpenInEditor.Add(SampleLibrary.ServiceId);

        Vm.DeleteCommand.Execute(null);

        Assert.Equal([ServiceOperations.OpenInEditorReason], h.Prompts.Errors);
        Assert.Equal([SampleLibrary.ServiceId], h.Opened);
        Assert.Single(h.Loaded.Services);
    }

    [Fact]
    public void SVC_001_edit_opens_the_selected_service()
    {
        Vm.EditCommand.Execute(null);
        Assert.Equal([SampleLibrary.ServiceId], h.Opened);
    }

    [Fact]
    public void SVC_004_a_rename_saved_in_the_editor_shows_in_the_list()
    {
        var editor = h.Edit();
        editor.Name = "Morning Worship";
        Assert.True(editor.Save());

        Assert.Equal("Sun 6 Dec 2026  Morning Worship", Vm.Selected?.Label);
    }
}
