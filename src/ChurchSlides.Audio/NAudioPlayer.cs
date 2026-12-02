using System.Runtime.InteropServices;
using ChurchSlides.Domain;
using ChurchSlides.Engine.Audio;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace ChurchSlides.Audio;

/// <summary>
/// The app's <see cref="IAudioPlayer"/> (C4.1 decisions 7 and 8): <c>Mp3FileReader</c>, streamed and primed after the
/// seek, to <c>WasapiPlayer</c> in shared mode at 50 ms on the Windows default device (following it when it changes).
/// The file and the output are opened per play and disposed on stop. Called on the UI thread; <see cref="Position"/>
/// and <see cref="IsPlaying"/> may be read from the poller's thread.
/// </summary>
public sealed class NAudioPlayer : IAudioPlayer, IDisposable
{
    private const int LatencyMs = 50;
    private const int DeviceInvalidated = unchecked((int)0x88890004); // AUDCLNT_E_DEVICE_INVALIDATED

    private readonly string libraryFolder;
    private readonly Action<string> log;
    private readonly Func<string, WaveStream> open;
    private readonly Func<IWavePlayer> createOutput;
    private readonly Func<WaveStream, PrimedReader> prime;
    private readonly Lock gate = new();
    private Playback? playback;
    private TimeSpan lastPosition;

    /// <param name="libraryFolder">Library-relative paths resolve under it.</param>
    /// <param name="log">Why a file didn't play or playback broke off (SAFE-006).</param>
    public NAudioPlayer(string libraryFolder, Action<string> log)
        : this(libraryFolder, log, path => new Mp3FileReader(path), CreateWasapi, reader => new PrimedReader(reader))
    {
    }

    internal NAudioPlayer(string libraryFolder, Action<string> log, Func<string, WaveStream> open, Func<IWavePlayer> createOutput, Func<WaveStream, PrimedReader> prime)
    {
        this.libraryFolder = libraryFolder;
        this.log = log;
        this.open = open;
        this.createOutput = createOutput;
        this.prime = prime;
    }

    public event Action<AudioEndReason>? Ended;

    /// <summary>
    /// The output's played position plus the file time playback started at, never below the start (AUD-018, C4.1
    /// decision 6: no latency offset). Where it stopped once the track has stopped or ended.
    /// </summary>
    public TimeSpan Position
    {
        get
        {
            lock (gate)
            {
                if (playback is { Finished: false } p)
                    lastPosition = p.Position() ?? lastPosition;
                return lastPosition;
            }
        }
    }

    public bool IsPlaying
    {
        get
        {
            lock (gate)
                return playback is { Finished: false };
        }
    }

    public AudioStartResult Play(LibraryRelativePath file, TimeSpan from, TimeSpan? until)
    {
        Stop();
        var path = file.ResolveUnder(libraryFolder);
        if (!File.Exists(path))
        {
            log($"Audio file missing: {path}");
            return AudioStartResult.Failed($"Audio file missing: {file.Value}");
        }

        WaveStream? reader = null;
        IWavePlayer? output = null;
        try
        {
            reader = open(path);
            reader.CurrentTime = from < reader.TotalTime ? from : reader.TotalTime;
            var start = reader.CurrentTime;
            var primed = prime(reader);
            primed.Prime();
            output = createOutput();
            output.Init(new SampleToWaveProvider(new TrimmedProvider(primed.ToSampleProvider(), start, until)));

            var started = new Playback(reader, output, start);
            output.PlaybackStopped += (_, e) => OnStopped(started, e.Exception);
            lock (gate)
            {
                playback = started;
                lastPosition = start;
            }
            output.Play();
            return AudioStartResult.Started(reader.TotalTime);
        }
        catch (Exception e)
        {
            log($"Audio file can't be played: {path}: {e}");
            lock (gate)
                playback = null;
            Release(output, reader);
            return AudioStartResult.Failed($"Audio file can't be played: {file.Value}");
        }
    }

    public void Stop()
    {
        Playback? stopping;
        lock (gate)
        {
            stopping = playback;
            if (stopping is { Finished: false })
                lastPosition = stopping.Position() ?? lastPosition;
            playback = null;
        }

        if (stopping is null)
            return;
        stopping.OnPurpose = true;
        Release(stopping.Output, stopping.Reader);
    }

    public void Dispose() => Stop();

    /// <summary>File time from the output's played bytes (AUD-018): never below where playback started.</summary>
    internal static TimeSpan PositionOf(TimeSpan start, long playedBytes, WaveFormat outputFormat) =>
        start + TimeSpan.FromSeconds(Math.Max(0, playedBytes) / (double)outputFormat.AverageBytesPerSecond);

    /// <summary>
    /// Stream routing (following the default device) can only be built asynchronously in NAudio 3.3. It is built on the
    /// thread pool and waited for, so the activation never needs the UI thread it would otherwise block.
    /// </summary>
    private static IWavePlayer CreateWasapi() =>
        Task.Run(() => new WasapiPlayerBuilder().WithSharedMode().WithEventSync().WithLatency(LatencyMs).WithDefaultDeviceStreamRouting().BuildAsync())
            .GetAwaiter().GetResult();

    /// <summary>The output stopped: at the end (ACT-016), on a device change or an error. Not raised for <see cref="Stop"/>.</summary>
    private void OnStopped(Playback stopped, Exception? error)
    {
        if (stopped.OnPurpose)
            return;
        lock (gate)
        {
            if (!ReferenceEquals(stopped, playback))
                return;
            stopped.Finished = true;
        }

        var reason = error switch
        {
            null => AudioEndReason.ReachedEnd,
            COMException { HResult: DeviceInvalidated } => AudioEndReason.DeviceChanged,
            _ => AudioEndReason.Failed,
        };
        if (error is not null)
            log($"Audio stopped ({reason}): {error}");
        Ended?.Invoke(reason);
    }

    private static void Release(IWavePlayer? output, WaveStream? reader)
    {
        try
        {
            output?.Stop();
            output?.Dispose();
        }
        catch (Exception e) when (e is COMException or InvalidOperationException or ObjectDisposedException)
        {
            // The device is already gone; nothing to release.
        }
        reader?.Dispose();
    }

    private sealed class Playback(WaveStream reader, IWavePlayer output, TimeSpan start)
    {
        public WaveStream Reader => reader;
        public IWavePlayer Output => output;

        /// <summary>Stopped by <see cref="NAudioPlayer.Stop"/>: its stop event is not an end.</summary>
        public volatile bool OnPurpose;

        /// <summary>Ended by itself or broke off; under the player's lock.</summary>
        public bool Finished { get; set; }

        /// <summary>Null when the output can't answer (the device is gone; its stop event follows).</summary>
        public TimeSpan? Position()
        {
            try
            {
                var position = (IWavePosition)output;
                return PositionOf(start, position.GetPosition(), position.OutputWaveFormat);
            }
            catch (Exception e) when (e is COMException or InvalidOperationException or ObjectDisposedException)
            {
                return null;
            }
        }
    }
}
