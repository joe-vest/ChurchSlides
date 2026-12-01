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
        h.Prompts.Names.Enqueue(new ServiceNameAnswer("Evening Service", new DateOnly(2026, 12, 6)));

        Vm.NewCommand.Execute(null);

        Assert.Equal(("", new DateOnly(2026, 12, 6)), h.Prompts.LastPreset);
        var created = h.Loaded.Services.Single(s => s.Name == "Evening Service");
        Assert.Empty(h.OnDisk(created.Id).Items);
        Assert.Equal(created.Id, Vm.Selected?.Id);
        Assert.Equal([created.Id], h.Opened);
    }

    [Fact]
    public void SVC_003_new_on_a_sunday_presets_today_and_cancel_does_nothing()
    {
        h.Clock.Now = new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero);
        h.Prompts.Names.Enqueue(null);

        Vm.NewCommand.Execute(null);

        Assert.Equal(new DateOnly(2026, 12, 13), h.Prompts.LastPreset?.Date);
        Assert.Single(h.Loaded.Services);
        Assert.Empty(h.Opened);
    }

    [Fact]
    public void SVC_003_an_empty_name_is_refused_with_the_reason()
    {
        h.Prompts.Names.Enqueue(new ServiceNameAnswer("  ", new DateOnly(2026, 12, 6)));

        Vm.NewCommand.Execute(null);

        Assert.Equal([ServiceOperations.EmptyNameReason], h.Prompts.Errors);
        Assert.Single(h.Loaded.Services);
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
