using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Audio;
using ChurchSlides.Engine.Tests;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>
/// The Show editor's Audio tab (C4.2a) on the sample song (four slides) with a fake player: the test moves the
/// position by hand. Files are 4 minutes long unless missing.
/// </summary>
public sealed class AudioTabViewModelTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-audio-" + Guid.NewGuid().ToString("N"));
    private readonly FakePrompts prompts = new();
    private readonly FakeEditorAudio player;
    private readonly FolderLibrary library;
    private readonly FileDraftStore drafts;
    private readonly List<string> log = [];
    private readonly HashSet<string> missing = [];
    private int lengthReads;
    private readonly FakeWaveforms waveforms = new();

    public AudioTabViewModelTests()
    {
        player = new FakeEditorAudio(log);
        library = new FolderLibrary(Path.Combine(root, "Library"));
        Assert.Empty(SampleLibrary.Write(library));
        drafts = new FileDraftStore(new LocalDataPaths(Path.Combine(root, "Local")));
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    /// <summary>The fake player with the block the composition sets while the service's audio plays.</summary>
    private sealed class FakeEditorAudio(List<string> log) : IEditorAudio
    {
        public readonly FakeAudioPlayer Inner = new(log.Add);

        public bool IsBlocked { get; private set; }

        public TimeSpan Position
        {
            get => Inner.Position;
            set => Inner.Position = value;
        }

        public bool IsPlaying => Inner.IsPlaying;

        public event Action? BlockedChanged;

        public event Action<AudioEndReason>? Ended
        {
            add => Inner.Ended += value;
            remove => Inner.Ended -= value;
        }

        public AudioStartResult Play(LibraryRelativePath file, TimeSpan from, TimeSpan? until, double volume) => Inner.Play(file, from, until, volume);

        public void Stop() => Inner.Stop();

        public void FadeOut() => Inner.Stop(); // as EditorAudio's handle (C10.3 decision 9)

        public void SetVolume(double volume) => Inner.SetVolume(volume);

        /// <summary>The operator pressed Play: the editor's playback stops first, as the composition does it.</summary>
        public void Block(bool blocked)
        {
            if (blocked) Inner.Stop();
            IsBlocked = blocked;
            BlockedChanged?.Invoke();
        }
    }

    /// <summary>Waveforms with a cache the test fills and reads the test finishes by hand.</summary>
    private sealed class FakeWaveforms : IWaveformSource
    {
        public readonly Dictionary<string, byte[]> Cache = [];
        public readonly List<(string File, TaskCompletionSource<byte[]?> Done, CancellationToken Cancel)> Reads = [];

        public bool IsPresenting { get; private set; }

        public event Action? PresentingChanged;

        public byte[]? Cached(LibraryRelativePath file) => Cache.GetValueOrDefault(file.Value!);

        public Task<byte[]?> ReadAsync(LibraryRelativePath file, CancellationToken cancel)
        {
            var done = new TaskCompletionSource<byte[]?>();
            Reads.Add((file.Value!, done, cancel));
            return done.Task;
        }

        /// <summary>The read finishes and, as the real source does, stores what it read.</summary>
        public void Finish(int read, byte[]? peaks)
        {
            if (peaks is not null) Cache[Reads[read].File] = peaks;
            Reads[read].Done.SetResult(peaks);
        }

        public void SetPresenting(bool presenting)
        {
            IsPresenting = presenting;
            PresentingChanged?.Invoke();
        }
    }

    private static readonly byte[] SomePeaks = [.. Enumerable.Repeat((byte)100, 2000)];

    private static TimeSpan Sec(double s) => TimeSpan.FromSeconds(s);

    private void Run(Action<ShowEditorViewModel, AudioTabViewModel> test) => Sta.Run(() =>
    {
        var loaded = LoadedLibrary.Load(library);
        var session = ShowEditSession.Open(library, drafts, SampleLibrary.AmazingGraceId, new FakeClock(), null, out var problem)
            ?? throw new InvalidOperationException(problem);
        var tools = new EditorAudioTools(
            player,
            path =>
            {
                lengthReads++;
                return missing.Contains(path.Value) ? null : FakeAudioPlayer.FileLength;
            },
            file => MediaFiles.Import(library.Layout, file, MediaFileKind.Audio),
            waveforms);
        var vm = new ShowEditorViewModel(session, loaded, prompts, audio: tools);
        test(vm, vm.Audio);
    });

    private string Mp3OutsideTheLibrary(string name = "amazing-grace.mp3")
    {
        var folder = Path.Combine(root, "Music");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        File.WriteAllBytes(path, [0xFF, 0xFB, 0x90, 0x00]);
        return path;
    }

    /// <summary>Attaches an MP3 through Choose file….</summary>
    private void Attach(AudioTabViewModel tab, string name = "amazing-grace.mp3")
    {
        prompts.AudioFiles.Enqueue(Mp3OutsideTheLibrary(name));
        tab.ChooseFile();
    }

    private static Id<Slide> SlideId(ShowEditorViewModel vm, int number) => vm.Show.Slides[number - 1].Id;

    private static TimeSpan? CueOf(ShowEditorViewModel vm, int number) => AudioEditing.CueOf(vm.Show, SlideId(vm, number))?.Position;

    [Fact]
    public void AUD_001_choose_file_copies_into_media_audio_attaches_it_and_ACT_042_checks_the_start_box() => Run((vm, tab) =>
    {
        Assert.False(tab.HasAudio);

        Attach(tab);

        Assert.Equal("media/audio/amazing-grace.mp3", vm.Show.Audio!.MediaPath.Value);
        Assert.True(File.Exists(Path.Combine(library.Layout.Root, "media", "audio", "amazing-grace.mp3")));
        Assert.True(tab.StartsWithShow);
        Assert.Equal("4:00.0", tab.LengthText);
        Assert.Equal(["start", "", "", ""], tab.Rows.Select(r => r.CueText));

        tab.StartsWithShow = false;
        Assert.False(AudioEditing.HasStartAction(vm.Show));
        vm.Undo();
        Assert.True(tab.StartsWithShow);
    });

    [Fact]
    public void AUD_001_remove_drops_the_track_and_is_one_undo_step() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.Play();

        tab.Remove();

        Assert.Null(vm.Show.Audio);
        Assert.False(tab.IsPlaying);
        Assert.Equal("stop", log[^1]);
        vm.Undo();
        Assert.True(tab.HasAudio);
    });

    [Fact]
    public void AUD_008_space_while_playing_sets_the_next_slides_cue_and_shows_it() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.Play();
        Assert.Equal(0, tab.PreviewSlideIndex);

        player.Position = Sec(12);
        tab.Tick();
        Assert.True(tab.Tap());

        Assert.Equal(Sec(12), CueOf(vm, 2));
        Assert.Equal(1, tab.PreviewSlideIndex);
        Assert.Equal(1, tab.SelectedRowIndex);
        Assert.Equal("0:12.0", tab.Rows[1].CueText);

        player.Position = Sec(41.7);
        Assert.True(tab.Tap());
        Assert.Equal(Sec(41.7), CueOf(vm, 3));
        Assert.Equal(2, tab.PreviewSlideIndex);
        Assert.Equal("0:41.7", tab.PositionText);
    });

    [Fact]
    public void AUD_008_each_tap_is_one_undo_step() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.Play();
        player.Position = Sec(12);
        tab.Tap();
        player.Position = Sec(20);
        tab.Tap();

        vm.Undo();

        Assert.Equal(Sec(12), CueOf(vm, 2));
        Assert.Null(CueOf(vm, 3));
        vm.Undo();
        Assert.Null(CueOf(vm, 2));
        Assert.True(vm.Show.Audio is not null);
    });

    [Fact]
    public void AUD_008_space_does_nothing_when_stopped_or_on_the_last_slide() => Run((vm, tab) =>
    {
        Attach(tab);
        Assert.False(tab.Tap());

        tab.Play();
        for (var n = 2; n <= 4; n++)
        {
            player.Position = Sec(n * 10);
            Assert.True(tab.Tap());
        }
        player.Position = Sec(50);
        Assert.False(tab.Tap());
        Assert.Equal(3, vm.Show.Audio!.Cues.Length);
    });

    [Fact]
    public void AUD_010_click_plays_from_the_point_to_trim_end() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.TrimStartText = "0:02";
        tab.TrimEndText = "3:00";

        tab.Seek(Sec(30));
        Assert.Equal("play media/audio/amazing-grace.mp3 30-180", log[^1]);

        tab.Seek(Sec(200)); // after Trim End: to the file's end
        Assert.Equal("play media/audio/amazing-grace.mp3 200-end", log[^1]);

        tab.Play();
        Assert.Equal("play media/audio/amazing-grace.mp3 2-180", log[^1]);
        Assert.True(tab.IsPlaying);
        tab.Stop();
        Assert.False(tab.IsPlaying);
    });

    [Fact]
    public void AUD_010_preview_follows_cues_by_crossing_while_playing() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.MoveCue(SlideId(vm, 2), Sec(10));
        tab.MoveCue(SlideId(vm, 3), Sec(20));

        tab.Seek(Sec(15));
        Assert.Equal(1, tab.PreviewSlideIndex);

        player.Position = Sec(19.9);
        tab.Tick();
        Assert.Equal(1, tab.PreviewSlideIndex);
        player.Position = Sec(20);
        tab.Tick();
        Assert.Equal(2, tab.PreviewSlideIndex);
        Assert.Equal("0:20.0", tab.PositionText);
    });

    [Fact]
    public void AUD_010_a_stale_later_cue_behind_the_position_does_not_jump_the_preview() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.MoveCue(SlideId(vm, 2), Sec(10));
        tab.MoveCue(SlideId(vm, 3), Sec(20));
        tab.Seek(Sec(25));
        Assert.Equal(2, tab.PreviewSlideIndex);

        tab.Rows[3].CueText = "0:22"; // slide 4's Cue, behind the position: it isn't crossed, so it doesn't show
        player.Position = Sec(26);
        tab.Tick();
        Assert.Equal(2, tab.PreviewSlideIndex);

        tab.Seek(Sec(21)); // a click before it: crossing it now shows slide 4
        player.Position = Sec(22);
        tab.Tick();
        Assert.Equal(3, tab.PreviewSlideIndex);
    });

    [Fact]
    public void AUD_011_typed_cue_applies_and_bad_text_flags_the_row() => Run((vm, tab) =>
    {
        Attach(tab);

        tab.Rows[1].CueText = "83.4";
        Assert.Equal(Sec(83.4), CueOf(vm, 2));
        Assert.Equal("1:23.4", tab.Rows[1].CueText);
        Assert.False(tab.Rows[1].HasError);

        tab.Rows[1].CueText = "1:7x";
        Assert.True(tab.Rows[1].HasError);
        Assert.Equal("1:7x", tab.Rows[1].CueText);
        Assert.Equal(Sec(83.4), CueOf(vm, 2));

        tab.Rows[0].CueText = "0:05"; // the first slide has no Cue
        Assert.Null(CueOf(vm, 1));

        tab.SelectedRowIndex = 1;
        tab.Nudge(-0.5);
        Assert.Equal(Sec(82.9), CueOf(vm, 2));
        tab.Nudge(0.1);
        Assert.Equal(Sec(83.0), CueOf(vm, 2));
        tab.ClearCue();
        Assert.Null(CueOf(vm, 2));
        vm.Undo();
        Assert.Equal(Sec(83.0), CueOf(vm, 2));
    });

    [Fact]
    public void AUD_003_typed_trim_applies_and_a_bad_or_refused_entry_turns_red() => Run((vm, tab) =>
    {
        Attach(tab);

        tab.TrimStartText = "0:02.4";
        Assert.Equal(Sec(2.4), vm.Show.Audio!.TrimStart);
        Assert.False(tab.TrimStartError);

        tab.TrimEndText = "0:03";
        Assert.True(tab.TrimEndError);
        Assert.Equal("0:03", tab.TrimEndText);
        Assert.Null(vm.Show.Audio.TrimEnd);

        tab.TrimEndText = "nope";
        Assert.True(tab.TrimEndError);

        tab.TrimEndText = "3:58";
        Assert.False(tab.TrimEndError);
        Assert.Equal(Sec(238), vm.Show.Audio.TrimEnd);

        tab.TrimStartText = "";
        Assert.Null(vm.Show.Audio.TrimStart);
    });

    [Fact]
    public void AUD_009_drag_is_one_undo_step_on_release() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.MoveCue(SlideId(vm, 2), Sec(10));
        tab.MoveCue(SlideId(vm, 2), Sec(12));
        tab.MoveTrimEnd(Sec(100));
        tab.MoveTrimStart(Sec(150)); // stops a second before Trim End

        Assert.Equal(Sec(99), vm.Show.Audio!.TrimStart);
        vm.Undo();
        Assert.Null(vm.Show.Audio!.TrimStart);
        vm.Undo();
        Assert.Null(vm.Show.Audio!.TrimEnd);
        vm.Undo();
        Assert.Equal(Sec(10), CueOf(vm, 2));
    });

    [Fact]
    public void AUD_005_cues_outside_the_trim_are_kept_and_dimmed() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.MoveCue(SlideId(vm, 2), Sec(10));
        tab.MoveCue(SlideId(vm, 3), Sec(50));

        tab.TrimStartText = "0:20";

        Assert.True(tab.Rows[1].IsOutsideTrim);
        Assert.False(tab.Rows[2].IsOutsideTrim);
        Assert.Equal([true, false], tab.Markers.Select(m => m.IsOutsideTrim));
        Assert.Equal(Sec(10), CueOf(vm, 2));
    });

    [Fact]
    public void Play_is_off_while_the_service_audio_plays() => Run((vm, tab) =>
    {
        Attach(tab);
        player.Block(true);

        Assert.False(tab.CanPlay);
        Assert.Equal(AudioTabViewModel.BlockedReason, tab.PlayOffReason);
        tab.Play();
        tab.Seek(Sec(10));
        Assert.DoesNotContain(log, l => l.StartsWith("play", StringComparison.Ordinal));

        player.Block(false);
        Assert.True(tab.CanPlay);
    });

    [Fact]
    public void Play_is_off_while_the_service_audio_plays_and_the_operator_play_stops_editor_playback() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.Play();

        player.Block(true);

        Assert.False(tab.IsPlaying);
        Assert.False(player.IsPlaying);
    });

    [Fact]
    public void Leaving_the_tab_or_closing_the_editor_stops_playback() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.Play();
        tab.Leave();
        Assert.False(player.IsPlaying);

        tab.Play();
        tab.Dispose();
        Assert.False(player.IsPlaying);
    });

    [Fact]
    public void AUD_010_the_track_running_out_stops_the_editor() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.Play();
        player.Position = Sec(240);

        player.Inner.RunOut();

        Assert.False(tab.IsPlaying);
        Assert.Equal("4:00.0", tab.PositionText);
    });

    [Fact]
    public void SAFE_006_missing_file_shows_the_notice_and_keeps_typing() => Run((vm, tab) =>
    {
        missing.Add("media/audio/amazing-grace.mp3");
        Attach(tab);

        Assert.True(tab.IsFileMissing);
        Assert.Contains("Audio file missing: media/audio/amazing-grace.mp3", tab.Notices);
        Assert.False(tab.CanPlay);
        tab.Play();
        Assert.Empty(log);

        tab.Rows[1].CueText = "0:30";
        Assert.Equal(Sec(30), CueOf(vm, 2));
    });

    [Fact]
    public void SVC_025_first_cue_on_a_show_with_skips_shows_the_note() => Run((vm, tab) =>
    {
        vm.SetSkipped(3, true);
        Attach(tab);

        tab.Rows[1].CueText = "0:10";

        Assert.All(vm.Show.Slides, s => Assert.False(s.SkippedByDefault));
        Assert.Contains(AudioTabViewModel.SkipNote, tab.Notices);
        Assert.False(vm.CanSkip);

        vm.Undo(); // the marks come back with the undo, and the note goes
        Assert.True(vm.Show.Slides[3].SkippedByDefault);
        Assert.DoesNotContain(AudioTabViewModel.SkipNote, tab.Notices);
    });

    [Fact]
    public void AUD_001_choosing_another_file_keeps_the_cues() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.MoveCue(SlideId(vm, 2), Sec(10));

        Attach(tab, "better.mp3");

        Assert.Equal("media/audio/better.mp3", vm.Show.Audio!.MediaPath.Value);
        Assert.Equal(Sec(10), CueOf(vm, 2));
    });

    // ---- Waveform (C5.2g) ----

    [Fact]
    public void AUD_012_peaks_come_from_the_cache_when_the_tab_is_shown() => Run((vm, tab) =>
    {
        Attach(tab);
        waveforms.Cache["media/audio/amazing-grace.mp3"] = SomePeaks;
        Assert.Null(tab.Peaks);

        tab.Enter();

        Assert.Same(SomePeaks, tab.Peaks);
        Assert.Empty(waveforms.Reads);
    });

    [Fact]
    public void AUD_012_otherwise_the_file_is_read_once_in_the_background() => Run((vm, tab) =>
    {
        tab.Enter();
        Attach(tab);
        Assert.Single(waveforms.Reads);
        Assert.Null(tab.Peaks);

        tab.Leave();
        tab.Enter();
        tab.StartsWithShow = false; // any other change
        Assert.Single(waveforms.Reads);

        waveforms.Finish(0, SomePeaks);
        Assert.Same(SomePeaks, tab.Peaks);
        Assert.Equal(SomePeaks, waveforms.Cache["media/audio/amazing-grace.mp3"]);

        tab.Leave();
        tab.Enter();
        Assert.Single(waveforms.Reads);
    });

    [Fact]
    public void AUD_012_nothing_is_read_until_the_tab_is_shown() => Run((vm, tab) =>
    {
        Attach(tab);

        Assert.Empty(waveforms.Reads);
        tab.Enter();
        Assert.Single(waveforms.Reads);
    });

    [Fact]
    public void AUD_012_no_read_starts_while_presenting_then_it_starts_when_presenting_stops() => Run((vm, tab) =>
    {
        waveforms.SetPresenting(true);
        tab.Enter();
        Attach(tab);
        Assert.Empty(waveforms.Reads);

        waveforms.SetPresenting(false);

        Assert.Single(waveforms.Reads);
    });

    [Fact]
    public void AUD_012_the_cache_is_still_used_while_presenting() => Run((vm, tab) =>
    {
        waveforms.SetPresenting(true);
        Attach(tab);
        waveforms.Cache["media/audio/amazing-grace.mp3"] = SomePeaks;

        tab.Enter();

        Assert.Same(SomePeaks, tab.Peaks);
    });

    [Fact]
    public void AUD_012_a_new_file_cancels_the_old_read_and_drops_its_peaks() => Run((vm, tab) =>
    {
        tab.Enter();
        Attach(tab);
        waveforms.Finish(0, SomePeaks);
        Attach(tab, "how-great.mp3");
        Assert.Null(tab.Peaks);
        Assert.Equal("media/audio/how-great.mp3", waveforms.Reads[1].File);

        Attach(tab, "river.mp3");

        Assert.True(waveforms.Reads[1].Cancel.IsCancellationRequested);
        waveforms.Finish(1, [.. Enumerable.Repeat((byte)7, 2000)]); // too late: ignored
        Assert.Null(tab.Peaks);
        waveforms.Finish(2, SomePeaks);
        Assert.Same(SomePeaks, tab.Peaks);
    });

    [Fact]
    public void AUD_012_undo_back_to_the_old_file_shows_its_peaks_again() => Run((vm, tab) =>
    {
        tab.Enter();
        Attach(tab);
        waveforms.Finish(0, SomePeaks);
        Attach(tab, "how-great.mp3");

        vm.Undo();

        Assert.Same(SomePeaks, tab.Peaks);
    });

    [Fact]
    public void AUD_012_closing_the_editor_cancels_the_read() => Run((vm, tab) =>
    {
        tab.Enter();
        Attach(tab);

        tab.Dispose();

        Assert.True(waveforms.Reads[0].Cancel.IsCancellationRequested);
    });

    [Fact]
    public void AUD_012_removing_the_audio_clears_the_waveform() => Run((vm, tab) =>
    {
        tab.Enter();
        Attach(tab);
        waveforms.Finish(0, SomePeaks);

        tab.Remove();

        Assert.Null(tab.Peaks);
    });

    [Fact]
    public void SAFE_006_the_empty_waveform_area_says_the_file_is_missing() => Run((vm, tab) =>
    {
        Assert.Null(tab.TimelineMessage); // no audio yet

        missing.Add("media/audio/amazing-grace.mp3");
        Attach(tab);
        Assert.Equal("Audio file missing", tab.TimelineMessage);

        missing.Clear(); // the sync tool brings the file
        tab.LookAgain();
        Assert.Null(tab.TimelineMessage); // the waveform shows
    });

    [Fact]
    public void SAFE_006_a_missing_file_is_not_read_and_has_no_peaks() => Run((vm, tab) =>
    {
        missing.Add("media/audio/amazing-grace.mp3");
        tab.Enter();

        Attach(tab);

        Assert.Empty(waveforms.Reads);
        Assert.Null(tab.Peaks);
        Assert.True(tab.IsFileMissing);
    });

    [Fact]
    public void SAFE_006_the_missing_notice_goes_on_LookAgain_once_the_file_is_there() => Run((vm, tab) =>
    {
        missing.Add("media/audio/amazing-grace.mp3");
        tab.Enter();
        Attach(tab);
        tab.LookAgain();
        Assert.True(tab.IsFileMissing); // still missing: the notice stays

        missing.Clear(); // the sync tool brings the file
        tab.LookAgain();

        Assert.False(tab.IsFileMissing);
        Assert.Empty(tab.Notices);
        Assert.True(tab.CanPlay);
        Assert.Null(tab.PlayOffReason);
        Assert.Equal("4:00.0", tab.LengthText);
        Assert.Single(waveforms.Reads); // the waveform is read now
    });

    [Fact]
    public void SAFE_006_entering_the_tab_looks_for_a_missing_file_again() => Run((vm, tab) =>
    {
        missing.Add("media/audio/amazing-grace.mp3");
        Attach(tab);
        missing.Clear();

        tab.Enter();

        Assert.False(tab.IsFileMissing);
        Assert.Single(waveforms.Reads);
    });

    [Fact]
    public void SAFE_006_nothing_is_read_again_while_the_file_is_there() => Run((vm, tab) =>
    {
        Attach(tab);
        var reads = lengthReads;

        tab.LookAgain();
        tab.Enter();
        tab.LookAgain();

        Assert.Equal(reads, lengthReads);
    });

    [Fact]
    public void SAFE_006_a_read_that_finds_nothing_leaves_no_peaks() => Run((vm, tab) =>
    {
        tab.Enter();
        Attach(tab);

        waveforms.Finish(0, null);

        Assert.Null(tab.Peaks);
        Assert.Empty(waveforms.Cache);
    });

    // ---- AUD-023: volume, AUD-022: the editor's player cuts (C10.3 decisions 8, 9) -----------------

    [Fact]
    public void AUD_023_volume_shows_as_percent_and_is_greyed_without_audio() => Run((vm, tab) =>
    {
        Assert.False(tab.HasAudio); // the slider binds IsEnabled to HasAudio
        Assert.Equal(100, tab.VolumePercent);

        Attach(tab);
        tab.SetVolume(80);

        Assert.Equal(80, tab.VolumePercent); // the view shows the slider's value as 80%
    });

    [Fact]
    public void AUD_023_setting_the_volume_is_one_undo_step() => Run((vm, tab) =>
    {
        Attach(tab);

        tab.SetVolume(75);
        Assert.Equal(0.75, vm.Show.Audio!.Volume);

        vm.Undo();
        Assert.Equal(1, vm.Show.Audio!.Volume);
        Assert.Equal(100, tab.VolumePercent);
    });

    [Fact]
    public void AUD_023_preview_volume_changes_the_playing_preview_without_an_undo_step() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.Play();

        tab.PreviewVolume(60);

        Assert.Equal("volume 60%", log[^1]);
        Assert.Equal(1, vm.Show.Audio!.Volume);
        Assert.Equal(100, tab.VolumePercent);
    });

    [Fact]
    public void AUD_023_the_preview_plays_at_the_Show_volume() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.SetVolume(80);

        tab.Play();

        Assert.Equal("play media/audio/amazing-grace.mp3 0-end 80%", log[^1]);
    });

    [Fact]
    public void AUD_023_undo_while_previewing_changes_the_preview_volume() => Run((vm, tab) =>
    {
        Attach(tab);
        tab.SetVolume(50);
        tab.Play();

        vm.Undo();

        Assert.Equal("volume 100%", log[^1]);
        Assert.True(tab.IsPlaying);
    });
}
