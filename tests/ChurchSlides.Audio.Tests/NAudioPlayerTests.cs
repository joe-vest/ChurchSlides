using System.Runtime.InteropServices;
using ChurchSlides.Domain;
using ChurchSlides.Engine.Audio;
using NAudio.Wave;

namespace ChurchSlides.Audio.Tests;

/// <summary><see cref="NAudioPlayer"/> on a fake file and a fake output: no sound device is touched.</summary>
public sealed class NAudioPlayerTests : IDisposable
{
    private static readonly LibraryRelativePath Song = LibraryRelativePath.Create("media/audio/song.mp3");

    private readonly string folder = Path.Combine(Path.GetTempPath(), "churchslides-audio-" + Guid.NewGuid().ToString("N"));
    private readonly List<string> log = [];
    private readonly List<FakeOutput> outputs = [];
    private readonly List<FakeStream> streams = [];
    private readonly NAudioPlayer player;

    public NAudioPlayerTests()
    {
        Directory.CreateDirectory(Path.Combine(folder, "media", "audio"));
        File.WriteAllText(Song.ResolveUnder(folder), "not read: the fake stream stands in");
        player = new NAudioPlayer(folder, log.Add, _ => Add(streams, new FakeStream(TimeSpan.FromMinutes(4))), () => Add(outputs, new FakeOutput()),
            reader => new PrimedReader(reader, () => TimeSpan.Zero, () => { }));
    }

    public void Dispose()
    {
        player.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    private static T Add<T>(List<T> list, T item)
    {
        list.Add(item);
        return item;
    }

    [Fact]
    public void AUD_018_position_is_output_position_plus_start()
    {
        var result = player.Play(Song, TimeSpan.FromSeconds(2.4), null);
        var output = Assert.Single(outputs);

        Assert.True(result.IsStarted);
        Assert.Equal(TimeSpan.FromMinutes(4), result.Length);
        Assert.True(player.IsPlaying);
        Assert.Equal(PlaybackState.Playing, output.PlaybackState);
        output.PlayedBytes = output.OutputWaveFormat.AverageBytesPerSecond * 3L;
        Assert.Equal(TimeSpan.FromSeconds(5.4), player.Position);
    }

    [Fact]
    public void AUD_018_position_is_never_below_the_start()
    {
        player.Play(Song, TimeSpan.FromSeconds(10), null);

        outputs[0].PlayedBytes = -4096;

        Assert.Equal(TimeSpan.FromSeconds(10), player.Position);
    }

    [Fact]
    public void AUD_018_position_stays_where_it_stopped()
    {
        player.Play(Song, TimeSpan.Zero, null);
        outputs[0].PlayedBytes = outputs[0].OutputWaveFormat.AverageBytesPerSecond;

        player.Stop();
        outputs[0].PlayedBytes = 0;

        Assert.False(player.IsPlaying);
        Assert.Equal(TimeSpan.FromSeconds(1), player.Position);
        Assert.True(outputs[0].IsDisposed);
        Assert.True(streams[0].IsDisposed);
    }

    [Fact]
    public void AUD_002_play_again_stops_the_old_output_and_opens_a_new_one()
    {
        player.Play(Song, TimeSpan.Zero, null);
        player.Play(Song, TimeSpan.FromSeconds(5), null);

        Assert.Equal(2, outputs.Count);
        Assert.True(outputs[0].IsDisposed);
        Assert.False(outputs[1].IsDisposed);
        Assert.Equal(TimeSpan.FromSeconds(5), player.Position);
    }

    [Fact]
    public void ACT_016_reaching_the_end_raises_ended_and_stop_does_not()
    {
        var ended = new List<AudioEndReason>();
        player.Ended += ended.Add;

        player.Play(Song, TimeSpan.Zero, null);
        player.Stop();
        Assert.Empty(ended); // Stop never raises Ended

        player.Play(Song, TimeSpan.Zero, null);
        outputs[1].RunOut(null);

        Assert.Equal([AudioEndReason.ReachedEnd], ended);
        Assert.False(player.IsPlaying);
    }

    [Fact]
    public void SAFE_006_a_device_change_or_error_ends_with_its_reason_and_is_logged()
    {
        var ended = new List<AudioEndReason>();
        player.Ended += ended.Add;

        player.Play(Song, TimeSpan.Zero, null);
        outputs[0].RunOut(new COMException("gone", unchecked((int)0x88890004)));
        player.Play(Song, TimeSpan.Zero, null);
        outputs[1].RunOut(new InvalidOperationException("broken"));

        Assert.Equal([AudioEndReason.DeviceChanged, AudioEndReason.Failed], ended);
        Assert.Equal(2, log.Count);
    }

    [Fact]
    public void SAFE_006_a_missing_file_fails_with_the_library_path_and_logs_the_full_one()
    {
        var result = player.Play(LibraryRelativePath.Create("media/audio/gone.mp3"), TimeSpan.Zero, null);

        Assert.False(result.IsStarted);
        Assert.Equal("Audio file missing: media/audio/gone.mp3", result.FailureNotice);
        Assert.False(player.IsPlaying);
        Assert.Empty(outputs);
        Assert.Contains(folder, Assert.Single(log));
    }

    [Fact]
    public void SAFE_006_a_file_that_will_not_open_fails_and_is_logged()
    {
        using var broken = new NAudioPlayer(folder, log.Add, _ => throw new InvalidDataException("not an MP3"), () => new FakeOutput(), reader => new PrimedReader(reader));

        var result = broken.Play(Song, TimeSpan.Zero, null);

        Assert.False(result.IsStarted);
        Assert.Equal("Audio file can't be played: media/audio/song.mp3", result.FailureNotice);
        Assert.Contains("not an MP3", Assert.Single(log));
    }

    [Fact]
    public void AUD_003_the_output_is_fed_up_to_trim_end()
    {
        player.Play(Song, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(3));

        var bytes = outputs[0].Drain();

        Assert.Equal(1000 * sizeof(float), bytes); // 1 s of float samples at 1000 a second, mono
    }

    /// <summary>An output that plays nothing: the test sets the played count and ends it.</summary>
    private sealed class FakeOutput : IWavePlayer, IWavePosition
    {
        private IWaveProvider? source;

        public long PlayedBytes { get; set; }
        public bool IsDisposed { get; private set; }
        public PlaybackState PlaybackState { get; private set; }
        public float Volume { get; set; } = 1;
        public WaveFormat OutputWaveFormat => source!.WaveFormat;

        public event EventHandler<StoppedEventArgs>? PlaybackStopped;

        public void Init(IWaveProvider waveProvider) => source = waveProvider;
        public void Play() => PlaybackState = PlaybackState.Playing;
        public void Pause() => PlaybackState = PlaybackState.Paused;

        public void Stop()
        {
            if (PlaybackState == PlaybackState.Stopped) return;
            PlaybackState = PlaybackState.Stopped;
            PlaybackStopped?.Invoke(this, new StoppedEventArgs());
        }

        public long GetPosition() => PlayedBytes;

        public void RunOut(Exception? error)
        {
            PlaybackState = PlaybackState.Stopped;
            PlaybackStopped?.Invoke(this, new StoppedEventArgs(error));
        }

        public int Drain()
        {
            var buffer = new byte[4000];
            var total = 0;
            for (int read; (read = source!.Read(buffer)) > 0;)
                total += read;
            return total;
        }

        public void Dispose() => IsDisposed = true;
    }
}
