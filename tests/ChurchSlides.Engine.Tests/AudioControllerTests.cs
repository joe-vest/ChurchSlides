using ChurchSlides.Domain.Time;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Engine.Audio;
using static ChurchSlides.Engine.CommandOrigin;
using Kind = ChurchSlides.Engine.PresentationEventKind;

namespace ChurchSlides.Engine.Tests;

/// <summary>
/// The audio rules as the session applies them (C4.1a, ARCH 6.5), on a <see cref="FakeAudioPlayer"/>. Item IDs are
/// 100+n and logged as n, slide IDs are unique across the Service. The log merges states ("= item:slide"), events and
/// the player's plays and stops in the order they happened.
/// </summary>
public class AudioControllerTests
{
    private static Id<T> I<T>(int n) => new(new Guid(n, 0, 0, new byte[8]));

    private static int N<T>(Id<T> id) => BitConverter.ToInt32(id.Value.ToByteArray(), 0);

    private static Id<ServiceItem> It(int n) => I<ServiceItem>(100 + n);

    private static Id<Slide> S(int n) => I<Slide>(n);

    private static SlideRef R(int item, int slide) => new(It(item), S(slide));

    private static TimeSpan Sec(double s) => TimeSpan.FromSeconds(s);

    private static Show ShowWith(int id, ShowKind kind, AudioTrack? audio, params int[] slides) => new()
    {
        Id = I<Show>(10 + id),
        Title = $"Show {id}",
        Kind = kind,
        CategoryId = I<Category>(1),
        CopyrightPlacement = CopyrightPlacement.None,
        Slides = [.. slides.Select(n => new Slide { Id = S(n), Label = $"S{n}" })],
        Audio = audio,
    };

    private static AudioTrack Track(string file, double? trimStart, double? trimEnd, params (int Slide, double At)[] cues) => new()
    {
        MediaPath = LibraryRelativePath.Create($"media/audio/{file}"),
        TrimStart = trimStart is { } s ? Sec(s) : null,
        TrimEnd = trimEnd is { } e ? Sec(e) : null,
        Cues = [.. cues.Select(c => new Cue(S(c.Slide), Sec(c.At)))],
    };

    // A: cued song, trim 2-60 s, with one Cue before the trim and one after it.
    private static readonly Show SongA = ShowWith(1, ShowKind.Song,
        Track("a.mp3", 2, 60, (1, 1), (2, 10), (3, 20), (4, 30), (1, 70)), 1, 2, 3, 4);

    private static readonly Show SongB = ShowWith(2, ShowKind.Song, Track("b.mp3", null, null, (6, 5)), 5, 6);
    private static readonly Show Talk = ShowWith(3, ShowKind.Presentation, null, 7, 8);

    // D uses A's file with its own trim (AUD-019).
    private static readonly Show SongD = ShowWith(4, ShowKind.Song, Track("a.mp3", 100, null, (10, 110)), 9, 10);

    // E has audio but no Cues, so its Service skips apply (SVC-025).
    private static readonly Show SongE = ShowWith(5, ShowKind.Song, Track("e.mp3", null, null), 11, 12, 13);

    // 1: A (1-4) | 2: B (5, 6) | 3: talk (7, 8) | 4: D (9, 10) | 5: E (11 skipped, 12, 13) | 6: A again
    private static Service Standard() => new()
    {
        Id = I<Service>(1),
        Name = "Sunday",
        Date = new DateOnly(2026, 12, 6),
        Items = [Ref(1, SongA), Ref(2, SongB), Ref(3, Talk), Ref(4, SongD), Ref(5, SongE, 11), Ref(6, SongA)],
    };

    private static ShowReferenceItem Ref(int item, Show show, params int[] skipped) => new()
    {
        Id = It(item),
        ShowId = show.Id,
        SkippedSlideIds = [.. skipped.Select(S)],
    };

    private sealed class Rig
    {
        public readonly List<string> Log = [];
        public readonly List<PresentationEvent> Events = [];
        public readonly List<AudioStatus> AudioChanges = [];
        public readonly Dictionary<Id<Show>, Show> Shows = new[] { SongA, SongB, Talk, SongD, SongE }.ToDictionary(s => s.Id);
        public readonly FakeAudioPlayer Player;
        public readonly PresentationSession Session;

        public Rig()
        {
            Player = new FakeAudioPlayer(Log.Add);
            Session = new PresentationSession(Standard(), id => Shows.GetValueOrDefault(id), () => [], e => throw e, new SystemClock(), Player);
            Session.StateChanged += s => Log.Add($"= {Fmt(s.Current)}");
            Session.EventRaised += e =>
            {
                Events.Add(e);
                var where = e.ItemId is { } item ? $" {N(item) - 100}" + (e.SlideId is { } slide ? $":{N(slide)}" : "") : "";
                Log.Add($"{e.Kind}{where}");
            };
            Session.AudioChanged += AudioChanges.Add;
            Session.StartPresenting(ServiceMode.Live, Operator);
            Clear();
        }

        public PresentationState State => Session.State;

        public SlideRef Current => State.Current!.Value;

        public void Clear()
        {
            Log.Clear();
            Events.Clear();
            AudioChanges.Clear();
        }

        public string[] Take()
        {
            var taken = Log.ToArray();
            Clear();
            return taken;
        }

        /// <summary>The player has reached a file time and the poller reports it.</summary>
        public void At(double seconds)
        {
            Player.Position = Sec(seconds);
            Session.ReportAudioPosition();
        }

        public void PlaySong(int item)
        {
            Session.GoToItem(It(item), Operator);
            Session.StartAudio(Automation);
        }

        private static string Fmt(SlideRef? r) => r is { } x ? $"{N(x.ItemId) - 100}:{N(x.SlideId)}" : "none";
    }

    // ---- AS-03 / AUD-004 / AUD-006: Cues -----------------------------------------------------------

    [Fact]
    public void AS_03_cued_song_plays_from_trim_start_after_play_and_cues_advance_slides()
    {
        var rig = new Rig();

        rig.Session.RestartAudio(Operator); // Play on the current item
        Assert.Equal(["play media/audio/a.mp3 2-60"], rig.Take());
        Assert.Equal(It(1), rig.Session.Audio.ItemId);
        Assert.Equal("Show 1", rig.Session.Audio.ShowTitle);
        Assert.Equal(Sec(10), rig.Session.NextCueAt);

        rig.At(9.9);
        Assert.Equal(R(1, 1), rig.Current);
        rig.At(10.01);
        Assert.Equal(R(1, 2), rig.Current);
        Assert.Equal(Automation, rig.Events.First(e => e.Kind == Kind.SlideDisplayed).Origin);
        rig.At(20);
        Assert.Equal(R(1, 3), rig.Current);
        rig.At(30.5);
        Assert.Equal(R(1, 4), rig.Current);
        Assert.Null(rig.Session.NextCueAt);
    }

    [Fact]
    public void AS_03_AUD_006_a_stray_next_is_corrected_by_the_next_cue()
    {
        var rig = new Rig();
        rig.Session.RestartAudio(Operator);
        rig.At(10);

        rig.Session.Next(Operator); // by mistake: slide 3 too early
        Assert.Equal(R(1, 3), rig.Current);
        rig.Session.Previous(Operator);
        rig.Session.Previous(Operator); // and back too far
        Assert.Equal(R(1, 1), rig.Current);

        rig.At(20);
        Assert.Equal(R(1, 3), rig.Current);
    }

    [Fact]
    public void AUD_004_position_jumping_past_several_cues_goes_to_the_last_one()
    {
        var rig = new Rig();
        rig.Session.RestartAudio(Operator);
        rig.Take();

        rig.At(25);

        Assert.Equal(R(1, 3), rig.Current);
        Assert.Single(rig.Events, e => e.Kind == Kind.SlideDisplayed);
        Assert.Equal(Sec(30), rig.Session.NextCueAt);
    }

    [Fact]
    public void AUD_004_cues_outside_the_trim_never_fire()
    {
        var rig = new Rig();
        rig.Session.RestartAudio(Operator);

        rig.At(2);
        Assert.Equal(R(1, 1), rig.Current); // the Cue at 1 s, before Trim Start, didn't count
        rig.At(30);
        rig.At(75); // past Trim End: the Cue at 70 s back to slide 1 never fires

        Assert.Equal(R(1, 4), rig.Current);
    }

    [Fact]
    public void AUD_004_a_cue_to_a_deleted_slide_does_nothing()
    {
        var rig = new Rig();
        rig.Session.RestartAudio(Operator);
        rig.At(10);

        rig.Shows[SongA.Id] = SongA with { Slides = [.. SongA.Slides.Where(s => s.Id != S(3))] };
        rig.Session.Refresh(Standard());
        rig.Take();
        rig.At(20);

        Assert.Empty(rig.Take());
        Assert.Equal(R(1, 2), rig.Current);
        rig.At(30);
        Assert.Equal(R(1, 4), rig.Current);
    }

    [Fact]
    public void AUD_005_cue_positions_are_file_time_not_trim_relative()
    {
        var rig = new Rig();
        rig.Session.RestartAudio(Operator); // Trim Start 2 s

        rig.At(8); // 8 s of file time; trim-relative it would be 10 s
        Assert.Equal(R(1, 1), rig.Current);
        rig.At(10);
        Assert.Equal(R(1, 2), rig.Current);
    }

    // ---- AUD-014 / DEC-013 / DEC-020: navigation and audio -------------------------------------------

    [Fact]
    public void AUD_014_DEC_013_slide_moves_within_the_song_neither_fade_nor_stop()
    {
        var rig = new Rig();
        rig.Session.RestartAudio(Operator);
        rig.Take();

        rig.Session.Next(Operator);
        rig.Session.GoToSlide(new SlideTarget(S(4), It(1)), Operator);
        rig.Session.Previous(Automation);

        Assert.DoesNotContain(rig.Take(), l => l.StartsWith("play") || l is "stop" or "fade");
        Assert.True(rig.Player.IsPlaying);
    }

    [Fact]
    public void AUD_022_DEC_020_an_operator_change_to_another_Show_fades_before_slide_ended()
    {
        var rig = new Rig();
        rig.Session.RestartAudio(Operator);
        rig.Take();

        rig.Session.NextItem(Operator);

        Assert.Equal(["fade", "ItemChanged 2:5", "SlideEnded 1:1", "ShowEnded 1", "= 2:5", "ShowStarted 2", "SlideDisplayed 2:5"], rig.Take());
        Assert.Null(rig.Session.Audio.ItemId);
    }

    [Fact]
    public void AUD_014_DEC_020_automation_item_change_keeps_audio()
    {
        var rig = new Rig();
        rig.Session.RestartAudio(Operator);
        rig.Take();

        rig.Session.GoToItem(It(3), Automation);

        Assert.DoesNotContain(rig.Take(), l => l is "stop" or "fade");
        Assert.Equal(It(1), rig.Session.Audio.ItemId);
    }

    [Fact]
    public void DEC_020_song_a_to_song_b_by_the_operator_plays_b()
    {
        var rig = new Rig();
        rig.Session.RestartAudio(Operator);
        rig.Take();

        rig.PlaySong(2);

        Assert.Equal("fade", rig.Log[0]);
        Assert.Equal("cut fading", rig.Log[^2]); // AUD-015: B's start cuts A's fade
        Assert.Equal("play media/audio/b.mp3 0-end", rig.Log[^1]);
        Assert.Equal(It(2), rig.Session.Audio.ItemId);
    }

    // ---- AUD-021: StartAudio only at the first displayable slide ------------------------------------

    [Fact]
    public void AUD_021_entering_a_song_at_its_last_slide_does_not_start_audio()
    {
        var rig = new Rig();
        rig.Session.GoToItem(It(3), Operator);
        rig.Session.Previous(Operator); // back into B at its last slide
        Assert.Equal(R(2, 6), rig.Current);
        rig.Take();

        rig.Session.StartAudio(Automation);

        Assert.Empty(rig.Take());
        Assert.False(rig.Player.IsPlaying);
    }

    [Fact]
    public void AUD_021_clicking_a_middle_slide_does_not_start_audio()
    {
        var rig = new Rig();
        rig.Session.GoToSlide(new SlideTarget(S(3), It(1)), Operator);

        rig.Session.StartAudio(Automation);

        Assert.False(rig.Player.IsPlaying);
    }

    [Fact]
    public void AUD_021_first_displayable_counts_after_skips()
    {
        var rig = new Rig();
        rig.Session.GoToItem(It(5), Operator); // E: slide 11 skipped, so 12 is first
        Assert.Equal(R(5, 12), rig.Current);

        rig.Session.StartAudio(Automation);

        Assert.Equal("play media/audio/e.mp3 0-end", rig.Log[^1]);
    }

    [Fact]
    public void AUD_021_a_show_without_audio_starts_nothing()
    {
        var rig = new Rig();
        rig.Session.GoToItem(It(3), Operator);
        rig.Take();

        rig.Session.StartAudio(Automation);

        Assert.Empty(rig.Take());
    }

    // ---- AUD-015 / AUD-016 / AUD-019: one track at a time ------------------------------------------

    [Fact]
    public void AUD_016_start_while_the_same_show_plays_is_a_no_op()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.At(5);
        rig.Take();

        rig.Session.StartAudio(Automation);
        rig.Session.GoToItem(It(6), Automation); // the same Show again in the Service
        rig.Session.StartAudio(Automation);

        Assert.DoesNotContain(rig.Take(), l => l.StartsWith("play") || l == "stop");
        Assert.Equal(It(1), rig.Session.Audio.ItemId);
    }

    [Fact]
    public void AUD_016_AUD_019_another_show_with_the_same_file_starts_again_from_its_trim_start()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Take();

        rig.Session.GoToItem(It(4), Automation); // D: same file, Trim Start 100 s
        rig.Session.StartAudio(Automation);

        Assert.Equal(["stop", "play media/audio/a.mp3 100-end"], rig.Take().Where(l => l.StartsWith("play") || l == "stop"));
    }

    [Fact]
    public void AUD_015_starting_audio_stops_the_other_track()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Session.GoToItem(It(2), Automation); // automation keeps A playing
        rig.Take();

        rig.Session.StartAudio(Automation);

        Assert.Equal(["stop", "play media/audio/b.mp3 0-end"], rig.Take());
    }

    // ---- AUD-017: Cues drive slides only on their own item -----------------------------------------

    [Fact]
    public void AUD_017_cues_drive_slides_only_while_the_owning_item_is_current()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Session.GoToItem(It(3), Automation);
        rig.Take();

        rig.At(10);

        Assert.Empty(rig.Take());
        Assert.Equal(R(3, 7), rig.Current);
    }

    [Fact]
    public void AUD_017_the_same_show_twice_cues_drive_only_the_item_that_started_it()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Session.GoToItem(It(6), Automation);

        rig.At(10);

        Assert.Equal(R(6, 1), rig.Current);
    }

    [Fact]
    public void AUD_017_cues_passed_while_away_are_not_replayed()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Session.GoToItem(It(3), Automation);
        rig.Player.Position = Sec(25); // passed the Cues at 10 and 20 s away, with no report in between

        rig.Session.GoToItem(It(1), Automation);
        rig.At(26);

        Assert.Equal(R(1, 1), rig.Current);
        rig.At(30);
        Assert.Equal(R(1, 4), rig.Current);
    }

    // ---- AUD-013: Play, Restart and Stop -----------------------------------------------------------

    [Fact]
    public void AUD_013_play_on_the_current_item_starts_its_audio()
    {
        var rig = new Rig();
        rig.Session.GoToSlide(new SlideTarget(S(6), It(2)), Operator); // B, at its last slide

        rig.Session.RestartAudio(Operator);

        Assert.Equal(R(2, 5), rig.Current);
        Assert.Equal("play media/audio/b.mp3 0-end", rig.Log[^1]);
    }

    [Fact]
    public void AUD_013_restart_from_another_item_goes_back_to_the_song_and_plays()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.At(20);
        rig.Session.GoToItem(It(3), Automation);
        rig.Take();

        rig.Session.RestartAudio(Operator);

        Assert.Equal(R(1, 1), rig.Current);
        Assert.Equal("play media/audio/a.mp3 2-60", rig.Log[^1]);
        Assert.Equal(It(1), rig.Session.Audio.ItemId);
        Assert.Equal(Sec(10), rig.Session.NextCueAt);
    }

    [Fact]
    public void AUD_013_AUD_015_restart_while_playing_still_cuts_and_plays_from_trim_start()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.At(20);
        rig.Take();

        rig.Session.RestartAudio(Operator);

        Assert.Equal(R(1, 1), rig.Current);
        Assert.Equal(["stop", "play media/audio/a.mp3 2-60"], rig.Take().Where(l => l.StartsWith("play") || l == "stop"));
    }

    [Fact]
    public void AUD_013_restart_after_the_song_ended_goes_back_to_the_last_played_song()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Player.RunOut();
        rig.Session.ReportAudioEnded(AudioEndReason.ReachedEnd);
        rig.Session.GoToItem(It(3), Operator);
        rig.Take();

        rig.Session.RestartAudio(Operator);

        Assert.Equal(R(1, 1), rig.Current);
        Assert.Equal("play media/audio/a.mp3 2-60", rig.Log[^1]);
    }

    [Fact]
    public void AUD_013_restart_does_nothing_once_the_playing_item_is_removed()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Session.GoToItem(It(3), Automation);
        rig.Session.Refresh(Standard() with { Items = Standard().Items.RemoveAt(0) });
        rig.Take();

        rig.Session.RestartAudio(Operator);

        Assert.Empty(rig.Take());
        Assert.True(rig.Player.IsPlaying); // LIVE-041: the song plays on, Stop still works
        rig.Session.StopAudio(Operator);
        Assert.False(rig.Player.IsPlaying);
    }

    [Fact]
    public void AUD_013_AUD_022_stop_audio_fades_and_counts_as_stopped_at_once()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Session.GoToItem(It(3), Automation);
        rig.Take();

        rig.Session.StopAudio(Operator);

        Assert.Equal(["fade"], rig.Take());
        Assert.Null(rig.Session.Audio.ItemId);
        Assert.Null(rig.Session.NextCueAt);
        Assert.Equal(R(3, 7), rig.Current);
    }

    // ---- AUD-022: fade-out, AUD-015: a start cuts it, AUD-023: volume ------------------------------

    [Fact]
    public void AUD_022_no_Cue_fires_during_a_fade()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Session.StopAudio(Operator);
        rig.Take();

        rig.At(15); // the fading track sounds on past A's Cue at 10 s

        Assert.Empty(rig.Take());
        Assert.Equal(R(1, 1), rig.Current);
    }

    [Fact]
    public void AUD_022_a_late_end_from_the_fading_track_raises_no_AudioEnded()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Session.StopAudio(Operator);

        rig.Player.RunOut();
        rig.Session.ReportAudioEnded(AudioEndReason.ReachedEnd);

        Assert.DoesNotContain(rig.Events, e => e.Kind == Kind.AudioEnded);
        Assert.Null(rig.Session.Audio.Notice);
    }

    [Fact]
    public void AUD_015_starting_audio_during_a_fade_cuts_it()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Session.StopAudio(Operator);
        rig.Take();

        rig.Session.StartAudio(Automation);

        Assert.Equal(["cut fading", "play media/audio/a.mp3 2-60"], rig.Take());
        Assert.Equal(It(1), rig.Session.Audio.ItemId);
    }

    [Fact]
    public void AUD_023_live_playback_uses_the_Show_volume()
    {
        var rig = new Rig();
        rig.Shows[SongB.Id] = SongB with { Audio = SongB.Audio! with { Volume = 0.8 } };
        rig.Session.Refresh(Standard());
        rig.Take();

        rig.PlaySong(2);

        Assert.Equal("play media/audio/b.mp3 0-end 80%", rig.Log[^1]);
    }

    // ---- ACT-016: AudioEnded -----------------------------------------------------------------------

    [Fact]
    public void ACT_016_audio_ended_only_when_the_track_reaches_its_end()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Session.StopAudio(Operator); // Stop
        rig.Session.StartAudio(Automation);
        rig.Session.GoToItem(It(2), Automation);
        rig.Session.StartAudio(Automation); // another start
        rig.Session.NextItem(Operator); // DEC-020
        rig.Session.ReportAudioEnded(AudioEndReason.ReachedEnd); // a late report after the stop
        Assert.DoesNotContain(rig.Events, e => e.Kind == Kind.AudioEnded);

        rig.Session.GoToItem(It(2), Operator);
        rig.Session.StartAudio(Automation);
        rig.Player.RunOut();
        rig.Session.ReportAudioEnded(AudioEndReason.ReachedEnd);

        var ended = Assert.Single(rig.Events, e => e.Kind == Kind.AudioEnded);
        Assert.Equal(It(2), ended.ItemId);
        Assert.Null(rig.Session.Audio.ItemId);
    }

    [Fact]
    public void ACT_016_a_stale_end_report_does_not_stop_the_new_track()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);

        rig.Session.ReportAudioEnded(AudioEndReason.ReachedEnd); // posted for an earlier track; this one plays

        Assert.Equal(It(1), rig.Session.Audio.ItemId);
        Assert.DoesNotContain(rig.Events, e => e.Kind == Kind.AudioEnded);
    }

    [Fact]
    public void ARCH_6_5_device_change_stops_audio_with_a_notice_and_no_audio_ended()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Player.RunOut();

        rig.Session.ReportAudioEnded(AudioEndReason.DeviceChanged);

        Assert.Null(rig.Session.Audio.ItemId);
        Assert.Equal("Audio stopped: output device changed", rig.Session.Audio.Notice);
        Assert.DoesNotContain(rig.Events, e => e.Kind == Kind.AudioEnded);
    }

    // ---- Presenting, missing files, no player ------------------------------------------------------

    [Fact]
    public void AUD_022_stopping_presenting_fades()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        rig.Take();

        rig.Session.StopPresenting(Operator);

        Assert.Equal("fade", rig.Log[0]);
        Assert.Null(rig.Session.Audio.ItemId);
    }

    [Fact]
    public void DEC_021_audio_commands_do_nothing_when_not_presenting()
    {
        var rig = new Rig();
        rig.Session.StopPresenting(Operator);
        rig.Take();

        rig.Session.StartAudio(Automation);
        rig.Session.RestartAudio(Operator);

        Assert.Empty(rig.Take());
    }

    [Fact]
    public void SAFE_006_a_missing_file_keeps_presenting_and_sets_the_notice()
    {
        var rig = new Rig();
        rig.Player.Missing.Add("media/audio/a.mp3");

        rig.Session.StartAudio(Automation);

        Assert.Equal("Audio file missing: media/audio/a.mp3", rig.Session.Audio.Notice);
        Assert.Null(rig.Session.Audio.ItemId);
        Assert.Single(rig.AudioChanges);
        rig.Session.Next(Operator);
        Assert.Equal(R(1, 2), rig.Current);

        rig.Session.StopAudio(Operator);
        Assert.Null(rig.Session.Audio.Notice);
    }

    [Fact]
    public void AUD_013_audio_changed_on_start_stop_and_each_position_report()
    {
        var rig = new Rig();

        rig.Session.StartAudio(Automation);
        rig.At(3);
        rig.Session.StopAudio(Operator);
        rig.Session.StopAudio(Operator); // nothing to stop: no change

        Assert.Equal(
            [(It(1), Sec(2)), (It(1), Sec(3)), ((Id<ServiceItem>?)null, TimeSpan.Zero)],
            rig.AudioChanges.Select(a => (a.ItemId, a.Position)));
    }

    [Fact]
    public void AUD_013_length_is_trim_end_or_the_file_length()
    {
        var rig = new Rig();
        rig.Session.StartAudio(Automation);
        Assert.Equal(Sec(60), rig.Session.Audio.Length);

        rig.PlaySong(2);
        Assert.Equal(FakeAudioPlayer.FileLength, rig.Session.Audio.Length);
    }

    [Fact]
    public void AUD_020_the_session_runs_with_no_audio_player()
    {
        var shows = new[] { SongA, SongB, Talk, SongD, SongE }.ToDictionary(s => s.Id);
        var session = new PresentationSession(Standard(), id => shows.GetValueOrDefault(id), () => [], e => throw e, new SystemClock());
        session.StartPresenting(ServiceMode.Live, Operator);

        session.StartAudio(Automation);
        session.RestartAudio(Operator);
        session.ReportAudioPosition();
        session.ReportAudioEnded(AudioEndReason.ReachedEnd);
        session.StopAudio(Operator);
        session.NextItem(Operator);

        Assert.Equal(new SlideRef(It(2), S(5)), session.State.Current);
        Assert.Null(session.Audio.ItemId);
        Assert.Null(session.NextCueAt);
    }
}
