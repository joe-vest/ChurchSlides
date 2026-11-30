using ChurchSlides.Storage;

namespace ChurchSlides.Engine;

/// <summary>
/// Writes the Mode into the Service state file when presenting starts (MODE-005, ARCH 6.6), keeping the rest of the
/// file. A failed save is logged and never stops presenting (SAFE-006).
/// </summary>
public sealed class ServiceStateRecorder : IDisposable
{
    private readonly PresentationSession _session;
    private readonly IServiceStateRepository _states;
    private readonly Action<string> _log;
    private bool _wasPresenting;

    public ServiceStateRecorder(PresentationSession session, IServiceStateRepository states, Action<string> log)
    {
        _session = session;
        _states = states;
        _log = log;
        _wasPresenting = session.State.IsPresenting;
        session.StateChanged += OnState;
    }

    public void Dispose() => _session.StateChanged -= OnState;

    private void OnState(PresentationState state)
    {
        var started = state.IsPresenting && !_wasPresenting;
        _wasPresenting = state.IsPresenting;
        if (!started || state.Mode is not { } mode) return;

        try
        {
            var current = _states.Load(state.Service.Id).State;
            var result = _states.Save(current with { Mode = mode });
            if (!result.Succeeded) _log($"Service state for {state.Service.Name}: the Mode was not saved ({result.Outcome} {result.Error}).");
        }
        catch (Exception ex)
        {
            _log($"Service state for {state.Service.Name}: the Mode was not saved ({ex.Message}).");
        }
    }
}
