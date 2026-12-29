using ChurchSlides.Engine;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App;

/// <summary>What Settings ▸ Projectors needs of the projectors (C11.5 decisions 8 and 9).</summary>
public interface IProjectorSwitch
{
    /// <summary>The state of the projector on this port, or null when none is connected there.</summary>
    ProjectorStatus? StatusOf(string port);

    /// <summary>Connects and disconnects to match saved settings.</summary>
    void Apply(LocalSettings settings);

    void Test(string port);
}

/// <summary>A projector set up on this computer.</summary>
public sealed record ConnectedProjector(string Name, string Port, IProjector Projector);

/// <summary>
/// The projectors set up on this computer (PRJ-001). With no port chosen nothing is made, so the serial port code never
/// loads (C11.5 decision 7). A projector belongs to its port: swapping the ports of the two keeps both connections. Use on
/// the UI thread, which never waits for a projector (PRJ-005) except up to 2 s when the app closes.
/// </summary>
public sealed class ProjectorControl(Func<string, IProjector>? connect, Action<Action> post) : IProjectorSwitch, IDisposable
{
    private readonly List<Task> closing = [];

    /// <summary>In the order of Settings ▸ Projectors.</summary>
    public IReadOnlyList<ConnectedProjector> Connected { get; private set; } = [];

    /// <summary>A projector's state changed. Raised on the UI thread.</summary>
    public event Action? StatusChanged;

    public ProjectorStatus? StatusOf(string port) => Find(port)?.Status;

    public void Test(string port) => Find(port)?.Test();

    public void Apply(LocalSettings settings)
    {
        if (connect is null)
            return;
        var before = Connected;
        var next = new List<ConnectedProjector>();
        foreach (var wanted in new[] { settings.Projector1, settings.Projector2 })
        {
            if (wanted.Port is not { } port || next.Any(p => IsSame(p.Port, port)))
                continue;
            var projector = Find(port);
            if (projector is null)
            {
                projector = connect(port);
                projector.StatusChanged += OnStatusChanged;
            }
            next.Add(new(wanted.Name, port, projector));
        }
        Connected = next;
        StatusChanged?.Invoke(); // before closing: ProjectorDriver asks one that goes for its picture back
        foreach (var gone in before.Where(b => !next.Any(n => n.Projector == b.Projector)))
            Close(gone.Projector);
    }

    /// <summary>Closes both at the same time, so one that doesn't react costs 2 s, not 4.</summary>
    public void Dispose()
    {
        foreach (var projector in Connected)
            Close(projector.Projector);
        Connected = [];
        Task.WaitAll([.. closing], TimeSpan.FromSeconds(3));
    }

    private void Close(IProjector projector)
    {
        projector.StatusChanged -= OnStatusChanged;
        closing.RemoveAll(t => t.IsCompleted);
        closing.Add(Task.Run(projector.Dispose));
    }

    private void OnStatusChanged() => post(() => StatusChanged?.Invoke());

    private IProjector? Find(string port) => Connected.FirstOrDefault(p => IsSame(p.Port, port))?.Projector;

    private static bool IsSame(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
