using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.App.Editing;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Settings;

/// <summary>Settings ▸ Projectors (PRJ-001; C11.5 decisions 8 to 10): two rows, saved with the rest of settings.json.
/// Observable though nothing in it changes: WPF keeps a plain object it binds through, and with it the closed window's view-model (PLT-005).</summary>
public sealed class SettingsProjectorsViewModel : ObservableObject
{
    public const string SamePortText = "Both projectors have the same port. Choose another one for one of them.";

    public SettingsProjectorsViewModel(IProjectorSwitch projectors, Func<IReadOnlyList<string>> serialPorts, Action changed)
    {
        var ports = serialPorts();
        Rows = [new(projectors, ports, changed), new(projectors, ports, changed)];
    }

    public IReadOnlyList<SettingsProjectorRow> Rows { get; }

    public SettingsProjectorRow First => Rows[0];
    public SettingsProjectorRow Second => Rows[1];

    public bool IsDirty => Rows.Any(r => r.IsDirty);

    /// <summary>Why these settings can't be saved, or null.</summary>
    public string? Refusal => First.Port.Value is { } port && string.Equals(port, Second.Port.Value, StringComparison.OrdinalIgnoreCase) ? SamePortText : null;

    public void Load(LocalSettings local)
    {
        First.Load(local.Projector1);
        Second.Load(local.Projector2);
    }

    /// <summary>A projector's state changed: the state lines follow.</summary>
    public void OnStatusChanged()
    {
        foreach (var row in Rows)
            row.Refresh();
    }
}

public sealed class SettingsProjectorRow : ObservableObject
{
    private readonly IProjectorSwitch projectors;
    private readonly IReadOnlyList<string> ports;
    private readonly Action changed;
    private ProjectorSettings saved = new("");
    private string name = "";
    private EditorChoice<string?> port = new(null, "None");
    private IReadOnlyList<EditorChoice<string?>> portChoices = [];

    internal SettingsProjectorRow(IProjectorSwitch projectors, IReadOnlyList<string> ports, Action changed)
    {
        this.projectors = projectors;
        this.ports = ports;
        this.changed = changed;
        TestCommand = new RelayCommand(() => projectors.Test(saved.Port!), () => saved.Port is not null && !IsDirty);
    }

    /// <summary>Asks for the state now and blanks a projector that is on for 3 seconds (decision 9).</summary>
    public IRelayCommand TestCommand { get; }

    /// <summary>Why Test is gray.</summary>
    public string? TestTip => IsDirty ? SettingsViewModel.SaveFirstText : saved.Port is null ? "Choose a port first" : null;

    public string Name
    {
        get => name;
        set
        {
            if (SetProperty(ref name, value ?? "")) OnEdited();
        }
    }

    public EditorChoice<string?> Port
    {
        get => port;
        set
        {
            if (value is not null && SetProperty(ref port, value)) OnEdited();
        }
    }

    /// <summary>None, this computer's ports, and a saved port that is missing now.</summary>
    public IReadOnlyList<EditorChoice<string?>> PortChoices
    {
        get => portChoices;
        private set => SetProperty(ref portChoices, value);
    }

    /// <summary>The saved port's projector, live.</summary>
    public string StateText => saved.Port is { } p && projectors.StatusOf(p) is { } status ? Describe(status) : "Not set up";

    /// <summary>The settings as they stand here. An empty name keeps the saved one.</summary>
    public ProjectorSettings Edited => new(name.Trim() is { Length: > 0 } typed ? typed : saved.Name, port.Value);

    public bool IsDirty => Edited != saved;

    internal void Load(ProjectorSettings settings)
    {
        saved = settings;
        name = settings.Name;
        var choices = new List<EditorChoice<string?>> { new(null, "None") };
        choices.AddRange(ports.Select(p => new EditorChoice<string?>(p, p)));
        if (settings.Port is { } missing && !ports.Contains(missing, StringComparer.OrdinalIgnoreCase))
            choices.Add(new(missing, $"{missing} (not connected)"));
        PortChoices = choices;
        port = choices.First(c => string.Equals(c.Value, settings.Port, StringComparison.OrdinalIgnoreCase));
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Port));
        Refresh();
    }

    internal void Refresh()
    {
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(TestTip));
        TestCommand.NotifyCanExecuteChanged();
    }

    private void OnEdited()
    {
        Refresh();
        changed();
    }

    private static string Describe(ProjectorStatus status) => status.State switch
    {
        ProjectorState.Connecting => "Connecting…",
        ProjectorState.Off => "Off",
        ProjectorState.WarmingUp => "Warming up…",
        ProjectorState.On => "On",
        ProjectorState.Blank => "Blank",
        ProjectorState.CoolingDown => "Cooling down…",
        _ => $"Problem: {status.Problem}",
    };
}
