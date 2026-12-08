using ChurchSlides.Domain;

namespace ChurchSlides.Engine.Audio;

/// <summary>A playback position in file time. Audio implements it now, a video player could later (FUT-002, AUD-020).</summary>
public interface IPlaybackClock
{
    /// <summary>Where playback is, in file time (AUD-005). Safe to read from any thread (the poller reads it).</summary>
    TimeSpan Position { get; }
}

/// <summary>
/// Plays one file at a time and knows nothing about Shows (ARCH 6.5). The App resolves Library-relative paths;
/// Engine never touches files. Called on the session's thread.
/// </summary>
public interface IAudioPlayer : IPlaybackClock
{
    bool IsPlaying { get; }

    /// <summary>Stops anything playing or fading (AUD-015), then plays <paramref name="file"/> from <paramref name="from"/>
    /// to <paramref name="until"/> or the file's end at <paramref name="volume"/> (0..1, AUD-023). A file that can't be
    /// opened fails with a reason for the operator.</summary>
    AudioStartResult Play(LibraryRelativePath file, TimeSpan from, TimeSpan? until, double volume);

    /// <summary>Stops at once, cutting a fade too (AUD-002). Never raises <see cref="Ended"/>.</summary>
    void Stop();

    /// <summary>
    /// Starts the stop fade (AUD-022); the player knows its length. <see cref="IsPlaying"/> is false and
    /// <see cref="IPlaybackClock.Position"/> stays where it began at once. Never raises <see cref="Ended"/>. A
    /// <see cref="Play"/>, <see cref="Stop"/> or dispose during the fade cuts it.
    /// </summary>
    void FadeOut();

    /// <summary>Changes the playing track's volume (0..1) from the next samples (AUD-023, the editor's slider).</summary>
    void SetVolume(double volume);

    /// <summary>The track ended by itself or broke off. May be raised on another thread: the App marshals it to
    /// <see cref="PresentationSession.ReportAudioEnded"/>.</summary>
    event Action<AudioEndReason>? Ended;
}

public enum AudioEndReason
{
    /// <summary>Trim End or the file's end (ACT-016).</summary>
    ReachedEnd,

    /// <summary>The Windows output device changed under the player (ARCH 6.5).</summary>
    DeviceChanged,

    Failed,
}

/// <summary>What <see cref="IAudioPlayer.Play"/> did: started, with the file's length, or failed with a notice.</summary>
public sealed record AudioStartResult(bool IsStarted, TimeSpan? Length, string? FailureNotice)
{
    public static AudioStartResult Started(TimeSpan? length) => new(true, length, null);

    public static AudioStartResult Failed(string notice) => new(false, null, notice);
}
