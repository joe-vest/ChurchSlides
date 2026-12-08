using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>The Audio tab's editing rules (C4.2a; AUD-001, AUD-003, AUD-005, AUD-007..011, ACT-042, SVC-025).</summary>
public class AudioEditingTests
{
    private static readonly LibraryRelativePath Song = LibraryRelativePath.Create("media/audio/song.mp3");
    private static readonly LibraryRelativePath Better = LibraryRelativePath.Create("media/audio/better.mp3");
    private static readonly TimeSpan Length = Sec(240);

    private static TimeSpan Sec(double s) => TimeSpan.FromSeconds(s);

    private static Show WithAudio(Show show, double? trimStart = null, double? trimEnd = null, params (int Slide, double At)[] cues) => show with
    {
        Audio = new AudioTrack
        {
            MediaPath = Song,
            TrimStart = trimStart is { } s ? Sec(s) : null,
            TrimEnd = trimEnd is { } e ? Sec(e) : null,
            Cues = [.. cues.Select(c => new Cue(S(c.Slide), Sec(c.At)))],
        },
    };

    private static (int Slide, double At)[] CuesOf(Show show) =>
        [.. show.Audio!.Cues.Select(c => (Enumerable.Range(1, 9).First(n => S(n) == c.SlideId), c.Position.TotalSeconds))];

    private static readonly TriggeredAction OtherShowStarted = new()
    {
        Trigger = new ShowStarted(),
        Commands = [new Black()],
    };

    [Fact]
    public void AUD_001_attach_copies_reference_and_ACT_042_adds_show_started_start_audio()
    {
        var show = AudioEditing.Attach(Verses(3), Song);

        Assert.Equal(Song, show.Audio!.MediaPath);
        Assert.Empty(show.Audio.Cues);
        var action = Assert.Single(show.Actions);
        Assert.IsType<ShowStarted>(action.Trigger);
        Assert.Equal(TimeSpan.Zero, action.Delay);
        Assert.IsType<StartAudio>(Assert.Single(action.Commands));
        Assert.True(AudioEditing.HasStartAction(show));
    }

    [Fact]
    public void ACT_042_replacing_the_file_keeps_trim_cues_and_actions()
    {
        var show = WithAudio(Verses(3), 2, 200, (2, 10), (3, 20)) with { Actions = [OtherShowStarted] };

        var replaced = AudioEditing.Attach(show, Better);

        Assert.Equal(Better, replaced.Audio!.MediaPath);
        Assert.Equal(Sec(2), replaced.Audio.TrimStart);
        Assert.Equal(Sec(200), replaced.Audio.TrimEnd);
        Assert.Equal([(2, 10.0), (3, 20.0)], CuesOf(replaced));
        Assert.Same(OtherShowStarted, Assert.Single(replaced.Actions));
    }

    [Fact]
    public void ACT_042_start_action_check_box_adds_and_removes_only_that_action()
    {
        var show = AudioEditing.Attach(Verses(3) with { Actions = [OtherShowStarted] }, Song);
        Assert.Equal(2, show.Actions.Length);

        var off = AudioEditing.SetStartAction(show, false);
        Assert.Same(OtherShowStarted, Assert.Single(off.Actions));
        Assert.False(AudioEditing.HasStartAction(off));
        Assert.Same(off, AudioEditing.SetStartAction(off, false));

        var on = AudioEditing.SetStartAction(off, true);
        Assert.True(AudioEditing.HasStartAction(on));
        Assert.Equal(2, on.Actions.Length);
        Assert.Same(on, AudioEditing.SetStartAction(on, true));
    }

    [Fact]
    public void AUD_001_remove_drops_track_cues_and_the_start_action()
    {
        var show = AudioEditing.Attach(Verses(3) with { Actions = [OtherShowStarted] }, Song);
        show = AudioEditing.SetCue(show, S(2), Sec(10), Length).Show;

        var removed = AudioEditing.Remove(show);

        Assert.Null(removed.Audio);
        Assert.Same(OtherShowStarted, Assert.Single(removed.Actions));
    }

    [Fact]
    public void AUD_003_trim_start_must_stay_before_trim_end()
    {
        var show = WithAudio(Verses(3));

        var ok = AudioEditing.SetTrim(show, Sec(2), Sec(3), Length);
        Assert.True(ok.Succeeded);
        Assert.Equal((Sec(2), Sec(3)), (ok.Show.Audio!.TrimStart, ok.Show.Audio.TrimEnd));

        var tooClose = AudioEditing.SetTrim(show, Sec(2), Sec(2.5), Length);
        Assert.False(tooClose.Succeeded);
        Assert.Same(show, tooClose.Show);

        Assert.False(AudioEditing.SetTrim(show, Sec(10), Sec(5), Length).Succeeded);
        Assert.False(AudioEditing.SetTrim(show, Sec(239.5), null, Length).Succeeded); // the file's end stands in for Trim End
        Assert.False(AudioEditing.SetTrim(show, null, Sec(0.5), Length).Succeeded);

        var cleared = AudioEditing.SetTrim(ok.Show, null, null, Length);
        Assert.Equal((null, null), (cleared.Show.Audio!.TrimStart, cleared.Show.Audio.TrimEnd));
    }

    [Fact]
    public void AUD_003_trim_is_clamped_to_the_file()
    {
        var result = AudioEditing.SetTrim(WithAudio(Verses(3)), Sec(-3), Sec(900), Length);

        Assert.Equal((TimeSpan.Zero, Length), (result.Show.Audio!.TrimStart, result.Show.Audio.TrimEnd));
    }

    [Fact]
    public void AUD_005_changing_the_trim_keeps_cues_in_file_time()
    {
        var show = WithAudio(Verses(3), null, null, (2, 10), (3, 200));

        var trimmed = AudioEditing.SetTrim(show, Sec(15), Sec(100), Length).Show;

        Assert.Equal([(2, 10.0), (3, 200.0)], CuesOf(trimmed));
        Assert.True(AudioEditing.IsOutsideTrim(trimmed.Audio!, Sec(10)));
        Assert.True(AudioEditing.IsOutsideTrim(trimmed.Audio!, Sec(100)));
        Assert.False(AudioEditing.IsOutsideTrim(trimmed.Audio!, Sec(15)));
    }

    [Fact]
    public void AUD_011_cue_clamped_to_the_file_length()
    {
        var show = WithAudio(Verses(3));

        Assert.Equal([(2, 240.0)], CuesOf(AudioEditing.SetCue(show, S(2), Sec(500), Length).Show));
        Assert.Equal([(2, 0.0)], CuesOf(AudioEditing.SetCue(show, S(2), Sec(-1), Length).Show));
        Assert.Equal([(2, 500.0)], CuesOf(AudioEditing.SetCue(show, S(2), Sec(500), null).Show)); // length unknown
    }

    [Fact]
    public void AUD_011_set_cue_replaces_the_slides_cue_and_keeps_them_in_time_order()
    {
        var show = WithAudio(Verses(4), null, null, (2, 10), (3, 20));

        var moved = AudioEditing.SetCue(show, S(2), Sec(30), Length).Show;
        Assert.Equal([(3, 20.0), (2, 30.0)], CuesOf(moved)); // not forced into slide order (decision 7)

        var cleared = AudioEditing.ClearCue(moved, S(3));
        Assert.Equal([(2, 30.0)], CuesOf(cleared));
    }

    [Fact]
    public void AUD_011_nudge_moves_by_the_step_and_clamps_at_zero()
    {
        var show = WithAudio(Verses(3), null, null, (2, 10), (3, 0.3));

        Assert.Equal([(2, 10.5), (3, 0.3)], CuesOf(AudioEditing.Nudge(show, S(2), Sec(0.5), Length).Show).OrderBy(c => c.Item1));
        Assert.Equal([(2, 10.0), (3, 0.0)], CuesOf(AudioEditing.Nudge(show, S(3), Sec(-0.5), Length).Show).OrderBy(c => c.Item1));
        Assert.Same(show, AudioEditing.Nudge(show, S(1), Sec(0.1), Length).Show); // no Cue to nudge
    }

    [Fact]
    public void AUD_007_first_slide_has_no_cue()
    {
        var show = WithAudio(Verses(3));

        var result = AudioEditing.SetCue(show, S(1), Sec(5), Length);

        Assert.False(result.Succeeded);
        Assert.Same(show, result.Show);
        Assert.False(AudioEditing.SetCue(show, S(9), Sec(5), Length).Succeeded); // not in the Show
        Assert.False(AudioEditing.SetCue(Verses(3), S(2), Sec(5), Length).Succeeded); // no audio
    }

    [Fact]
    public void SVC_025_first_cue_clears_skipped_marks()
    {
        var show = WithAudio(Verses(4, 2, 4));

        var result = AudioEditing.SetCue(show, S(3), Sec(5), Length);

        Assert.True(result.ClearedSkipMarks);
        Assert.All(result.Show.Slides, s => Assert.False(s.SkippedByDefault));
        Assert.False(AudioEditing.SetCue(result.Show, S(2), Sec(3), Length).ClearedSkipMarks);
    }

    [Fact]
    public void AUD_010_slide_at_position_is_the_last_cue_at_or_before_it()
    {
        var show = WithAudio(Verses(4), 5, 100, (2, 10), (3, 20), (4, 120), (2, 1));

        Assert.Equal(S(1), AudioEditing.SlideAt(show, Sec(0)));
        Assert.Equal(S(1), AudioEditing.SlideAt(show, Sec(9.9)));
        Assert.Equal(S(2), AudioEditing.SlideAt(show, Sec(10)));
        Assert.Equal(S(3), AudioEditing.SlideAt(show, Sec(50)));
        Assert.Equal(S(3), AudioEditing.SlideAt(show, Sec(130))); // the Cue after Trim End never fires (C4.1)
        Assert.Equal(S(1), AudioEditing.SlideAt(Verses(2), Sec(30)));
        Assert.Null(AudioEditing.SlideAt(ShowOf([]), Sec(30)));
    }

    [Fact]
    public void AUD_008_next_slide_to_tap_follows_slide_order_and_stops_at_the_last()
    {
        var show = Verses(3);

        Assert.Equal(S(2), AudioEditing.NextSlideToTap(show, S(1)));
        Assert.Equal(S(3), AudioEditing.NextSlideToTap(show, S(2)));
        Assert.Null(AudioEditing.NextSlideToTap(show, S(3)));
        Assert.Null(AudioEditing.NextSlideToTap(show, S(7)));
    }

    [Fact]
    public void AUD_006_firing_cues_are_those_inside_the_trim_in_time_order()
    {
        var audio = WithAudio(Verses(4), 5, 100, (3, 50), (2, 10), (4, 100), (2, 4)).Audio!;

        Assert.Equal([S(2), S(3)], AudioEditing.FiringCues(audio).Select(c => c.SlideId));
        Assert.Equal((Sec(5), Sec(100)), AudioEditing.PlayRange(audio));
        Assert.Equal((Sec(5), (TimeSpan?)null), AudioEditing.PlayRange(audio with { TrimEnd = Sec(5) })); // an end at or before the start is ignored
    }

    [Theory]
    [InlineData(0.804, 0.8)]
    [InlineData(0.756, 0.76)]
    [InlineData(1.4, 1)]
    [InlineData(-0.3, 0)]
    public void AUD_023_set_volume_clamps_and_rounds_to_whole_percent(double volume, double saved)
    {
        Assert.Equal(saved, AudioEditing.SetVolume(WithAudio(Verses(2)), volume).Audio!.Volume);
    }

    [Fact]
    public void AUD_023_set_volume_leaves_a_Show_without_audio_or_at_the_same_volume_unchanged()
    {
        var none = Verses(2);
        var full = WithAudio(Verses(2));

        Assert.Same(none, AudioEditing.SetVolume(none, 0.5));
        Assert.Same(full, AudioEditing.SetVolume(full, 1.001));
    }
}
