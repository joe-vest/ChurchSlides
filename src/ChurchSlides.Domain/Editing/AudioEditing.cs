using System.Collections.Immutable;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Editing;

/// <summary>
/// The outcome of an Audio tab change. When refused, <see cref="Show"/> is the unchanged input.
/// <see cref="ClearedSkipMarks"/>: the Cue cleared the catalog's Skipped marks (SVC-025, C4.2 decision 10).
/// </summary>
public sealed record AudioEditResult(Show Show, string? RefusedReason = null, bool ClearedSkipMarks = false)
{
    public bool Succeeded => RefusedReason is null;
}

/// <summary>
/// The Audio tab's editing rules (C4.2a): attaching and removing the track with its start Action (AUD-001, ACT-042),
/// the trim (AUD-003), Cues in file time (AUD-005, AUD-007, AUD-011), and which slide a position shows (AUD-010).
/// Positions are clamped to 0 … the file's length when it is known. Cues outside the trim are kept (decision 7).
/// </summary>
public static class AudioEditing
{
    /// <summary>Trim Start stays at least this far before Trim End (decision 7).</summary>
    public static readonly TimeSpan MinTrimLength = TimeSpan.FromSeconds(1);

    public const string NoAudioReason = "This Show has no audio.";
    public const string TrimOrderReason = "Trim Start must be at least 1 second before Trim End.";
    public const string FirstSlideReason = "The first slide shows when the audio starts, so it has no Cue.";

    /// <summary>
    /// Attaches a file. A Show without audio also gets <c>ShowStarted → StartAudio</c> (ACT-042); a Show with audio
    /// keeps its trim, Cues and Actions (a better recording of the same song, decision 8).
    /// </summary>
    public static Show Attach(Show show, LibraryRelativePath path) => show.Audio is { } audio
        ? show with { Audio = audio with { MediaPath = path } }
        : SetStartAction(show with { Audio = new AudioTrack { MediaPath = path } }, true);

    /// <summary>Removes the track, its Cues and the start Action (decision 8).</summary>
    public static Show Remove(Show show) => SetStartAction(show with { Audio = null }, false);

    public static bool HasStartAction(Show show) => show.Actions.Any(IsStartAction);

    /// <summary>The check box "Start the audio when the Show starts": adds or removes exactly that Action (decision 9).</summary>
    public static Show SetStartAction(Show show, bool on)
    {
        if (on == HasStartAction(show)) return show;
        return show with
        {
            Actions = on
                ? show.Actions.Add(new TriggeredAction { Trigger = new ShowStarted(), Commands = [new StartAudio()] })
                : [.. show.Actions.Where(a => !IsStartAction(a))],
        };
    }

    /// <summary>Sets the trim (null: none), clamped to the file. Refused when less than a second would play.</summary>
    public static AudioEditResult SetTrim(Show show, TimeSpan? start, TimeSpan? end, TimeSpan? length)
    {
        if (show.Audio is not { } audio) return new(show, NoAudioReason);
        start = Clamp(start, length);
        end = Clamp(end, length);
        if ((end ?? length) is { } last && last - (start ?? TimeSpan.Zero) < MinTrimLength) return new(show, TrimOrderReason);

        return new(show with { Audio = audio with { TrimStart = start, TrimEnd = end } });
    }

    /// <summary>
    /// Sets a slide's Cue, clamped to the file. The first slide has none (AUD-007). A Cue needs every slide, so it
    /// clears any Skipped marks (SVC-025, decision 10).
    /// </summary>
    public static AudioEditResult SetCue(Show show, Id<Slide> slideId, TimeSpan position, TimeSpan? length)
    {
        if (show.Audio is not { } audio) return new(show, NoAudioReason);
        var index = IndexOfSlide(show, slideId);
        if (index < 0) return new(show, SkipRules.UnknownSlideReason);
        if (index == 0) return new(show, FirstSlideReason);

        var cue = new Cue(slideId, Clamp(position, length)!.Value);
        var clearsMarks = show.Slides.Any(s => s.SkippedByDefault);
        return new(show with
        {
            Slides = clearsMarks ? [.. show.Slides.Select(s => s with { SkippedByDefault = false })] : show.Slides,
            Audio = audio with { Cues = [.. audio.Cues.Where(c => c.SlideId != slideId).Append(cue).OrderBy(c => c.Position)] },
        }, ClearedSkipMarks: clearsMarks);
    }

    public static Show ClearCue(Show show, Id<Slide> slideId) => show.Audio is { } audio && audio.Cues.Any(c => c.SlideId == slideId)
        ? show with { Audio = audio with { Cues = [.. audio.Cues.Where(c => c.SlideId != slideId)] } }
        : show;

    /// <summary>Moves a slide's Cue by <paramref name="delta"/>, clamped. A slide without a Cue is left alone.</summary>
    public static AudioEditResult Nudge(Show show, Id<Slide> slideId, TimeSpan delta, TimeSpan? length) =>
        CueOf(show, slideId) is { } cue ? SetCue(show, slideId, cue.Position + delta, length) : new(show);

    public static Cue? CueOf(Show show, Id<Slide> slideId) => show.Audio?.Cues.FirstOrDefault(c => c.SlideId == slideId);

    /// <summary>
    /// The song's volume (AUD-023): turned down only, clamped to 0..1 and rounded to a whole percent (C10.3 decision 8).
    /// A Show without audio is unchanged.
    /// </summary>
    public static Show SetVolume(Show show, double volume)
    {
        if (show.Audio is not { } audio) return show;
        var rounded = Math.Round(Math.Clamp(double.IsNaN(volume) ? 1 : volume, 0, 1) * 100) / 100;
        return rounded == audio.Volume ? show : show with { Audio = audio with { Volume = rounded } };
    }

    /// <summary>Where playing the track starts and stops: Trim Start, and Trim End unless it is at or before the start.</summary>
    public static (TimeSpan From, TimeSpan? Until) PlayRange(AudioTrack audio)
    {
        var from = audio.TrimStart ?? TimeSpan.Zero;
        return (from, audio.TrimEnd is { } end && end > from ? end : null);
    }

    /// <summary>A position outside the part that plays, where Cues never fire (decision 7).</summary>
    public static bool IsOutsideTrim(AudioTrack audio, TimeSpan position)
    {
        var (from, until) = PlayRange(audio);
        return position < from || position >= until;
    }

    /// <summary>The Cues that fire, in time order: those inside the trim (C4.1 decision 4).</summary>
    public static ImmutableArray<Cue> FiringCues(AudioTrack audio) =>
        [.. audio.Cues.Where(c => !IsOutsideTrim(audio, c.Position)).OrderBy(c => c.Position)];

    /// <summary>
    /// The slide the Cues show at a position (AUD-010): the last firing Cue at or before it, else the first slide.
    /// Null for a Show with no slides.
    /// </summary>
    public static Id<Slide>? SlideAt(Show show, TimeSpan position)
    {
        if (show.Slides.IsEmpty) return null;
        var cue = show.Audio is { } audio
            ? FiringCues(audio).LastOrDefault(c => c.Position <= position && IndexOfSlide(show, c.SlideId) >= 0)
            : null;
        return cue?.SlideId ?? show.Slides[0].Id;
    }

    /// <summary>The slide a tap sets the Cue of: the one after the shown slide, or null on the last (AUD-008, decision 3).</summary>
    public static Id<Slide>? NextSlideToTap(Show show, Id<Slide> shownSlideId)
    {
        var index = IndexOfSlide(show, shownSlideId);
        return index >= 0 && index + 1 < show.Slides.Length ? show.Slides[index + 1].Id : null;
    }

    /// <summary>Where the slide is in the Show, or -1.</summary>
    public static int IndexOfSlide(Show show, Id<Slide> slideId)
    {
        for (var i = 0; i < show.Slides.Length; i++)
        {
            if (show.Slides[i].Id == slideId) return i;
        }
        return -1;
    }

    private static bool IsStartAction(TriggeredAction action) =>
        action is { Trigger: ShowStarted, Commands: [StartAudio] } && action.Delay == TimeSpan.Zero;

    private static TimeSpan? Clamp(TimeSpan? time, TimeSpan? length) => time is { } t
        ? TimeSpan.FromTicks(Math.Max(0, length is { } l ? Math.Min(t.Ticks, l.Ticks) : t.Ticks))
        : null;
}
