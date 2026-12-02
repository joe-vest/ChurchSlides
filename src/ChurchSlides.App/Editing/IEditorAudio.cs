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

/// <summary>What the Audio tab needs from outside: the player, a file's length (null when it can't be opened, decision
/// 11) and copying a chosen file into the Library (LIB-003).</summary>
public sealed record EditorAudioTools(
    IEditorAudio Player,
    Func<LibraryRelativePath, TimeSpan?> LengthOf,
    Func<string, MediaImport> Import);
