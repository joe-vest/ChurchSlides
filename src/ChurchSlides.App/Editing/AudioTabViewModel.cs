using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Audio;

namespace ChurchSlides.App.Editing;

/// <summary>A slide on the Audio tab with its Cue (C4.2 decision 6). Typing a Cue applies it; a bad entry turns the row red.</summary>
public sealed class CueRow : ObservableObject
{
    private readonly Action<CueRow, string> apply;
    private string label = "";
    private string cueText = "";
    private bool hasError;
    private bool isOutsideTrim;

    internal CueRow(int number, Id<Slide> slideId, Action<CueRow, string> apply)
    {
        Number = number;
        SlideId = slideId;
        this.apply = apply;
    }

    public int Number { get; }

    public Id<Slide> SlideId { get; }

    /// <summary>The first slide shows when the audio starts and has no Cue (AUD-007).</summary>
    public bool IsFirst => Number == 1;

    public string Label
    {
        get => label;
        internal set => SetProperty(ref label, value);
    }

    /// <summary><c>1:23.4</c>, empty for no Cue, "start" on the first slide. Setting it applies the typed time (empty clears it).</summary>
    public string CueText
    {
        get => cueText;
        set => apply(this, value);
    }

    public bool HasError
    {
        get => hasError;
        private set => SetProperty(ref hasError, value);
    }

    /// <summary>The Cue is outside the trim and never fires: shown dimmed (decision 7).</summary>
    public bool IsOutsideTrim
    {
        get => isOutsideTrim;
        internal set => SetProperty(ref isOutsideTrim, value);
    }

    internal void Show(string text, bool error = false)
    {
        SetProperty(ref cueText, text, nameof(CueText));
        HasError = error;
    }
}

/// <summary>A Cue on the timeline: the slide's number and title, its file time, dimmed outside the trim (decision 2).</summary>
public sealed record TimelineCue(Id<Slide> SlideId, int Number, string Label, TimeSpan Position, bool IsOutsideTrim);

/// <summary>
/// The Show editor's Audio tab (C4.2a): the file, trim and start check box (AUD-001, AUD-003, ACT-042), the Cue list
/// with nudges and typing (AUD-011), the editor's own playback with click to seek (AUD-010) and Space to tap
/// (AUD-008), and the preview slide that follows the Cues as the service would (decision 4). Each change goes through
/// the editor's undo history as one step; the editor calls <see cref="Refresh"/> after any change and on undo. The
/// view calls <see cref="Tick"/> about every 30 ms while <see cref="IsPlaying"/>. Use on the UI thread.
/// </summary>
public sealed class AudioTabViewModel : ObservableObject, IDisposable
{
    public const string BlockedReason = "The service's audio is playing";

    public const string SkipNote =
        "Audio cues need every slide: the Skipped marks are cleared, and Services that skip slides of this Show will show them all.";

    private readonly Func<Show> show;
    private readonly Action<Show> change;
    private readonly IEditorPrompts prompts;
    private readonly EditorAudioTools? tools;
    // One collection for the editor's life, emptied on Dispose: WPF's binding engine keeps a closed window's collection
    // views for a while, and a row's callback reaches this view-model and its window (F23, PLT-005).
    private readonly ObservableCollection<CueRow> rows = [];
    private LibraryRelativePath? lengthPath;
    private TimeSpan? length;
    private AudioTrack? playingTrack;
    private CueCrossing? crossing;
    private TimeSpan position;
    private Id<Slide>? previewSlide;
    private int selectedRowIndex = -1;
    private string? badTrimStart;
    private string? badTrimEnd;
    private string? playNotice;
    private string? skipNote;
    private bool shown;
    private LibraryRelativePath? peaksPath;
    private byte[]? peaks;
    private CancellationTokenSource? reading;

    /// <param name="change">Records a changed Show as one undo step.</param>
    /// <param name="tools">The player, file lengths and import; null turns playback and Choose file… off.</param>
    public AudioTabViewModel(Func<Show> show, Action<Show> change, IEditorPrompts prompts, EditorAudioTools? tools)
    {
        this.show = show;
        this.change = change;
        this.prompts = prompts;
        this.tools = tools;
        if (tools is not null)
        {
            tools.Player.Ended += OnEnded;
            tools.Player.BlockedChanged += OnBlockedChanged;
            if (tools.Waveforms is { } waveforms) waveforms.PresentingChanged += LoadPeaks;
        }
        Refresh();
    }

    private Show Show => show();

    private AudioTrack? Audio => Show.Audio;

    // ---- File, trim and start Action (decisions 8, 9, 11) ----

    public bool HasAudio => Audio is not null;

    public string FileText => Audio?.MediaPath.Value ?? "No audio file";

    /// <summary>The file's length, or null when it is unknown or missing.</summary>
    public TimeSpan? Length => length;

    public string LengthText => length is { } l ? CueTime.Format(l) : "";

    public bool IsFileMissing => HasAudio && tools is not null && length is null;

    /// <summary>A missing file, a failed play and the Skipped-marks note (SAFE-006, decision 10).</summary>
    public IReadOnlyList<string> Notices =>
        [.. new[] { IsFileMissing ? $"Audio file missing: {Audio!.MediaPath}" : null, playNotice, skipNote }.OfType<string>()];

    /// <summary>Said in the timeline's empty waveform area when the file is missing, or null (SAFE-006, F26).</summary>
    public string? TimelineMessage => IsFileMissing ? "Audio file missing" : null;

    public bool CanChooseFile => tools is not null;

    /// <summary>Choose file…: the MP3 is copied into the Library and attached, or replaces the file keeping the Cues (decision 8).</summary>
    public void ChooseFile()
    {
        if (tools is null) return;
        Stop();
        if (prompts.ChooseAudio() is not { } file) return;
        var import = tools.Import(file);
        if (import.Path is not { } path)
        {
            prompts.ShowError(import.Error ?? "The audio file can't be copied into the Library.");
            return;
        }
        Apply(AudioEditing.Attach(Show, path));
    }

    /// <summary>Removes the track, its Cues and the start Action (decision 8).</summary>
    public void Remove()
    {
        Stop();
        if (HasAudio) Apply(AudioEditing.Remove(Show));
    }

    /// <summary>"Start the audio when the Show starts" (ACT-042, decision 9).</summary>
    public bool StartsWithShow
    {
        get => AudioEditing.HasStartAction(Show);
        set => Apply(AudioEditing.SetStartAction(Show, value));
    }

    /// <summary>The song's volume, 0-100 (AUD-023); 100 without audio, when the slider is greyed.</summary>
    public int VolumePercent => (int)Math.Round((Audio?.Volume ?? 1) * 100);

    /// <summary>While the slider's thumb is dragged: the playing preview follows, with no undo step (C10.3 decision 8).</summary>
    public void PreviewVolume(int percent)
    {
        if (IsPlaying) tools!.Player.SetVolume(Math.Clamp(percent, 0, 100) / 100.0);
    }

    /// <summary>The slider released or moved by a key: one undo step.</summary>
    public void SetVolume(int percent) => Apply(AudioEditing.SetVolume(Show, percent / 100.0));

    public TimeSpan? TrimStart => Audio?.TrimStart;

    public TimeSpan? TrimEnd => Audio?.TrimEnd;

    /// <summary>Trim Start as typed: <c>0:02.4</c>, empty for none. A bad or refused entry stays and turns the field red.</summary>
    public string TrimStartText
    {
        get => badTrimStart ?? Format(TrimStart);
        set => TypeTrim(value, start: true);
    }

    public string TrimEndText
    {
        get => badTrimEnd ?? Format(TrimEnd);
        set => TypeTrim(value, start: false);
    }

    public bool TrimStartError => badTrimStart is not null;

    public bool TrimEndError => badTrimEnd is not null;

    /// <summary>A Trim Start marker dropped on the timeline: stops a second before Trim End (decision 7).</summary>
    public void MoveTrimStart(TimeSpan at)
    {
        if ((TrimEnd ?? length) is { } end && at > end - AudioEditing.MinTrimLength) at = end - AudioEditing.MinTrimLength;
        ApplyTrim(at, TrimEnd);
    }

    public void MoveTrimEnd(TimeSpan at)
    {
        var start = TrimStart ?? TimeSpan.Zero;
        if (at < start + AudioEditing.MinTrimLength) at = start + AudioEditing.MinTrimLength;
        ApplyTrim(TrimStart, at);
    }

    // ---- Cues (decisions 2, 6, 7, 10) ----

    public IReadOnlyList<CueRow> Rows => rows;

    public IReadOnlyList<TimelineCue> Markers { get; private set; } = [];

    public int SelectedRowIndex
    {
        get => selectedRowIndex;
        set => SetProperty(ref selectedRowIndex, value);
    }

    public CueRow? SelectedRow => selectedRowIndex >= 0 && selectedRowIndex < rows.Count ? rows[selectedRowIndex] : null;

    /// <summary>−0.5, −0.1, +0.1, +0.5 s on the selected row's Cue.</summary>
    public void Nudge(double seconds)
    {
        if (SelectedRow is { } row) ApplyCue(AudioEditing.Nudge(Show, row.SlideId, TimeSpan.FromSeconds(seconds), length));
    }

    /// <summary>Clear Cue on the selected row.</summary>
    public void ClearCue()
    {
        if (SelectedRow is { } row) Apply(AudioEditing.ClearCue(Show, row.SlideId));
    }

    /// <summary>A Cue marker dropped on the timeline: one undo step on release (AUD-009).</summary>
    public void MoveCue(Id<Slide> slideId, TimeSpan at) => ApplyCue(AudioEditing.SetCue(Show, slideId, at, length));

    // ---- Playback (decisions 3, 4, 5) ----

    public bool IsPlaying => crossing is not null;

    public bool CanPlay => HasAudio && tools is { Player.IsBlocked: false } && length is not null;

    /// <summary>Why Play and clicks are off, or null.</summary>
    public string? PlayOffReason => !HasAudio || tools is null ? null
        : length is null ? $"Audio file missing: {Audio!.MediaPath}"
        : tools.Player.IsBlocked ? BlockedReason
        : null;

    public TimeSpan Position => position;

    public string PositionText => CueTime.Format(position);

    /// <summary>The slide the preview shows: the one the Cues show at the position, -1 for none.</summary>
    public int PreviewSlideIndex => previewSlide is { } id ? IndexOf(id) : -1;

    /// <summary>Play: from Trim Start to Trim End.</summary>
    public void Play()
    {
        if (Audio is { } audio) StartAt(AudioEditing.PlayRange(audio).From);
    }

    /// <summary>A click on the timeline: plays from there to Trim End, or to the file's end after Trim End (AUD-010).</summary>
    public void Seek(TimeSpan at)
    {
        if (length is { } l) StartAt(TimeSpan.FromTicks(Math.Clamp(at.Ticks, 0, l.Ticks)));
    }

    public void Stop()
    {
        if (!IsPlaying) return;
        position = tools!.Player.Position;
        tools.Player.Stop();
        Stopped();
    }

    /// <summary>The tab is shown: a missing file is looked for again and the waveform loads (C5.2g decision 3).</summary>
    public void Enter()
    {
        shown = true;
        LookAgain();
        LoadPeaks();
    }

    /// <summary>
    /// The tab is shown or the window activated: a missing file is read again, and once it's there the notices, Play
    /// and the waveform follow (SAFE-006, C11.2 decision 8). A file that is there isn't read again.
    /// </summary>
    public void LookAgain()
    {
        if (!IsFileMissing || tools!.LengthOf(Audio!.MediaPath) is not { } found) return;
        length = found;
        LoadPeaks();
        OnPropertyChanged(new PropertyChangedEventArgs(string.Empty));
    }

    /// <summary>Leaving the tab stops playback (decision 5). A waveform being read carries on.</summary>
    public void Leave()
    {
        shown = false;
        Stop();
    }

    // ---- Waveform (AUD-012, C5.2g decisions 3, 6) ----

    /// <summary>The file's waveform peaks, null until they are known or when the file can't be read.</summary>
    public byte[]? Peaks
    {
        get => peaks;
        private set => SetProperty(ref peaks, value);
    }

    /// <summary>
    /// The current file's peaks: from the cache, else read in the background, only while the tab is shown and, for a
    /// read, not while a service is presenting. A missing file is not read (SAFE-006).
    /// </summary>
    private void LoadPeaks()
    {
        if (!shown || tools?.Waveforms is not { } waveforms || peaks is not null || reading is not null) return;
        if (Audio?.MediaPath is not { } file || length is null) return;
        if (waveforms.Cached(file) is { } cached)
        {
            Peaks = cached;
            return;
        }
        if (!waveforms.IsPresenting) Read(waveforms, file);
    }

    private async void Read(IWaveformSource waveforms, LibraryRelativePath file)
    {
        var cancel = new CancellationTokenSource();
        reading = cancel;
        byte[]? read = null;
        try
        {
            read = await waveforms.ReadAsync(file, cancel.Token);
        }
        catch (Exception)
        {
            // Cancelled, or a file that failed: no waveform, the ruler still shows (decision 6).
        }
        if (!ReferenceEquals(reading, cancel)) return; // a new file or closing cancelled it
        reading = null;
        cancel.Dispose();
        Peaks = read;
    }

    private void CancelRead()
    {
        reading?.Cancel();
        reading?.Dispose();
        reading = null;
    }

    /// <summary>Space while playing: the slide after the preview's gets its Cue now and is shown (AUD-008, decision 3). True when it did.</summary>
    public bool Tap()
    {
        if (!IsPlaying || previewSlide is not { } shown || AudioEditing.NextSlideToTap(Show, shown) is not { } next) return false;

        position = tools!.Player.Position;
        previewSlide = next;
        SelectedRowIndex = IndexOf(next);
        ApplyCue(AudioEditing.SetCue(Show, next, position, length));
        RaisePosition();
        return true;
    }

    /// <summary>About every 30 ms while playing: the position, and the preview when a Cue is crossed (decision 4).</summary>
    public void Tick()
    {
        if (!IsPlaying) return;
        position = tools!.Player.Position;
        if (!tools.Player.IsPlaying)
        {
            Stopped();
            return;
        }
        if (crossing!.Cross(position) is { } slide) previewSlide = slide;
        RaisePosition();
    }

    public void Dispose()
    {
        Stop();
        CancelRead();
        rows.Clear();
        if (tools is null) return;
        tools.Player.Ended -= OnEnded;
        tools.Player.BlockedChanged -= OnBlockedChanged;
        if (tools.Waveforms is { } waveforms) waveforms.PresentingChanged -= LoadPeaks;
    }

    // ---- Refresh ----

    /// <summary>After any change to the Show (here, elsewhere in the editor, undo): rows, markers, length, playback.</summary>
    public void Refresh()
    {
        var audio = Audio;
        if (IsPlaying && (audio is null || audio.MediaPath != playingTrack!.MediaPath)) Stop();
        if (audio?.MediaPath != lengthPath)
        {
            lengthPath = audio?.MediaPath;
            length = audio is not null ? tools?.LengthOf(audio.MediaPath) : null;
        }
        if (audio?.MediaPath != peaksPath)
        {
            peaksPath = audio?.MediaPath;
            CancelRead();
            peaks = null;
            LoadPeaks();
        }
        if (IsPlaying && audio != playingTrack)
        {
            if (audio!.Volume != playingTrack!.Volume) tools!.Player.SetVolume(audio.Volume);
            Follow(audio, position);
        }
        if (previewSlide is not { } preview || IndexOf(preview) < 0) previewSlide = AudioEditing.SlideAt(Show, position);
        if (audio is not { Cues.Length: > 0 }) skipNote = null;
        badTrimStart = badTrimEnd = null;
        RefreshRows();
        OnPropertyChanged(new PropertyChangedEventArgs(string.Empty));
    }

    private void RefreshRows()
    {
        var slides = Show.Slides;
        if (rows.Count != slides.Length || rows.Where((r, i) => r.SlideId != slides[i].Id).Any())
        {
            rows.Clear();
            for (var i = 0; i < slides.Length; i++) rows.Add(new CueRow(i + 1, slides[i].Id, TypeCue));
        }

        var markers = new List<TimelineCue>();
        for (var i = 0; i < slides.Length; i++)
        {
            var row = rows[i];
            var cue = AudioEditing.CueOf(Show, row.SlideId);
            var outside = cue is not null && AudioEditing.IsOutsideTrim(Audio!, cue.Position);
            row.Label = slides[i].Label;
            row.IsOutsideTrim = outside;
            row.Show(row.IsFirst ? "start" : Format(cue?.Position));
            if (cue is not null) markers.Add(new TimelineCue(row.SlideId, row.Number, row.Label, cue.Position, outside));
        }
        Markers = markers;
    }

    // ---- Internals ----

    private void StartAt(TimeSpan from)
    {
        if (!CanPlay) return;
        var audio = Audio!;
        var until = AudioEditing.PlayRange(audio).Until is { } end && end > from ? end : (TimeSpan?)null;
        var result = tools!.Player.Play(audio.MediaPath, from, until, audio.Volume);
        playNotice = result.FailureNotice;
        if (result.IsStarted)
        {
            position = from;
            previewSlide = AudioEditing.SlideAt(Show, from);
            Follow(audio, from);
        }
        else
        {
            Stopped();
        }
        OnPropertyChanged(new PropertyChangedEventArgs(string.Empty));
    }

    /// <summary>Follows the track's Cues from the position on, passing those behind it (decision 4).</summary>
    private void Follow(AudioTrack audio, TimeSpan from)
    {
        playingTrack = audio;
        crossing = new CueCrossing(audio);
        crossing.SkipTo(from);
    }

    private void Stopped()
    {
        crossing = null;
        playingTrack = null;
        OnPropertyChanged(nameof(IsPlaying));
        RaisePosition();
    }

    private void OnEnded(AudioEndReason _)
    {
        if (!IsPlaying) return;
        position = tools!.Player.Position;
        Stopped();
    }

    private void OnBlockedChanged()
    {
        if (tools!.Player.IsBlocked) Stop();
        OnPropertyChanged(nameof(CanPlay));
        OnPropertyChanged(nameof(PlayOffReason));
    }

    private void RaisePosition()
    {
        OnPropertyChanged(nameof(Position));
        OnPropertyChanged(nameof(PositionText));
        OnPropertyChanged(nameof(PreviewSlideIndex));
    }

    private void TypeCue(CueRow row, string text)
    {
        if (row.IsFirst) return;
        if (string.IsNullOrWhiteSpace(text))
            Apply(AudioEditing.ClearCue(Show, row.SlideId));
        else if (CueTime.TryParse(text, out var at))
            ApplyCue(AudioEditing.SetCue(Show, row.SlideId, at, length));
        else
            row.Show(text, error: true);
    }

    private void TypeTrim(string text, bool start)
    {
        TimeSpan? at = null;
        if (!string.IsNullOrWhiteSpace(text))
        {
            if (!CueTime.TryParse(text, out var parsed))
            {
                BadTrim(text, start);
                return;
            }
            at = parsed;
        }
        if (!ApplyTrim(start ? at : TrimStart, start ? TrimEnd : at)) BadTrim(text, start);
    }

    private void BadTrim(string text, bool start)
    {
        if (start) badTrimStart = text;
        else badTrimEnd = text;
        OnPropertyChanged(start ? nameof(TrimStartText) : nameof(TrimEndText));
        OnPropertyChanged(start ? nameof(TrimStartError) : nameof(TrimEndError));
    }

    private bool ApplyTrim(TimeSpan? start, TimeSpan? end)
    {
        var result = AudioEditing.SetTrim(Show, start, end, length);
        if (result.Succeeded) Apply(result.Show);
        return result.Succeeded;
    }

    private void ApplyCue(AudioEditResult result)
    {
        if (result.ClearedSkipMarks) skipNote = SkipNote;
        Apply(result.Show);
    }

    /// <summary>One undo step through the editor, which calls <see cref="Refresh"/>; an unchanged Show just refreshes.</summary>
    private void Apply(Show next)
    {
        if (ReferenceEquals(next, Show)) Refresh();
        else change(next);
    }

    private int IndexOf(Id<Slide> slideId) => AudioEditing.IndexOfSlide(Show, slideId);

    private static string Format(TimeSpan? time) => time is { } t ? CueTime.Format(t) : "";
}
