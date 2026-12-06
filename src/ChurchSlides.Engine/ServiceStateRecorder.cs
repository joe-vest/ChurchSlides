using ChurchSlides.Domain.Model;
using ChurchSlides.Storage;

namespace ChurchSlides.Engine;

/// <summary>
/// Writes the Mode into the Service state file when presenting starts (MODE-005) and when it is switched while presenting
/// (MODE-002, ARCH 6.6), keeping the rest of the file. A failed save is logged and never stops presenting (SAFE-006).
/// </summary>
public sealed class ServiceStateRecorder : IDisposable
{
    private readonly PresentationSession _session;
    private readonly IServiceStateRepository _states;
    private readonly Action<string> _log;
    private ServiceMode? _saved; // the Mode last written while presenting; null when not presenting

    public ServiceStateRecorder(PresentationSession session, IServiceStateRepository states, Action<string> log)
    {
        _session = session;
        _states = states;
        _log = log;
        _saved = session.State.Mode;
        session.StateChanged += OnState;
    }

    public void Dispose() => _session.StateChanged -= OnState;

    private void OnState(PresentationState state)
    {
        var mode = state.IsPresenting ? state.Mode : null;
        if (mode == _saved) return;
        _saved = mode;
        if (mode is not { } saved) return;

        try
        {
            var current = _states.Load(state.Service.Id).State;
            var result = _states.Save(current with { Mode = saved });
            if (!result.Succeeded) _log($"Service state for {state.Service.Name}: the Mode was not saved ({result.Outcome} {result.Error}).");
        }
        catch (Exception ex)
        {
            _log($"Service state for {state.Service.Name}: the Mode was not saved ({ex.Message}).");
        }
    }
}
