using System.Net;
using ChurchSlides.App.Settings;

namespace ChurchSlides.App.Tests.Settings;

/// <summary>Settings ▸ This computer ▸ Phone remote (C8.1 decisions 7 and 8; REM-002, REM-003, REM-010).</summary>
public sealed class RemoteSettingsTests : IDisposable
{
    private readonly SettingsHarness h = new();

    private SettingsViewModel Vm => h.Vm;

    public void Dispose() => h.Dispose();

    [Fact]
    public void REM_002_remote_off_by_default()
    {
        Assert.False(Vm.RemoteEnabled);
        Assert.Equal(8088, Vm.RemotePort);
        Assert.False(Vm.RegenerateTokenCommand.CanExecute(null)); // no token yet
        Assert.Equal("Off", Vm.RemoteStatusText);
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void REM_003_first_enable_creates_token()
    {
        Vm.RemoteEnabled = true;
        Assert.True(Vm.IsDirty);

        Assert.True(Vm.Save());

        var saved = h.LocalStore.Load();
        Assert.True(saved.RemoteEnabled);
        Assert.Equal(22, saved.RemoteToken!.Length);
        Assert.Equal(saved, Assert.Single(h.Remote.Applied));
        Assert.Equal(h.LibraryFolder, saved.LibraryPath);
        Assert.False(Vm.IsDirty);

        Vm.RemoteEnabled = false; // off and on again keeps the token: phones needn't scan again
        Assert.True(Vm.Save());
        Vm.RemoteEnabled = true;
        Assert.True(Vm.Save());
        Assert.Equal(saved.RemoteToken, h.LocalStore.Load().RemoteToken);
        Assert.Equal([true, false, true], h.Remote.Applied.Select(a => a.RemoteEnabled));
    }

    [Fact]
    public void REM_003_regenerate_asks_and_changes_token()
    {
        Vm.RemoteEnabled = true;
        Vm.Save();
        var old = h.LocalStore.Load().RemoteToken;
        Assert.True(Vm.RegenerateTokenCommand.CanExecute(null));

        h.Prompts.Confirms.Enqueue(false);
        Vm.RegenerateTokenCommand.Execute(null);
        Assert.Contains("Phones will need to scan the new code.", h.Prompts.Asked[^1]);
        Assert.False(Vm.IsDirty);

        h.Prompts.Confirms.Enqueue(true);
        Vm.RegenerateTokenCommand.Execute(null);
        Assert.True(Vm.IsDirty);
        Assert.True(Vm.Save());

        var now = h.LocalStore.Load().RemoteToken;
        Assert.NotEqual(old, now);
        Assert.Equal(now, h.Remote.Applied[^1].RemoteToken);
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void REM_002_port_is_saved_and_checked()
    {
        Vm.RemoteEnabled = true;
        Vm.RemotePort = 80;
        Assert.False(Vm.Save());
        Assert.Equal("The port must be a number from 1024 to 65535.", Assert.Single(h.Prompts.Errors));
        Assert.Empty(h.Remote.Applied);

        Vm.RemotePort = 9000;
        Assert.True(Vm.Save());
        Assert.Equal(9000, h.LocalStore.Load().RemotePort);
        Assert.Equal(9000, h.Remote.Applied[^1].RemotePort);
    }

    [Fact]
    public void REM_012_app_password_is_saved_as_typed_and_empty_means_none()
    {
        Assert.Equal("", Vm.RemoteAppPassword);
        Vm.RemoteEnabled = true;
        Vm.RemoteAppPassword = " a "; // no rules: any password is accepted as chosen
        Assert.True(Vm.Save());
        var saved = h.LocalStore.Load();
        Assert.Equal(" a ", saved.RemoteAppPassword);
        Assert.Equal(saved, h.Remote.Applied[^1]);

        Vm.RemoteAppPassword = "";
        Assert.True(Vm.IsDirty);
        Assert.True(Vm.Save());
        Assert.Null(h.LocalStore.Load().RemoteAppPassword);
        Assert.Null(h.Remote.Applied[^1].RemoteAppPassword);
        Assert.Equal(saved.RemoteToken, h.LocalStore.Load().RemoteToken); // phones needn't scan again
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void REM_010_note_shows_once()
    {
        Vm.RemoteEnabled = true;
        Vm.Save();

        var note = Assert.Single(h.Prompts.Notes);
        Assert.Contains("private network", note);
        Assert.True(h.LocalStore.Load().RemoteNoteShown);

        Vm.RemoteEnabled = false;
        Vm.Save();
        Vm.RemoteEnabled = true;
        Vm.Save();
        Assert.Single(h.Prompts.Notes);
    }

    [Fact]
    public void REM_002_other_saves_leave_the_remote_alone()
    {
        Vm.OutputDisplay = Vm.DisplayChoices[1];
        Assert.True(Vm.Save());

        Assert.Empty(h.Remote.Applied);
        Assert.Empty(h.Prompts.Notes);
    }

    [Fact]
    public void REM_002_status_line_texts()
    {
        var changed = new List<string?>();
        Vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        h.Remote.Set(new RemoteStatus(RemoteRunState.Running, 8088, IPAddress.Parse("192.168.1.20")));
        Vm.OnRemoteStatusChanged();

        Assert.Contains(nameof(SettingsViewModel.RemoteStatusText), changed);
        Assert.Equal("Running: http://192.168.1.20:8088", Vm.RemoteStatusText);
        Assert.Equal("Port 8088 is in use by another program. Choose another port.", new RemoteStatus(RemoteRunState.PortInUse, 8088).Text);
        Assert.Equal("Running on port 8088. No network found.", new RemoteStatus(RemoteRunState.Running, 8088).Text);
        Assert.Equal("Off", RemoteStatus.Off.Text);
    }
}
