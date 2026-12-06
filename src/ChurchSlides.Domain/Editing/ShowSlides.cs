using System.Collections.Immutable;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Domain.Editing;

/// <summary>
/// The Show editor's slide list operations (SHOW-001, SHOW-002, TPL-010). Each returns the changed Show. An index outside
/// the list throws, except <see cref="Move"/>, which ignores a target past either end (the buttons at the ends).
/// Skipped marks are set through <see cref="SkipRules.SetSkippedByDefault"/>.
/// </summary>
public static class ShowSlides
{
    /// <summary>A blank slide after <paramref name="index"/> (-1 puts it first, as in an empty Show), with bound boxes (TPL-026).</summary>
    public static Show AddAfter(Show show, int index, Template template, string label = "")
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(index, -1);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, show.Slides.Length);
        return show with { Slides = show.Slides.Insert(index + 1, SlideFactory.CreateBlank(template, label)) };
    }

    /// <summary>
    /// Slides already made (fresh Ids) after <paramref name="index"/>, in order; -1 puts them first (SCR-022, Insert
    /// Scripture). Cues and Actions are untouched.
    /// </summary>
    public static Show InsertAfter(Show show, int index, IReadOnlyList<Slide> slides)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(index, -1);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, show.Slides.Length);
        return show with { Slides = show.Slides.InsertRange(index + 1, slides) };
    }

    /// <summary>A copy inserted after the slide, with new Slide and Text Box Ids (DEC-005). Its Cues are not copied.</summary>
    public static Show Duplicate(Show show, int index)
    {
        var slide = SlideAt(show, index);
        var copy = slide with
        {
            Id = Id<Slide>.New(),
            TextBoxes = [.. slide.TextBoxes.Select(b => b with { Id = Id<SlideTextBox>.New() })],
        };
        return show with { Slides = show.Slides.Insert(index + 1, copy) };
    }

    /// <summary>Removes the slide and its Cues. The last slide may go too, leaving an empty Show.</summary>
    public static Show Delete(Show show, int index)
    {
        var slide = SlideAt(show, index);
        return show with
        {
            Slides = show.Slides.RemoveAt(index),
            Audio = show.Audio is { } audio ? audio with { Cues = [.. audio.Cues.Where(c => c.SlideId != slide.Id)] } : null,
        };
    }

    /// <summary>Moves the slide so it ends up at <paramref name="to"/>. The buttons, keys and drag and drop all use this.</summary>
    public static Show Move(Show show, int from, int to)
    {
        var slide = SlideAt(show, from);
        if (to < 0 || to >= show.Slides.Length || to == from) return show;
        return show with { Slides = show.Slides.RemoveAt(from).Insert(to, slide) };
    }

    /// <summary>The operator's label (SHOW-002), never projected.</summary>
    public static Show SetLabel(Show show, int index, string label) =>
        Replace(show, index, s => s with { Label = label });

    /// <summary>The slide's own Template (TPL-010); null uses the Show's.</summary>
    public static Show SetTemplateOverride(Show show, int index, Id<Template>? templateId) =>
        Replace(show, index, s => s with { TemplateOverrideId = templateId });

    /// <summary>The slide's own background (SLD-006); null uses its Template's.</summary>
    public static Show SetBackgroundOverride(Show show, int index, Background? background) =>
        Replace(show, index, s => s with { BackgroundOverride = background });

    /// <summary>The slide's own Picture Boxes (SLD-030), changed through <see cref="PictureBoxEditing"/>.</summary>
    public static Show SetPictureBoxes(Show show, int index, ImmutableArray<SlidePictureBox> boxes) =>
        Replace(show, index, s => s with { PictureBoxes = boxes });

    private static Show Replace(Show show, int index, Func<Slide, Slide> change) =>
        show with { Slides = show.Slides.SetItem(index, change(SlideAt(show, index))) };

    private static Slide SlideAt(Show show, int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, show.Slides.Length);
        return show.Slides[index];
    }
}
