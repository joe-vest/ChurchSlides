using ChurchSlides.Domain;
using ChurchSlides.Engine.Audio;
using ChurchSlides.Storage;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The cue editor's own player (C4.2 decision 5): not the service's, and off while the service's audio plays, so the
/// church never hears two songs. Its <see cref="IAudioPlayer.Ended"/> and <see cref="BlockedChanged"/> are raised on
/// the UI thread.
/// </summary>
public interface IEditorAudio : IAudioPlayer
{
    /// <summary>The service's audio is playing: the editor may not play.</summary>
    bool IsBlocked { get; }

    /// <summary><see cref="IsBlocked"/> changed. When it became true, the editor's playback has already stopped.</summary>
    event Action? BlockedChanged;
}

/// <summary>
/// The waveform's peaks for the Audio tab (AUD-012, C5.2g decisions 3, 4, 6): a quick look in the cache, a slow read
/// in the background, and whether a service is presenting (no read starts then). <see cref="PresentingChanged"/> is
/// raised on the UI thread.
/// </summary>
public interface IWaveformSource
{
    /// <summary>The cached peaks of the file as it is now, or null.</summary>
    byte[]? Cached(LibraryRelativePath file);

    /// <summary>Decodes the file in the background at below-normal priority and caches the result; null for a missing or unreadable file.</summary>
    Task<byte[]?> ReadAsync(LibraryRelativePath file, CancellationToken cancel);

    /// <summary>A service is Live or rehearsing.</summary>
    bool IsPresenting { get; }

    event Action? PresentingChanged;
}

/// <summary>What the Audio tab needs from outside: the player, a file's length (null when it can't be opened, decision
/// 11), copying a chosen file into the Library (LIB-003) and the waveform (AUD-012; null draws none).</summary>
public sealed record EditorAudioTools(
    IEditorAudio Player,
    Func<LibraryRelativePath, TimeSpan?> LengthOf,
    Func<string, MediaImport> Import,
    IWaveformSource? Waveforms = null);
