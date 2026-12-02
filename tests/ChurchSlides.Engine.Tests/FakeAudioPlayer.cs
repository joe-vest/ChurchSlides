using ChurchSlides.Domain;
using ChurchSlides.Engine.Audio;

namespace ChurchSlides.Engine.Tests;

/// <summary>
/// An <see cref="IAudioPlayer"/> with no sound: the test sets <see cref="Position"/> and ends the track by hand. Each
/// play and stop is written to <c>log</c> ("play a.mp3 2-60", "stop"), so tests see it in order with the session's events.
/// Shared with the App tests.
/// </summary>
internal sealed class FakeAudioPlayer(Action<string> log) : IAudioPlayer
{
    public static readonly TimeSpan FileLength = TimeSpan.FromMinutes(4);

    /// <summary>Files that fail to open, as a missing file would.</summary>
    public HashSet<string> Missing { get; } = [];

    public TimeSpan Position { get; set; }

    public bool IsPlaying { get; private set; }

    public event Action<AudioEndReason>? Ended;

    public AudioStartResult Play(LibraryRelativePath file, TimeSpan from, TimeSpan? until)
    {
        if (Missing.Contains(file.Value)) return AudioStartResult.Failed($"Audio file missing: {file.Value}");

        IsPlaying = true;
        Position = from;
        log($"play {file.Value} {from.TotalSeconds}-{until?.TotalSeconds.ToString() ?? "end"}");
        return AudioStartResult.Started(FileLength);
    }

    public void Stop()
    {
        if (!IsPlaying) return;
        IsPlaying = false;
        log("stop");
    }

    /// <summary>The track runs out by itself or breaks off. Engine tests then report it to the session as the App would.</summary>
    public void RunOut(AudioEndReason reason = AudioEndReason.ReachedEnd)
    {
        IsPlaying = false;
        Ended?.Invoke(reason);
    }
}
