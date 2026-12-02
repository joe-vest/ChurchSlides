using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine.Timers;

namespace ChurchSlides.Engine;

/// <summary>
/// Something that shows slides: the Output or a Preview (ARCH 3). <see cref="OutputDriver"/> decides what, Rendering
/// draws it. Called on the UI thread.
/// </summary>
public interface IOutputSurface
{
    /// <summary>Null slide is black: not presenting, or nothing to show (LIVE-018).</summary>
    void Show(RenderModel? slide, ScreenState screen, Transition transition);

    /// <summary>Slides likely next (next and previous); the rest can be dropped (ARCH 7.2).</summary>
    void Prepare(RenderModel? next, RenderModel? previous);

    /// <summary>The latest Timer values, for the live slots of whatever is shown, now and later (TMR-004, TMR-010).</summary>
    void ShowTimers(TimerValues timers);
}

/// <summary>How a change reaches the screen: a Cut (zero) or a crossfade of this length (LIVE-030).</summary>
public readonly record struct Transition(TimeSpan Duration)
{
    public static readonly Transition Cut = new(TimeSpan.Zero);
}
