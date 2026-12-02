using System.Collections.Immutable;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Engine.Audio;

/// <summary>
/// Follows a track's Cues as the position moves on (AUD-004, AUD-006): the firing Cues are read once, in time order,
/// and each call takes the ones the position has reached since the last. The service's <c>AudioController</c> and the
/// cue editor's preview both use it, so they follow Cues the same way (C4.2 decision 4). Not thread-safe.
/// </summary>
public sealed class CueCrossing(AudioTrack track)
{
    private readonly ImmutableArray<Cue> cues = AudioEditing.FiringCues(track);
    private int next;

    /// <summary>The file time of the next Cue, or null when none are left.</summary>
    public TimeSpan? NextAt => next < cues.Length ? cues[next].Position : null;

    /// <summary>Passes the Cues at or before the position without reporting them (playing from a click, AUD-010).</summary>
    public void SkipTo(TimeSpan position) => Cross(position);

    /// <summary>Takes every Cue reached since the last call and returns the last one's slide, or null.</summary>
    public Id<Slide>? Cross(TimeSpan position)
    {
        Id<Slide>? last = null;
        while (next < cues.Length && cues[next].Position <= position)
        {
            last = cues[next++].SlideId;
        }
        return last;
    }
}
