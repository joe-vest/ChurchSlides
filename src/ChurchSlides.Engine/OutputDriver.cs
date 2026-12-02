using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine.Timers;

namespace ChurchSlides.Engine;

/// <summary>
/// Decides what the Output and the two Previews show (C2.2 decision 2). On each session state: the current slide and
/// screen state go to the Output with the Library's transition, and to the current Preview with a Cut; the next slide
/// goes to the next Preview, Normal and Cut (LIVE-003, LIVE-008). Not presenting, all three are black (LIVE-018).
/// Only changes are sent, so a state that leaves the slide and screen alone (an edit elsewhere) sends nothing.
/// A removed current slide sends nothing, so the Output keeps its frame (LIVE-041). Timer values go to all three as
/// they change, apart from the slides, so a tick never swaps or fades one (TMR-010, LIVE-032).
/// </summary>
public sealed class OutputDriver : IDisposable
{
    private const int MinFadeMs = 100;
    private const int MaxFadeMs = 1000;

    private readonly PresentationSession _session;
    private readonly SlideModels _models;
    private readonly Func<LibrarySettings> _settings;
    private readonly IOutputSurface _output;
    private readonly IOutputSurface _currentPreview;
    private readonly IOutputSurface _nextPreview;

    // What was last sent. The constructor's forced send fills them in.
    private Shown _current;
    private SlideRef? _next;
    private (SlideRef? Next, SlideRef? Previous) _prepared;

    /// <summary>What the Output last showed: a null slide is black.</summary>
    private readonly record struct Shown(SlideRef? Slide, ScreenState Screen);

    public OutputDriver(
        PresentationSession session,
        SlideModels models,
        Func<LibrarySettings> settings,
        IOutputSurface output,
        IOutputSurface currentPreview,
        IOutputSurface nextPreview)
    {
        _session = session;
        _models = models;
        _settings = settings;
        _output = output;
        _currentPreview = currentPreview;
        _nextPreview = nextPreview;

        OnTimers(session.Timers);
        Send(session.State, Transition.Cut, force: true); // black at startup, no fade
        session.StateChanged += OnState;
        session.TimersChanged += OnTimers;
    }

    /// <summary>Re-sends everything with a Cut, after an edit changed the current slide's model (LIVE-040).</summary>
    public void RefreshCurrent() => Send(_session.State, Transition.Cut, force: true);

    public void Dispose()
    {
        _session.StateChanged -= OnState;
        _session.TimersChanged -= OnTimers;
    }

    private void OnState(PresentationState state) => Send(state, FromSettings(), force: false);

    private void OnTimers(TimerValues timers)
    {
        _output.ShowTimers(timers);
        _currentPreview.ShowTimers(timers);
        _nextPreview.ShowTimers(timers);
    }

    private void Send(PresentationState state, Transition transition, bool force)
    {
        if (!state.CurrentRemoved)
        {
            var shown = state.IsPresenting ? new Shown(state.Current, state.Screen) : new Shown(null, ScreenState.Normal);
            if (force || shown != _current)
            {
                _current = shown;
                var model = Model(state, shown.Slide);
                _output.Show(model, shown.Screen, transition);
                _currentPreview.Show(model, shown.Screen, Transition.Cut);
            }
        }

        if (force || state.NextSlide != _next)
        {
            _next = state.NextSlide;
            _nextPreview.Show(Model(state, _next), ScreenState.Normal, Transition.Cut);
        }

        // Not presenting, the slide Go Live will show is the one worth preparing.
        (SlideRef? Next, SlideRef? Previous) prepare = state.IsPresenting
            ? (state.NextSlide, state.Current is { } c ? state.Sequence.PreviousDisplayable(c) : null)
            : (state.Selected ?? state.Sequence.FirstDisplayable(), null);
        if (force || prepare != _prepared)
        {
            _prepared = prepare;
            _output.Prepare(Model(state, prepare.Next), Model(state, prepare.Previous));
        }
    }

    private RenderModel? Model(PresentationState state, SlideRef? slide) => slide is { } s ? _models.For(state, s) : null;

    /// <summary>LIVE-030, LIVE-033: Cut, or a crossfade clamped to 100-1000 ms.</summary>
    private Transition FromSettings()
    {
        var settings = _settings();
        return settings.Transition == TransitionKind.Cut
            ? Transition.Cut
            : new(TimeSpan.FromMilliseconds(Math.Clamp(settings.CrossfadeMilliseconds, MinFadeMs, MaxFadeMs)));
    }
}
