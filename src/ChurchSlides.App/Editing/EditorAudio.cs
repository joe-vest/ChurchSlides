using System.Windows.Threading;
using ChurchSlides.Domain;
using ChurchSlides.Engine.Audio;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The editors' own player (C4.2 decision 5), shared by every open Show editor: one plays at a time. Each editor gets
/// its own <see cref="IEditorAudio"/> from <see cref="NewHandle"/>; when another editor's Play takes the player over,
/// the editor that was playing sees <see cref="IAudioPlayer.Ended"/>. While the service's audio plays the editors are
/// blocked and their playback is stopped, so the church never hears two songs. Use on the UI thread.
/// </summary>
public sealed class EditorAudio
{
    private readonly IAudioPlayer player;
    private readonly Dispatcher dispatcher;
    private Handle? owner;
    private int playCount;

    /// <param name="player">The editors' player, not the service's. Its <see cref="IAudioPlayer.Ended"/> may come on another thread.</param>
    public EditorAudio(IAudioPlayer player, Dispatcher dispatcher)
    {
        this.player = player;
        this.dispatcher = dispatcher;
        player.Ended += OnEnded;
    }

    /// <summary>The service's audio is playing.</summary>
    public bool IsBlocked { get; private set; }

    private event Action? BlockedChanged;

    /// <summary>A player for one editor window.</summary>
    public IEditorAudio NewHandle() => new Handle(this);

    /// <summary>The service's audio started or stopped. Starting stops the editors' playback first (decision 5).</summary>
    public void SetBlocked(bool blocked)
    {
        if (blocked == IsBlocked) return;
        if (blocked) owner?.Stop();
        IsBlocked = blocked;
        BlockedChanged?.Invoke();
    }

    private void OnEnded(AudioEndReason reason)
    {
        var count = Volatile.Read(ref playCount);
        dispatcher.BeginInvoke(() =>
        {
            if (count != playCount || owner is not { } ended) return; // a later play has taken over
            ended.LastPosition = player.Position;
            ended.RaiseEnded(reason);
        });
    }

    private sealed class Handle(EditorAudio shared) : IEditorAudio
    {
        /// <summary>Where this editor's playback stopped, once another editor took the player or it stopped.</summary>
        public TimeSpan LastPosition { get; set; }

        public event Action<AudioEndReason>? Ended;

        public event Action? BlockedChanged
        {
            add => shared.BlockedChanged += value;
            remove => shared.BlockedChanged -= value;
        }

        public bool IsBlocked => shared.IsBlocked;

        private bool Owns => ReferenceEquals(shared.owner, this);

        public TimeSpan Position => Owns ? shared.player.Position : LastPosition;

        public bool IsPlaying => Owns && shared.player.IsPlaying;

        public AudioStartResult Play(LibraryRelativePath file, TimeSpan from, TimeSpan? until, double volume)
        {
            if (shared.IsBlocked) return AudioStartResult.Failed(AudioTabViewModel.BlockedReason);

            var takenFrom = shared.owner is { } previous && !ReferenceEquals(previous, this) ? previous : null;
            if (takenFrom is not null) takenFrom.LastPosition = shared.player.Position;
            Interlocked.Increment(ref shared.playCount);
            shared.owner = this;
            var result = shared.player.Play(file, from, until, volume);
            if (!result.IsStarted) shared.owner = null;
            takenFrom?.RaiseEnded(AudioEndReason.ReachedEnd);
            return result;
        }

        public void Stop()
        {
            if (!Owns) return;
            shared.player.Stop();
            LastPosition = shared.player.Position;
            shared.owner = null;
        }

        /// <summary>The editors' player cuts at once (C10.3 decision 9): the editor stops to check where it is.</summary>
        public void FadeOut() => Stop();

        public void SetVolume(double volume)
        {
            if (Owns) shared.player.SetVolume(volume);
        }

        public void RaiseEnded(AudioEndReason reason) => Ended?.Invoke(reason);
    }
}
