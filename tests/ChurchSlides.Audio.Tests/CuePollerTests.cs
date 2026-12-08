using ChurchSlides.Domain;
using ChurchSlides.Engine.Audio;

namespace ChurchSlides.Audio.Tests;

/// <summary>The poller's posting rule (C4.1 decision 5), one <c>Poll</c> at a time with no thread and no sound.</summary>
public sealed class CuePollerTests
{
    private readonly FakePlayer player = new();
    private readonly CountingContext context = new();
    private TimeSpan? nextCue;
    private int reports;

    private CuePoller Poller() => new(player, () => nextCue, context, () => reports++);

    private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(ms);

    [Fact]
    public void AUD_018_posts_only_when_a_cue_is_due_or_each_second()
    {
        using var poller = Poller();
        player.IsPlaying = true;
        nextCue = Ms(2500);

        var posts = new List<int>();
        for (var ms = 0; ms <= 3000; ms += 10)
        {
            player.Position = Ms(ms);
            if (ms == 2600)
                nextCue = Ms(4000); // the session crossed the Cue
            var before = context.Posts;
            Assert.True(poller.Poll());
            if (context.Posts > before)
                posts.Add(ms);
        }

        Assert.Equal([0, 1000, 2000, 2500, 3000], posts); // the first second, each second, the Cue once
        Assert.Equal(5, reports);
    }

    [Fact]
    public void AUD_018_nothing_is_posted_while_nothing_plays()
    {
        using var poller = Poller();
        nextCue = Ms(0);

        Assert.False(poller.Poll());
        Assert.Equal(0, context.Posts);
    }

    [Fact]
    public void AUD_013_after_a_restart_the_same_cue_is_posted_again()
    {
        using var poller = Poller();
        player.IsPlaying = true;
        nextCue = Ms(500);
        player.Position = Ms(600);
        poller.Poll();

        player.Position = Ms(0); // Restart: back to Trim Start, same Cues
        poller.Poll();
        player.Position = Ms(600);
        poller.Poll();

        Assert.Equal(2, context.Posts); // the Cue, then the same Cue again
    }

    [Fact]
    public void SAFE_006_a_throwing_player_position_is_logged_and_polling_goes_on()
    {
        var failures = new List<Exception>();
        using var reported = new ManualResetEventSlim();
        using var poller = new CuePoller(player, () => nextCue, context, () => reported.Set(), e => { lock (failures) failures.Add(e); });
        player.IsPlaying = true;
        player.PositionFails = true;

        poller.Wake(); // on a background thread an exception would end the process
        Assert.True(SpinWait.SpinUntil(() => { lock (failures) return failures.Count > 0; }, 5000));
        Assert.False(reported.IsSet);

        player.PositionFails = false;
        Assert.True(reported.Wait(5000)); // it polled again
        lock (failures)
            Assert.IsType<InvalidOperationException>(failures[0]);
    }

    private sealed class CountingContext : SynchronizationContext
    {
        private int posts;

        public int Posts => Volatile.Read(ref posts);

        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref posts);
            d(state);
        }
    }

    private sealed class FakePlayer : IAudioPlayer
    {
        private TimeSpan position;

        public TimeSpan Position
        {
            get => PositionFails ? throw new InvalidOperationException("position fault") : position;
            set => position = value;
        }

        private volatile bool positionFails;
        private volatile bool isPlaying;

        /// <summary>Read on the poller's thread in the SAFE-006 test.</summary>
        public bool PositionFails { get => positionFails; set => positionFails = value; }

        public bool IsPlaying { get => isPlaying; set => isPlaying = value; }

        public event Action<AudioEndReason>? Ended { add { } remove { } }

        public AudioStartResult Play(LibraryRelativePath file, TimeSpan from, TimeSpan? until, double volume) => throw new NotSupportedException();
        public void Stop() => throw new NotSupportedException();
        public void FadeOut() => throw new NotSupportedException();
        public void SetVolume(double volume) => throw new NotSupportedException();
    }
}
