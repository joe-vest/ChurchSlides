using ChurchSlides.Domain.Time;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Engine;

/// <summary>
/// Keeps <c>last-session.json</c> up to date while presenting (SAFE-005, C9.1 decision 2): starting and stopping write
/// at once; a slide change writes at once when the last write was 2 s or more ago, otherwise at the next
/// <see cref="Tick"/> (each second). A failed write is logged and never stops presenting (SAFE-006).
/// </summary>
public sealed class LastSessionRecorder : IDisposable
{
    private static readonly TimeSpan MinimumGap = TimeSpan.FromSeconds(2);

    private readonly PresentationSession _session;
    private readonly ILastSessionStore _store;
    private readonly IClock _clock;
    private readonly Action<string> _log;
    private LastSession? _written;
    private LastSession? _pending;
    private DateTimeOffset _lastWrite = DateTimeOffset.MinValue;

    public LastSessionRecorder(PresentationSession session, ILastSessionStore store, IClock clock, Action<string> log)
    {
        _session = session;
        _store = store;
        _clock = clock;
        _log = log;
        session.StateChanged += OnState;
    }

    public void Dispose() => _session.StateChanged -= OnState;

    /// <summary>Each second: writes a slide change held back by the 2 s gap.</summary>
    public void Tick()
    {
        if (_pending is { } pending) Write(pending);
    }

    private void OnState(PresentationState state)
    {
        var wasPresenting = _written?.Presenting == true;
        if (!state.IsPresenting && !wasPresenting) return;

        var now = new LastSession
        {
            Running = true,
            ServiceId = state.Service.Id,
            ItemId = state.IsPresenting ? state.Current?.ItemId : null,
            SlideId = state.IsPresenting ? state.Current?.SlideId : null,
            Presenting = state.IsPresenting,
        };
        if (now == (_pending ?? _written)) return;

        if (state.IsPresenting != wasPresenting || _clock.Now - _lastWrite >= MinimumGap)
            Write(now);
        else
            _pending = now;
    }

    private void Write(LastSession session)
    {
        _pending = null;
        _written = session;
        _lastWrite = _clock.Now;
        try
        {
            var result = _store.Save(session);
            if (!result.Succeeded) _log($"Last session: not saved ({result.Outcome} {result.Error}).");
        }
        catch (Exception ex)
        {
            _log($"Last session: not saved ({ex.Message}).");
        }
    }
}
