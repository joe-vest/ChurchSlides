using ChurchSlides.Engine;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Tests;

/// <summary>The projectors set up on this computer (PRJ-001, PRJ-005; C11.5 decisions 1, 2 and 7).</summary>
public sealed class ProjectorControlTests
{
    private readonly List<FakeProjector> made = [];
    private readonly List<Action> posted = [];

    private ProjectorControl Create() => new(port =>
    {
        made.Add(new FakeProjector(port));
        return made[^1];
    }, posted.Add);

    private static LocalSettings Settings(string? first, string? second) =>
        new() { Projector1 = new("Front", first), Projector2 = new("Rear", second) };

    [Fact]
    public void PRJ_001_with_no_port_nothing_is_made()
    {
        using var control = Create();

        control.Apply(new LocalSettings());

        Assert.Empty(made);
        Assert.Empty(control.Connected);
        Assert.Null(control.StatusOf("COM7"));
    }

    [Fact]
    public void PRJ_001_swapping_the_ports_keeps_both_connections_and_a_port_no_longer_used_is_closed()
    {
        using var control = Create();
        control.Apply(Settings("COM7", "COM8"));

        control.Apply(Settings("COM8", "COM7"));

        Assert.Equal(2, made.Count);
        Assert.Equal([("Front", "COM8"), ("Rear", "COM7")], control.Connected.Select(c => (c.Name, c.Port)));

        control.Apply(Settings("COM8", null));
        Assert.True(made[0].Closed.Wait(TimeSpan.FromSeconds(20)));
        Assert.False(made[1].Closed.IsSet);
    }

    [Fact]
    public void PRJ_001_the_same_port_twice_in_a_file_edited_by_hand_is_connected_once()
    {
        using var control = Create();

        control.Apply(Settings("COM7", "com7"));

        Assert.Single(made);
        Assert.Single(control.Connected);
    }

    [Fact]
    public void PRJ_005_a_state_change_reaches_the_ui_thread_by_posting_and_test_goes_to_its_port()
    {
        using var control = Create();
        control.Apply(Settings("COM7", "COM8"));
        var changes = 0;
        control.StatusChanged += () => changes++;

        made[1].Set(new(ProjectorState.On));
        Assert.Equal(0, changes);
        Assert.Single(posted)();

        Assert.Equal(1, changes);
        Assert.Equal(ProjectorState.On, control.StatusOf("com8")?.State);
        control.Test("COM8");
        Assert.Equal([0, 1], made.Select(m => m.Tests));
    }

    [Fact]
    public void PRJ_005_closing_closes_every_projector()
    {
        var control = Create();
        control.Apply(Settings("COM7", "COM8"));

        control.Dispose();

        Assert.All(made, m => Assert.True(m.Closed.IsSet));
    }

    private sealed class FakeProjector(string port) : IProjector
    {
        public string Port => port;
        public ManualResetEventSlim Closed { get; } = new();
        public int Tests { get; private set; }
        public ProjectorStatus Status { get; private set; } = ProjectorStatus.Connecting;

        public event Action? StatusChanged;

        public void Set(ProjectorStatus status)
        {
            Status = status;
            StatusChanged?.Invoke();
        }

        public void SetPower(bool on) { }

        public void SetBlank(bool blank) { }

        public void Test() => Tests++;

        public void Dispose() => Closed.Set();
    }
}
