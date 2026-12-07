using System.Globalization;
using System.Text;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Engine.Remote;

/// <summary>
/// The phone remote's <c>state</c> event (C8.1 decision 12). Mode is "live" or "rehearse" (null while not presenting),
/// Screen "normal", "black", "clear" or "logo". Not presenting, <see cref="Current"/> is the selected slide (decision 6).
/// </summary>
public sealed record RemoteState
{
    public bool Open { get; init; }
    public bool Presenting { get; init; }
    public string? Mode { get; init; }
    public string Screen { get; init; } = "normal";
    public RemoteSlide? Current { get; init; }
    public RemoteNext? Next { get; init; }
}

/// <summary>A slide with its place in its Show: "Slide 2 of 6" (REM-006). Ids are GUID strings.</summary>
public sealed record RemoteSlide(string Item, string Slide, string Show, int Number, int Count, string Title, string Text);

/// <summary>Where Next goes. <see cref="Show"/> is set only when that slide is in another Service entry (decision 2).</summary>
public sealed record RemoteNext(string? Show, string Title, string Text);

/// <summary>
/// Builds what the phone remote shows from the presentation state (C8.1 decision 14). Pure: the caller passes the
/// resolved models (on the UI thread) and hands the result to the remote host.
/// </summary>
public static class RemoteView
{
    /// <param name="state">The open session's state; null with no Service open.</param>
    /// <param name="modelFor">The slide's resolved model, as the Output would show it.</param>
    public static RemoteState State(PresentationState? state, Func<SlideRef, RenderModel?> modelFor)
    {
        if (state is null)
            return new RemoteState();
        var shown = state.IsPresenting ? state.Current : state.Selected;
        var current = shown is { } c && Find(state.Sequence, c) is { } at ? SlideOf(at, c, modelFor) : null;
        RemoteNext? next = null;
        if (state.IsPresenting && state.NextSlide is { } n && Find(state.Sequence, n) is { } nextAt)
        {
            var slide = SlideOf(nextAt, n, modelFor);
            next = new RemoteNext(shown is { } s && s.ItemId == n.ItemId ? null : slide.Show, slide.Title, slide.Text);
        }

        return new RemoteState
        {
            Open = true,
            Presenting = state.IsPresenting,
            Mode = state.IsPresenting ? state.Mode switch { ServiceMode.Live => "live", ServiceMode.Rehearse => "rehearse", _ => null } : null,
            Screen = state.Screen.ToString().ToLowerInvariant(),
            Current = current,
            Next = next,
        };
    }

    /// <summary>
    /// A slide's text (decision 3, Q-011): each Text Box's paragraphs on their own lines, boxes apart by a blank line,
    /// a Timer as "⏱ Name". The copyright box, pictures and empty boxes are left out.
    /// </summary>
    public static string TextOf(RenderModel? model)
    {
        if (model is null)
            return "";
        var boxes = model.TextBoxes.Where(b => !b.IsCopyright)
            .Select(b => string.Join("\n", b.Paragraphs.Select(ParagraphText)))
            .Where(t => !string.IsNullOrWhiteSpace(t));
        return string.Join("\n\n", boxes);
    }

    private static string ParagraphText(RenderParagraph paragraph)
    {
        var text = new StringBuilder();
        if (paragraph.Marker is { } marker)
            text.Append(marker).Append(' ');
        foreach (var run in paragraph.Runs)
        {
            text.Append(run switch
            {
                RenderTextRun t => t.Text,
                RenderTimerRun t => "⏱ " + t.TimerName,
                _ => "",
            });
        }

        return text.ToString();
    }

    private static RemoteSlide SlideOf((SequenceItem Item, int Index) at, SlideRef slide, Func<SlideRef, RenderModel?> modelFor)
    {
        var show = at.Item.Show!;
        var label = show.Slides.FirstOrDefault(s => s.Id == slide.SlideId)?.Label;
        var number = at.Index + 1;
        var title = string.IsNullOrWhiteSpace(label) ? string.Create(CultureInfo.InvariantCulture, $"Slide {number}") : label;
        return new RemoteSlide(slide.ItemId.ToString(), slide.SlideId.ToString(), show.Title, number, at.Item.Slides.Length, title, TextOf(modelFor(slide)));
    }

    private static (SequenceItem Item, int Index)? Find(ServiceSequence sequence, SlideRef slide)
    {
        foreach (var item in sequence.Items)
        {
            if (item.ItemId != slide.ItemId || item.Show is null)
                continue;
            for (var i = 0; i < item.Slides.Length; i++)
            {
                if (item.Slides[i].SlideId == slide.SlideId)
                    return (item, i);
            }
        }

        return null;
    }
}
