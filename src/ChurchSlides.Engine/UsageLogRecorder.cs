using ChurchSlides.Domain;
using ChurchSlides.Domain.Ccli;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage;

namespace ChurchSlides.Engine;

/// <summary>
/// Keeps the Service's CCLI usage log in step while it is presented in Live (CCLI-010, DEC-011, ARCH 6.6). On each new
/// state while Live it builds the log and writes it only when the content differs from the last write, so slide changes
/// cost a comparison and no file write. Live starting compares with the file on disk, so a deleted log comes back and an
/// unchanged one isn't rewritten. Rehearse never writes or deletes (MODE-003). A failed save is logged and never stops
/// presenting (SAFE-006); it is tried again when the content changes or Live starts again.
/// </summary>
public sealed class UsageLogRecorder : IDisposable
{
    private readonly PresentationSession _session;
    private readonly IUsageLogRepository _logs;
    private readonly Func<Id<Show>, Show?> _findShow;
    private readonly IClock _clock;
    private readonly Action<string> _log;
    private bool _wasLive;
    private ServiceUsageLog? _last; // what was last written, or found on disk when Live started

    public UsageLogRecorder(
        PresentationSession session,
        IUsageLogRepository logs,
        Func<Id<Show>, Show?> findShow,
        IClock clock,
        Action<string> log)
    {
        _session = session;
        _logs = logs;
        _findShow = findShow;
        _clock = clock;
        _log = log;
        session.StateChanged += OnState;
        OnState(session.State);
    }

    /// <summary>After a log is written (C10.4 decision 6), on the thread that changed the state.</summary>
    public event Action<ServiceUsageLog>? Saved;

    public void Dispose() => _session.StateChanged -= OnState;

    private void OnState(PresentationState state)
    {
        var live = state.IsPresenting && state.Mode == ServiceMode.Live;
        var started = live && !_wasLive;
        _wasLive = live;
        if (!live) return;

        try
        {
            if (started) _last = _logs.Load(state.Service.Id);
            var log = UsageLogRules.Build(state.Service, _findShow, _clock.Now);
            if (_last is { } last && UsageLogRules.SameContent(last, log)) return;

            _last = log;
            var result = _logs.Save(log);
            if (!result.Succeeded) _log($"CCLI log for {state.Service.Name}: not saved ({result.Outcome} {result.Error}).");
            else Saved?.Invoke(log);
        }
        catch (Exception ex)
        {
            _log($"CCLI log for {state.Service.Name}: not saved ({ex.Message}).");
        }
    }
}
