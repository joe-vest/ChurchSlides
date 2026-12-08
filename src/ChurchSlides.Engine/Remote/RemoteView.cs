using System.Globalization;
using System.Text;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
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
/// The phone remote's <c>outline</c> event (C8.1 decision 12): every Service entry, for the Slides screen (REM-011).
/// </summary>
public sealed record RemoteOutline(IReadOnlyList<RemoteEntry> Items);

/// <summary>
/// One Service entry with its number from 1. Only an entry with a Show that has slides is <see cref="Choosable"/>;
/// the others have no slides (C8.1 decision 4).
/// </summary>
public sealed record RemoteEntry(string Item, int Number, string Title, bool Choosable, IReadOnlyList<RemoteCard> Slides);

/// <summary>
/// A slide card: its number in the Show, title and text (decision 3), whether it is Skipped (LIVE-017), and its title
/// color as <c>#RRGGBB</c>, null when neutral (SHOW-009, C10.2 decision 6).
/// </summary>
public sealed record RemoteCard(string Slide, int Number, string Title, string Text, bool Skipped, string? Color);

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
    /// Every Service entry with its slides, for the Slides screen (C8.1 decision 4). <paramref name="titleOf"/> names an
    /// entry as the operator window does. Empty with no Service open.
    /// </summary>
    public static RemoteOutline Outline(PresentationState? state, Func<SlideRef, RenderModel?> modelFor, Func<ServiceItem, SequenceItem, string> titleOf)
    {
        if (state is null)
            return new RemoteOutline([]);
        return new RemoteOutline([.. state.Sequence.Items.Select((item, n) =>
        {
            RemoteCard[] cards = item is { Status: SequenceItemStatus.Show, Show: { } show }
                ? [.. item.Slides.Select((s, i) => new RemoteCard(s.SlideId.ToString(), i + 1, TitleOf(show, s.SlideId, i + 1), TextOf(modelFor(new SlideRef(item.ItemId, s.SlideId))), s.IsSkipped, ColorOf(show, s.SlideId)))]
                : [];
            var title = titleOf(state.Service.Items.First(i => i.Id == item.ItemId), item);
            return new RemoteEntry(item.ItemId.ToString(), n + 1, title, cards.Length > 0, cards);
        })]);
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
        var number = at.Index + 1;
        return new RemoteSlide(slide.ItemId.ToString(), slide.SlideId.ToString(), show.Title, number, at.Item.Slides.Length, TitleOf(show, slide.SlideId, number), TextOf(modelFor(slide)));
    }

    /// <summary>The slide's title, or "Slide n" when it has none (decision 3).</summary>
    private static string TitleOf(Show show, Id<Slide> slide, int number) =>
        show.Slides.FirstOrDefault(s => s.Id == slide)?.Label is { } label && !string.IsNullOrWhiteSpace(label)
            ? label
            : string.Create(CultureInfo.InvariantCulture, $"Slide {number}");

    private static string? ColorOf(Show show, Id<Slide> slide) =>
        show.Slides.FirstOrDefault(s => s.Id == slide) is { } found ? SlideTitleColors.Of(found)?.Hex : null;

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
