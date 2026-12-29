namespace ChurchSlides.Engine;

public enum ProjectorState { Connecting, Off, WarmingUp, On, Blank, CoolingDown, Problem }

/// <summary>
/// What a projector is doing (PRJ-002). <paramref name="Problem"/> is the reason in plain words, only with
/// <see cref="ProjectorState.Problem"/>. <paramref name="Actual"/> goes with it when a command failed but the projector
/// answers: the state it is in all the same, so the command can be tried again.
/// </summary>
public sealed record ProjectorStatus(ProjectorState State, string? Problem = null, ProjectorState? Actual = null)
{
    public static ProjectorStatus Connecting { get; } = new(ProjectorState.Connecting);

    /// <summary>The state the projector is in, or null while it doesn't answer.</summary>
    public ProjectorState? Known => State switch
    {
        ProjectorState.Problem => Actual,
        ProjectorState.Connecting => null,
        _ => State,
    };
}

/// <summary>
/// One projector this computer controls (PRJ, C11.5 decision 1). No call waits for the projector (PRJ-005): each sets
/// what is wanted and returns, and <see cref="Status"/> follows. Only the last wish counts (decision 3).
/// <see cref="IDisposable.Dispose"/> waits 2 s at most.
/// </summary>
public interface IProjector : IDisposable
{
    ProjectorStatus Status { get; }

    /// <summary><see cref="Status"/> changed. Raised on the projector's own thread.</summary>
    event Action? StatusChanged;

    /// <summary>A blank or a picture asked for, or a Test, isn't through yet, so <see cref="Status"/> isn't the last word on it.</summary>
    bool IsBlankChanging { get; }

    void SetPower(bool on);

    /// <summary>Blank is dark (PRJ-003). Dropped when the projector is off, kept while it warms up or reconnects.</summary>
    void SetBlank(bool blank);

    /// <summary>Asks for the state now, and blanks a projector that is on for 3 seconds, to see which one it is (decision 9).</summary>
    void Test();
}
