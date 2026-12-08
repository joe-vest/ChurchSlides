using ChurchSlides.Domain;
using ChurchSlides.Engine.Audio;

namespace ChurchSlides.Engine.Tests;

/// <summary>
/// An <see cref="IAudioPlayer"/> with no sound: the test sets <see cref="Position"/> and ends the track by hand. Each
/// play, stop and fade is written to <c>log</c> ("play a.mp3 2-60", "play a.mp3 2-60 80%" below full volume, "stop",
/// "fade", "cut fading" when a play or stop cuts a fade, "volume 50%"), so tests see it in order with the session's events.
/// Shared with the App tests.
/// </summary>
internal sealed class FakeAudioPlayer(Action<string> log) : IAudioPlayer
{
    public static readonly TimeSpan FileLength = TimeSpan.FromMinutes(4);

    /// <summary>Files that fail to open, as a missing file would.</summary>
    public HashSet<string> Missing { get; } = [];

    public TimeSpan Position { get; set; }

    public bool IsPlaying { get; private set; }

    /// <summary>A <see cref="FadeOut"/> is still sounding (AUD-022).</summary>
    public bool IsFading { get; private set; }

    public event Action<AudioEndReason>? Ended;

    public AudioStartResult Play(LibraryRelativePath file, TimeSpan from, TimeSpan? until, double volume)
    {
        CutFade();
        if (Missing.Contains(file.Value)) return AudioStartResult.Failed($"Audio file missing: {file.Value}");

        IsPlaying = true;
        Position = from;
        log($"play {file.Value} {from.TotalSeconds}-{until?.TotalSeconds.ToString() ?? "end"}{(volume < 1 ? $" {Percent(volume)}" : "")}");
        return AudioStartResult.Started(FileLength);
    }

    public void Stop()
    {
        CutFade();
        if (!IsPlaying) return;
        IsPlaying = false;
        log("stop");
    }

    public void FadeOut()
    {
        if (!IsPlaying) return;
        CutFade();
        IsPlaying = false;
        IsFading = true;
        log("fade");
    }

    public void SetVolume(double volume)
    {
        if (IsPlaying) log($"volume {Percent(volume)}");
    }

    private static string Percent(double volume) => $"{Math.Round(volume * 100)}%";

    private void CutFade()
    {
        if (!IsFading) return;
        IsFading = false;
        log("cut fading");
    }

    /// <summary>The track runs out by itself or breaks off. Engine tests then report it to the session as the App would.</summary>
    public void RunOut(AudioEndReason reason = AudioEndReason.ReachedEnd)
    {
        IsPlaying = false;
        IsFading = false;
        Ended?.Invoke(reason);
    }
}
