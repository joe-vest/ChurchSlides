namespace ChurchSlides.Engine.Tests;

/// <summary>A projector that does nothing by itself (C11.5): the test says what it reports. Shared with the App tests.</summary>
public sealed class FakeProjector(string port = "COM7") : IProjector
{
    public string Port => port;
    public ProjectorStatus Status { get; private set; } = ProjectorStatus.Connecting;
    public bool IsBlankChanging { get; private set; }

    /// <summary>What was asked for, in order: "On", "Off", "Blank", "Picture".</summary>
    public List<string> Asked { get; } = [];
    public int Tests { get; private set; }
    public ManualResetEventSlim Closed { get; } = new();

    public event Action? StatusChanged;

    /// <summary>The projector reports a state; what was asked for before is through.</summary>
    public void Set(ProjectorStatus status)
    {
        (Status, IsBlankChanging) = (status, false);
        StatusChanged?.Invoke();
    }

    public void Set(ProjectorState state) => Set(new ProjectorStatus(state));

    /// <summary>A state reported while something newer is still wanted.</summary>
    public void SetWhileChanging(ProjectorState state)
    {
        (Status, IsBlankChanging) = (new(state), true);
        StatusChanged?.Invoke();
    }

    public string[] Take()
    {
        string[] taken = [.. Asked];
        Asked.Clear();
        return taken;
    }

    public void SetPower(bool on) => Asked.Add(on ? "On" : "Off");

    public void SetBlank(bool blank)
    {
        Asked.Add(blank ? "Blank" : "Picture");
        IsBlankChanging = true;
    }

    public void Test() => Tests++;

    public void Dispose()
    {
        Asked.Add("Closed");
        Closed.Set();
    }
}
