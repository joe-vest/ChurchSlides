using System.Collections.Immutable;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Engine.Audio;

/// <summary>
/// The playing track and its Cues, for <see cref="PresentationSession"/>, which calls it on its own thread inside its
/// command queue and applies the navigation rules (ARCH 6.5). Only <see cref="NextCueAt"/> may be read from another
/// thread (the poller).
/// </summary>
internal sealed class AudioController(IAudioPlayer player)
{
    private const string DeviceChangedNotice = "Audio stopped: output device changed";
    private const string FailedNotice = "Audio stopped: playback failed";

    private Track? _track;
    private string? _notice;
    private long _nextCueTicks = -1;

    /// <summary>Cues are read when the track starts, kept in order, inside the trim (C4.1 decision 4).</summary>
    private sealed record Track(Id<ServiceItem> ItemId, Show Show, ImmutableArray<Cue> Cues, TimeSpan? Length)
    {
        public int NextCue { get; set; }
    }

    public Id<ServiceItem>? PlayingItem => _track?.ItemId;

    public Id<Show>? PlayingShow => _track?.Show.Id;

    /// <summary>The item that played last, playing or not, for Restart (AUD-013).</summary>
    public Id<ServiceItem>? LastItem { get; private set; }

    /// <summary>The file time of the next Cue, or null. The poller posts a report once the position reaches it.</summary>
    public TimeSpan? NextCueAt => Interlocked.Read(ref _nextCueTicks) is var t and >= 0 ? new TimeSpan(t) : null;

    public AudioStatus Status => _track is { } t
        ? new(t.ItemId, t.Show.Title, player.Position, t.Length, _notice)
        : AudioStatus.None with { Notice = _notice };

    /// <summary>
    /// Plays a Show's track from Trim Start, stopping any other (AUD-015). A Trim End at or before Trim Start is
    /// ignored. A file that won't open leaves nothing playing and sets the notice (SAFE-006).
    /// </summary>
    public void Play(Id<ServiceItem> itemId, Show show)
    {
        var audio = show.Audio ?? throw new ArgumentException("The Show has no audio.", nameof(show));
        StopTrack();
        LastItem = itemId;

        var from = audio.TrimStart ?? TimeSpan.Zero;
        var until = audio.TrimEnd is { } end && end > from ? end : (TimeSpan?)null;
        var result = player.Play(audio.MediaPath, from, until);
        _notice = result.FailureNotice;
        if (!result.IsStarted) return;

        ImmutableArray<Cue> cues = [.. audio.Cues.Where(c => c.Position >= from && (until is null || c.Position < until)).OrderBy(c => c.Position)];
        _track = new Track(itemId, show, cues, until ?? result.Length);
        PublishNextCue();
    }

    /// <summary>Stops the track and clears the notice (AUD-013, DEC-020).</summary>
    public void Stop()
    {
        StopTrack();
        _notice = null;
    }

    /// <summary>
    /// Takes every Cue the position has reached since the last call and returns the last one's slide (AUD-004, AUD-006),
    /// or null. The caller decides whether to go there (AUD-017).
    /// </summary>
    public Id<Slide>? CrossCues()
    {
        if (_track is not { } t) return null;

        var position = player.Position;
        Id<Slide>? last = null;
        while (t.NextCue < t.Cues.Length && t.Cues[t.NextCue].Position <= position)
        {
            last = t.Cues[t.NextCue++].SlideId;
        }

        PublishNextCue();
        return last;
    }

    /// <summary>
    /// The player ended or broke off. Returns the item whose track reached its end (ACT-016), or null. A report for a
    /// track that has since been stopped or replaced (the player is playing again) is ignored.
    /// </summary>
    public Id<ServiceItem>? Ended(AudioEndReason reason)
    {
        if (_track is not { } t || player.IsPlaying) return null;

        _track = null;
        PublishNextCue();
        _notice = reason switch
        {
            AudioEndReason.DeviceChanged => DeviceChangedNotice,
            AudioEndReason.Failed => FailedNotice,
            _ => null,
        };
        return reason == AudioEndReason.ReachedEnd ? t.ItemId : null;
    }

    private void StopTrack()
    {
        if (_track is null) return;
        player.Stop();
        _track = null;
        PublishNextCue();
    }

    private void PublishNextCue()
    {
        var ticks = _track is { } t && t.NextCue < t.Cues.Length ? t.Cues[t.NextCue].Position.Ticks : -1;
        Interlocked.Exchange(ref _nextCueTicks, ticks);
    }
}
