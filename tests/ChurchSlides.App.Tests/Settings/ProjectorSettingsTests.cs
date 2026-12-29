using ChurchSlides.App.Settings;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Tests.Settings;

/// <summary>Settings ▸ Projectors (PRJ-001; C11.5 decisions 8 and 9).</summary>
public sealed class ProjectorSettingsTests : IDisposable
{
    private readonly SettingsHarness h = new();

    private SettingsViewModel Vm => h.Vm;
    private SettingsProjectorRow Front => Vm.Projectors.First;
    private SettingsProjectorRow Rear => Vm.Projectors.Second;

    public void Dispose() => h.Dispose();

    private static void Choose(SettingsProjectorRow row, string? port) => row.Port = row.PortChoices.Single(c => c.Value == port);

    [Fact]
    public void PRJ_001_none_is_set_up_at_first()
    {
        Assert.Equal(["Front", "Rear"], Vm.Projectors.Rows.Select(r => r.Name));
        Assert.Equal(["None", "COM3", "COM7", "COM12"], Front.PortChoices.Select(c => c.Name));
        Assert.Null(Front.Port.Value);
        Assert.Equal("Not set up", Front.StateText);
        Assert.False(Front.TestCommand.CanExecute(null));
        Assert.Equal("Choose a port first", Front.TestTip);
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void PRJ_001_ports_and_names_are_saved_for_this_computer_and_connected()
    {
        Choose(Front, "COM7");
        Rear.Name = " Balcony ";
        Assert.True(Vm.IsDirty);
        Assert.True(Vm.SaveCommand.CanExecute(null));

        Assert.True(Vm.Save());

        var saved = h.LocalStore.Load();
        Assert.Equal(new ProjectorSettings("Front", "COM7"), saved.Projector1);
        Assert.Equal(new ProjectorSettings("Balcony"), saved.Projector2);
        Assert.Equal(saved, Assert.Single(h.Projectors.Applied));
        Assert.Equal("Balcony", Rear.Name);
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void PRJ_001_the_title_and_the_save_button_follow_a_save()
    {
        Choose(Front, "COM7");
        var (title, canSave) = ("", true);
        Vm.PropertyChanged += (_, e) => title = e.PropertyName == nameof(SettingsViewModel.Title) ? Vm.Title : title;
        Vm.SaveCommand.CanExecuteChanged += (_, _) => canSave = Vm.SaveCommand.CanExecute(null);

        Vm.Save();

        Assert.Equal("Settings", title);
        Assert.False(canSave);
    }

    [Fact]
    public void PRJ_001_the_same_port_twice_is_refused()
    {
        Choose(Front, "COM7");
        Choose(Rear, "COM7");

        Assert.False(Vm.Save());

        Assert.Equal(SettingsProjectorsViewModel.SamePortText, Assert.Single(h.Prompts.Errors));
        Assert.Null(h.LocalStore.Load().Projector1.Port);
        Assert.Empty(h.Projectors.Applied);
    }

    [Fact]
    public void PRJ_001_a_saved_port_that_is_missing_stays_listed()
    {
        h.LocalStore.Save(h.LocalStore.Load() with { Projector2 = new("Rear", "COM9") });

        Assert.Equal("COM9 (not connected)", Rear.Port.Name);
        Assert.False(Vm.IsDirty);
        Assert.DoesNotContain(Front.PortChoices, c => c.Value == "COM9");
    }

    [Fact]
    public void PRJ_001_test_needs_saved_settings()
    {
        Choose(Front, "COM7");
        Assert.False(Front.TestCommand.CanExecute(null));
        Assert.Equal("Save the settings first", Front.TestTip);

        Vm.Save();
        Assert.Null(Front.TestTip);
        Front.TestCommand.Execute(null);

        Assert.Equal(["COM7"], h.Projectors.Tested);
    }

    [Theory]
    [InlineData(ProjectorState.Connecting, "Connecting…")]
    [InlineData(ProjectorState.Off, "Off")]
    [InlineData(ProjectorState.WarmingUp, "Warming up…")]
    [InlineData(ProjectorState.On, "On")]
    [InlineData(ProjectorState.Blank, "Blank")]
    [InlineData(ProjectorState.CoolingDown, "Cooling down…")]
    public void PRJ_002_the_state_line_follows_the_projector(ProjectorState state, string text)
    {
        Choose(Front, "COM7");
        Vm.Save();
        var changed = new List<string?>();
        Front.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        h.Projectors.Statuses["COM7"] = new(state);
        Vm.Projectors.OnStatusChanged();

        Assert.Contains(nameof(SettingsProjectorRow.StateText), changed);
        Assert.Equal(text, Front.StateText);
        h.Projectors.Statuses["COM7"] = new(ProjectorState.Problem, "COM7 is in use by another program");
        Assert.Equal("Problem: COM7 is in use by another program", Front.StateText);
    }

    [Fact]
    public void PRJ_001_other_saves_leave_the_projectors_alone()
    {
        Vm.OutputDisplay = Vm.DisplayChoices[1];
        Assert.True(Vm.Save());

        Assert.Empty(h.Projectors.Applied);
    }
}
