using System.Windows.Threading;
using ChurchSlides.App.Catalog;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.App.Tests.Editing;
using ChurchSlides.App.Tests.Services;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Tests;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.App.Tests;

/// <summary>
/// Smoke test of the hand-wired app (C2.2 decision 3): the real object graph against a temp sample Library, a fake
/// clock and one fake display. Catches wiring and disposal mistakes the unit tests don't.
/// </summary>
public sealed class CompositionTests : IDisposable
{
    private static readonly DisplayInfo OneDisplay = new(@"\\.\DISPLAY1", new PixelRect(0, 0, 640, 400), IsPrimary: true, RefreshHz: 60);

    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-app-" + Guid.NewGuid().ToString("N"));
    private string LibraryFolder => Path.Combine(root, "Library");
    private string LocalFolder => Path.Combine(root, "Local");

    public CompositionTests() => Assert.Empty(SampleLibrary.Write(new FolderLibrary(LibraryFolder)));

    /// <summary>The image cache may still be writing a pre-rendered background when the test ends: retry, then leave it.</summary>
    public void Dispose()
    {
        for (var attempt = 0; attempt < 20 && Directory.Exists(root); attempt++)
        {
            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (IOException)
            {
                Thread.Sleep(50);
            }
        }
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    private static void OnUiThread(Action test) => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        test();
    });

    private Composition Build(FakeClock clock) =>
        new(new LocalDataPaths(LocalFolder), LibraryFolder, clock, [OneDisplay], new FileLog(Path.Combine(LocalFolder, "logs", "app.log")));

    private Dictionary<string, DateTime> LibraryFiles() =>
        Directory.GetFiles(LibraryFolder, "*", SearchOption.AllDirectories).ToDictionary(f => f, File.GetLastWriteTimeUtc);

    [Fact]
    public void LIB_004_TMR_001_a_timer_dropped_from_an_older_service_is_logged_unless_the_library_has_it() => OnUiThread(() =>
    {
        // As the C5.1b app wrote it: version 1 with Timers on the Service. ServiceStart is in the sample library.json.
        var path = Directory.GetFiles(Path.Combine(LibraryFolder, "services")).Single();
        var envelope = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        envelope["schemaVersion"] = 1;
        envelope["data"]!["timers"] = System.Text.Json.Nodes.JsonNode.Parse("""
            [
              { "name": "ServiceStart", "type": "CountdownDuration", "duration": "00:05:00", "endBehavior": "HoldAtZero", "warningThresholdSeconds": 0, "autoStartOnDisplay": true },
              { "name": "Sermon", "type": "CountdownDuration", "duration": "00:30:00", "endBehavior": "HoldAtZero", "warningThresholdSeconds": 0, "autoStartOnDisplay": true }
            ]
            """);
        File.WriteAllText(path, envelope.ToJsonString());

        using (var composition = Build(new FakeClock()))
            Assert.Equal(SampleLibrary.ServiceId, composition.Session!.State.Service.Id);

        var log = File.ReadAllText(Path.Combine(LocalFolder, "logs", "app.log"));
        Assert.Contains("Timer \"Sermon\"", log);
        Assert.DoesNotContain("Timer \"ServiceStart\"", log);
    });

    private string Log() => File.ReadAllText(Path.Combine(LocalFolder, "logs", "app.log"));

    [Fact]
    public void PLT_006_stopping_writes_the_presenting_summary_with_its_figures() => OnUiThread(() =>
    {
        var clock = new FakeClock();
        using var composition = Build(clock);
        var session = composition.Session!;

        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        composition.ReportWorkingSet(281L << 20);
        clock.Now = clock.Now.AddMinutes(3);
        session.StopPresenting(CommandOrigin.Operator);

        var line = Assert.Single(Log().Split(Environment.NewLine), l => l.Contains(" Presenting ", StringComparison.Ordinal));
        Assert.Matches(@"Presenting 3 min: [1-9][0-9]* swaps, p50 [0-9]+ ms", line);
        Assert.Contains("working set peak 281 MB", line);
        Assert.DoesNotContain("Output swap", Log()); // a quick swap has no line of its own
    });

    [Fact]
    public void PLT_006_exit_while_presenting_writes_the_summary() => OnUiThread(() =>
    {
        var composition = Build(new FakeClock());
        composition.Session!.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        composition.Dispose();

        Assert.Contains("Presenting 0 min:", Log());
    });

    [Fact]
    public void PLT_006_nothing_is_written_when_presenting_never_started() => OnUiThread(() =>
    {
        Build(new FakeClock()).Dispose();

        Assert.DoesNotContain("Presenting ", Log());
    });

    [Fact]
    public void LIVE_009_presents_the_sample_service_end_to_end_and_shuts_down_cleanly() => OnUiThread(() =>
    {
        var before = LibraryFiles();
        var clock = new FakeClock();
        var composition = Build(clock);

        var session = Assert.IsType<PresentationSession>(composition.Session); // the newest Service opens at startup
        Assert.Equal(SampleLibrary.ServiceId, session.State.Service.Id);
        Assert.True(composition.OutputStage.Showing.IsBlack); // not presenting (LIVE-018)
        Assert.False(composition.Placement.FullScreen); // one display: windowed (LIVE-002)

        session.StartPresenting(ServiceMode.Live, CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        var first = composition.OutputStage.Showing.Slide;
        session.Next(CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide != first);
        Assert.NotNull(composition.NextPreview.Showing.Slide);
        session.StopPresenting(CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.IsBlack);

        var renderThread = composition.RenderThread;
        composition.Dispose();
        Dispatching.Until(() => renderThread.HasStopped);

        var state = new FolderLibrary(LibraryFolder).ServiceStates.Load(SampleLibrary.ServiceId);
        Assert.Equal(ServiceMode.Live, state.State.Mode); // MODE-005
        var after = LibraryFiles();
        var written = after.Where(f => !before.TryGetValue(f.Key, out var t) || t != f.Value).Select(f => Path.GetRelativePath(LibraryFolder, f.Key).Replace('\\', '/')).Order().ToList();
        Assert.Equal([$"logs/ccli/{SampleLibrary.ServiceId}.json", $"service-state/{SampleLibrary.ServiceId}.json"], written); // MODE-005, CCLI-010
    });

    [Fact]
    public void LIB_007_the_watcher_runs_while_open_and_stops_on_dispose() => OnUiThread(() =>
    {
        var clock = new FakeClock();
        var composition = Build(clock);
        var updates = 0;
        composition.Watcher.Updated += _ => Interlocked.Increment(ref updates);
        var settingsFile = Path.Combine(LibraryFolder, "library.json");

        File.SetLastWriteTimeUtc(settingsFile, DateTime.UtcNow.AddMinutes(1));
        File.AppendAllText(settingsFile, " ");
        Dispatching.Until(() =>
        {
            clock.Now = clock.Now.AddSeconds(1); // the debouncer's quiet period runs on the clock
            return Volatile.Read(ref updates) > 0;
        });

        composition.Dispose();
        var seen = Volatile.Read(ref updates);
        File.AppendAllText(settingsFile, " ");
        for (var i = 0; i < 10; i++)
        {
            clock.Now = clock.Now.AddSeconds(1);
            Dispatching.For(50);
        }
        Assert.Equal(seen, Volatile.Read(ref updates));
    });

    [Fact]
    public void AUD_012_the_waveforms_know_when_a_service_is_presenting() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var session = composition.Session!;
        Assert.False(composition.Waveforms.IsPresenting); // a Service open but not presenting: reads may run

        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        Assert.True(composition.Waveforms.IsPresenting);

        session.StopPresenting(CommandOrigin.Operator);
        Assert.False(composition.Waveforms.IsPresenting);
    });

    [Fact]
    public void LIVE_040_a_library_change_to_the_presented_show_reaches_the_output() => OnUiThread(() =>
    {
        var clock = new FakeClock();
        using var composition = Build(clock);
        var session = composition.Session!;
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        var before = composition.OutputStage.Showing.Slide;

        // Another PC changes the transition setting: every cached model is dropped and the current slide re-sent with a Cut.
        var library = new FolderLibrary(LibraryFolder);
        var settings = library.Settings.Load();
        Assert.Equal(SaveOutcome.Saved, library.Settings.Save(settings.Result.Value! with { Transition = TransitionKind.Cut }, settings.Stamp).Outcome);
        Dispatching.Until(() =>
        {
            clock.Now = clock.Now.AddSeconds(1);
            return composition.Loaded.Settings.Transition == TransitionKind.Cut;
        });

        Dispatching.Until(() => composition.OutputStage.Showing.Slide is { } now && !ReferenceEquals(now, before));
        Assert.True(session.State.IsPresenting);
    });

    [Fact]
    public void LIVE_040_saving_in_the_show_editor_reaches_the_output_and_writes_only_that_show() => OnUiThread(() =>
    {
        var clock = new FakeClock();
        using var composition = Build(clock);
        var session = composition.Session!;
        var item = session.State.Sequence.Items.First(i => i.Show?.Id == SampleLibrary.AmazingGraceId);
        var slide = new SlideRef(item.ItemId, item.Slides[0].SlideId);
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        session.GoToSlide(new SlideTarget(slide.SlideId, slide.ItemId), CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        var shown = composition.OutputStage.Showing.Slide;
        var before = LibraryFiles();

        var edit = composition.EditShow(SampleLibrary.AmazingGraceId, out var problem) ?? throw new InvalidOperationException(problem);
        var vm = new ShowEditorViewModel(edit, composition.Loaded, new FakePrompts());
        vm.SetText(new RichText { Paragraphs = [new Paragraph { Inlines = [new TextRun { Text = "Amazing love" }] }] }, 12, 12);
        Assert.True(vm.Save());

        var model = composition.ModelFor(slide)!;
        Assert.Equal("Amazing love", ((RenderTextRun)model.TextBoxes[0].Paragraphs[0].Runs[0]).Text);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is { } now && !ReferenceEquals(now, shown));
        var written = LibraryFiles().Where(f => !before.TryGetValue(f.Key, out var t) || t != f.Value).Select(f => f.Key).ToList();
        Assert.EndsWith(SampleLibrary.AmazingGraceId + ".json", Assert.Single(written));
        Assert.Empty(composition.Drafts.List().Drafts);
    });

    [Fact]
    public void CAT_005_the_search_finds_a_show_created_in_the_catalog_and_drops_a_deleted_one() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var changes = new List<LibraryChanges>();
        composition.LibraryChanged += changes.Add;
        var catalog = composition.Catalog(_ => false);
        var category = composition.Loaded.Categories[0].Id;
        Assert.NotEmpty(composition.Search.Search(new SearchQuery("amazing")));

        var created = Assert.IsType<CatalogResult.Done>(catalog.Create("Zebra Song", ShowKind.Song, category));
        Assert.Equal(created.ShowId, Assert.Single(composition.Search.Search(new SearchQuery("zebra"))).ShowId);

        Assert.IsType<CatalogResult.Done>(catalog.Delete(created.ShowId!.Value));
        Assert.Empty(composition.Search.Search(new SearchQuery("zebra")));
        Assert.Equal(2, changes.Count);
        Assert.All(changes, c => Assert.True(c.IsOwn));
    });

    [Fact]
    public void TPL_003_saving_the_template_of_the_presenting_slide_resends_it_with_the_new_background() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var changes = new List<LibraryChanges>();
        composition.LibraryChanged += changes.Add;
        var session = composition.Session!;
        var item = session.State.Sequence.Items.First(i => i.Show?.Id == SampleLibrary.AmazingGraceId);
        var slide = new SlideRef(item.ItemId, item.Slides[0].SlideId);
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        session.GoToSlide(new SlideTarget(slide.SlideId, slide.ItemId), CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        var shown = composition.OutputStage.Showing.Slide;
        var navy = new Background { Kind = MediaKind.SolidColor, ColorHex = "#0B2545" };

        var edit = composition.EditTemplate(composition.ModelFor(slide)!.TemplateId, out var problem) ?? throw new InvalidOperationException(problem);
        edit.Change(TemplateEditing.SetBackground(edit.Draft, navy).Template);
        Assert.IsType<EditSaveResult.Saved>(edit.Save());

        Assert.Equal(navy, composition.ModelFor(slide)!.Background);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is { } now && !ReferenceEquals(now, shown));
        Assert.True(Assert.Single(changes) is { IsOwn: true, Templates: true });
        Assert.True(session.State.IsPresenting);
    });

    [Fact]
    public void TPL_013_a_new_category_default_reaches_the_presenting_slide_at_once() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var session = composition.Session!;
        var item = session.State.Sequence.Items.First(i => i.Show?.Id == SampleLibrary.AmazingGraceId);
        var slide = new SlideRef(item.ItemId, item.Slides[0].SlideId);
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        session.GoToSlide(new SlideTarget(slide.SlideId, slide.ItemId), CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        var shown = composition.OutputStage.Showing.Slide;
        var plain = composition.Loaded.Templates.Single(t => t.Name == "Plain");
        var hymns = composition.Loaded.FindShow(SampleLibrary.AmazingGraceId)!.CategoryId;

        Assert.IsType<CatalogResult.Done>(composition.Catalog(_ => false).SetCategoryTemplate(hymns, plain.Id));

        Assert.Equal(plain.Id, composition.ModelFor(slide)!.TemplateId);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is { } now && !ReferenceEquals(now, shown));
    });

    [Fact]
    public void LIVE_040_a_show_created_in_the_catalog_and_given_a_slide_in_the_editor_is_found_and_presented() => OnUiThread(() =>
    {
        var clock = new FakeClock();
        using var composition = Build(clock);
        var created = Assert.IsType<CatalogResult.Done>(composition.Catalog(_ => false).Create("Zebra Song", ShowKind.Song, composition.Loaded.Categories[0].Id));
        var showId = created.ShowId!.Value;

        var edit = composition.EditShow(showId, out var problem) ?? throw new InvalidOperationException(problem);
        var vm = new ShowEditorViewModel(edit, composition.Loaded, new FakePrompts());
        vm.AddSlide();
        vm.SetText(new RichText { Paragraphs = [new Paragraph { Inlines = [new TextRun { Text = "Striped and free" }] }] }, 16, 16);
        Assert.True(vm.Save());

        Assert.Equal(2, composition.Loaded.FindShow(showId)!.Slides.Length);
        Assert.Equal(showId, Assert.Single(composition.Search.Search(new SearchQuery("striped"))).ShowId); // in lyrics
        var catalogList = new ShowSearchViewModel(composition.Search, () => composition.Loaded.Categories, composition.Loaded.FindShow) { Text = "zebra" };
        Assert.Equal("Zebra Song", Assert.Single(catalogList.Results).Title);

        var service = new Service
        {
            Id = Id<Service>.New(),
            Name = "Zebra Service",
            Date = new DateOnly(2026, 12, 13),
            Items = [ShowItems.AddReference(composition.Loaded.FindShow(showId)!)],
        };
        Assert.True(new FolderLibrary(LibraryFolder).Services.Save(service, null).Succeeded); // as another PC would
        Dispatching.Until(() =>
        {
            clock.Now = clock.Now.AddSeconds(1); // the watcher's quiet period runs on the clock
            return composition.Loaded.FindService(service.Id) is not null;
        });
        composition.Open(service.Id);
        var session = composition.Session!;
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        session.Next(CommandOrigin.Operator);
        var current = session.State.Current!.Value;
        var model = composition.ModelFor(current)!;
        Assert.Contains(model.TextBoxes.SelectMany(b => b.Paragraphs).SelectMany(p => p.Runs).OfType<RenderTextRun>(), r => r.Text == "Striped and free");
    });

    [Fact]
    public void CAT_005_an_editor_save_updates_the_search_title_and_raises_library_changed_as_our_own() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var changes = new List<LibraryChanges>();
        composition.LibraryChanged += changes.Add;
        var edit = composition.EditShow(SampleLibrary.AmazingGraceId, out var problem) ?? throw new InvalidOperationException(problem);

        edit.Change(edit.Draft with { Title = "Wondrous Grace" });
        Assert.IsType<EditSaveResult.Saved>(edit.Save());

        Assert.Equal("Wondrous Grace", Assert.Single(composition.Search.Search(new SearchQuery("wondrous"))).Title);
        var change = Assert.Single(changes);
        Assert.True(change.IsOwn);
        Assert.Contains(SampleLibrary.AmazingGraceId, change.Shows);
    });

    [Fact]
    public void LIVE_040_a_service_editor_save_updates_loaded_and_the_presenting_session_which_stays_on_its_slide() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var changes = new List<LibraryChanges>();
        composition.LibraryChanged += changes.Add;
        var session = composition.Session!;
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        session.Next(CommandOrigin.Operator);
        var current = session.State.Current!.Value;
        var edit = composition.EditService(SampleLibrary.ServiceId, out var problem) ?? throw new InvalidOperationException(problem);

        var added = ShowItems.AddReference(composition.Loaded.FindShow(SampleLibrary.AmazingGraceId)!);
        edit.Change(ServiceItems.Insert(edit.Draft, 0, added) with { Name = "Renamed Service" });
        Assert.IsType<EditSaveResult.Saved>(edit.Save());

        Assert.Equal("Renamed Service", composition.Loaded.FindService(SampleLibrary.ServiceId)!.Name);
        Assert.Contains(composition.Loaded.Services, s => s.Name == "Renamed Service");
        Assert.Equal(added.Id, session.State.Service.Items[0].Id); // re-anchored onto the saved Service (ARCH 5.2)
        Assert.Equal(current, session.State.Current); // the current item is still there, so the slide stays
        var change = Assert.Single(changes);
        Assert.True(change.IsOwn);
        Assert.Contains(SampleLibrary.ServiceId, change.Services);
    });

    [Fact]
    public void LIVE_040_AS_06_a_slide_edited_in_a_copy_editor_while_presenting_reaches_the_output_on_save() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var session = composition.Session!;
        var events = new List<PresentationEvent>();
        var welcome = session.State.Sequence.Items[1];
        var slide = new SlideRef(welcome.ItemId, welcome.Slides[0].SlideId);
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        session.GoToSlide(new SlideTarget(slide.SlideId, slide.ItemId), CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        var shown = composition.OutputStage.Showing.Slide;
        var catalogFile = File.ReadAllText(Directory.GetFiles(LibraryFolder, $"*{welcome.Show!.Id}.json", SearchOption.AllDirectories).Single());
        session.EventRaised += events.Add;

        var edit = composition.EditService(SampleLibrary.ServiceId, out var problem) ?? throw new InvalidOperationException(problem);
        var services = new ServiceEditorViewModel(edit, composition.Loaded, composition.Search, new FakeServicePrompts()) { ItemIndex = 1 };
        var opening = Assert.IsType<SlideEditOpening.ServiceCopy>(services.EditSlides());
        var copy = new ShowEditorViewModel(opening.Target, composition.Loaded, new FakePrompts());
        copy.SetText(new RichText { Paragraphs = [new Paragraph { Inlines = [new TextRun { Text = "Welcome, friends" }] }] }, 16, 16);
        Assert.True(copy.Save());

        Assert.Equal(slide, session.State.Current); // the fork kept the item and slide Ids
        var model = composition.ModelFor(slide)!;
        Assert.Equal("Welcome, friends", ((RenderTextRun)model.TextBoxes[0].Paragraphs[0].Runs[0]).Text);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is { } now && !ReferenceEquals(now, shown));
        Assert.DoesNotContain(events, e => e.Kind == PresentationEventKind.SlideDisplayed);
        Assert.Equal(catalogFile, File.ReadAllText(Directory.GetFiles(LibraryFolder, $"*{welcome.Show!.Id}.json", SearchOption.AllDirectories).Single()));
    });

    [Fact]
    public void LIVE_040_VAR_007_saving_a_value_while_presenting_resends_the_current_slide_with_it() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var session = composition.Session!;
        var welcome = session.State.Sequence.Items[1];
        var slide = new SlideRef(welcome.ItemId, welcome.Slides[1].SlideId); // "Today": "with {{preacher}}"
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        session.GoToSlide(new SlideTarget(slide.SlideId, slide.ItemId), CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        var shown = composition.OutputStage.Showing.Slide;

        var edit = composition.EditService(SampleLibrary.ServiceId, out var problem) ?? throw new InvalidOperationException(problem);
        var services = new ServiceEditorViewModel(edit, composition.Loaded, composition.Search, new FakeServicePrompts());
        services.Variables.Single(r => r.Name == "preacher").Value = "Pastor Lee";
        Assert.True(services.Save());

        Assert.Equal(slide, session.State.Current);
        var text = string.Concat(composition.ModelFor(slide)!.TextBoxes.SelectMany(b => b.Paragraphs).SelectMany(p => p.Runs).OfType<RenderTextRun>().Select(r => r.Text));
        Assert.Contains("Pastor Lee", text, StringComparison.Ordinal);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is { } now && !ReferenceEquals(now, shown));
    });

    [Fact]
    public void LIVE_043_LIVE_040_skipping_the_current_slide_keeps_the_output_and_next_moves_on() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var session = composition.Session!;
        var grace = session.State.Sequence.Items.First(i => i.Show?.Title == "Amazing Grace");
        var first = new SlideRef(grace.ItemId, grace.Slides[0].SlideId);
        var second = new SlideRef(grace.ItemId, grace.Slides[1].SlideId);
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        session.GoToSlide(new SlideTarget(first.SlideId, first.ItemId), CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);

        var log = new FileLog(Path.Combine(LocalFolder, "logs", "editors.log"));
        using var editors = new ServiceEditors(composition, new ShowEditors(composition, log));
        Assert.True(editors.SkipFromOperator(SampleLibrary.ServiceId, first.ItemId, first.SlideId, skipped: true, owner: null));

        Assert.Equal(first, session.State.Current); // LIVE-017: it stays on the Output
        Assert.True(session.State.Sequence.Items.First(i => i.ItemId == grace.ItemId).Slides[0].IsSkipped);
        session.Next(CommandOrigin.Operator);
        Assert.Equal(second, session.State.Current);
        var saved = composition.Library.Services.Load(SampleLibrary.ServiceId)!.Result.Value!;
        Assert.Contains(first.SlideId, ((ShowItem)saved.Items.First(i => i.Id == first.ItemId)).SkippedSlideIds);
    });

    [Fact]
    public void LIVE_002_a_second_display_appearing_moves_the_output_full_screen_at_its_size() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var placements = new List<OutputPlacement>();
        composition.PlacementChanged += placements.Add;
        var projector = new DisplayInfo(@"\\.\DISPLAY2", new PixelRect(640, 0, 800, 600), IsPrimary: false, RefreshHz: 75);

        composition.SetDisplays([OneDisplay, projector]);

        var placement = Assert.Single(placements);
        Assert.True(placement.FullScreen);
        Assert.Equal(new PixelSize(800, 600), composition.OutputStage.Window.Output);
        Assert.Same(composition.OutputStage.Window, composition.NextPreview.Window);
        composition.SetDisplays([OneDisplay, projector]);
        Assert.Single(placements); // nothing changed, nothing re-done
    });

    [Fact]
    public void LIVE_001_the_output_is_shown_only_while_presenting() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var shown = new List<bool>();
        composition.OutputShownChanged += shown.Add;
        var session = composition.Session!;
        Assert.False(composition.IsOutputShown); // not from startup (F20)

        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        Assert.True(composition.IsOutputShown);
        session.SetMode(ServiceMode.Live, CommandOrigin.Operator);
        Assert.True(composition.IsOutputShown);
        session.StopPresenting(CommandOrigin.Operator);

        Assert.False(composition.IsOutputShown);
        Assert.Equal([true, false], shown); // Rehearse to Live keeps it open
    });

    private static LibrarySettings SaveSettings(Composition composition, Func<LibrarySettings, LibrarySettings> change)
    {
        var settings = composition.Settings();
        var current = settings.Load();
        Assert.IsType<SettingsResult.Done>(settings.Save(change(current.Settings), current.Stamp));
        return composition.Loaded.Settings;
    }

    private static void PresentFirstSlide(Composition composition)
    {
        composition.Session!.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
    }

    [Fact]
    public void SLD_004_a_saved_new_canvas_redraws_at_that_aspect_and_rewrites_no_show_or_template() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var changes = new List<LibraryChanges>();
        composition.LibraryChanged += changes.Add;
        PresentFirstSlide(composition);
        var shown = composition.OutputStage.Showing.Slide;
        var thumbnails = composition.Thumbnails;
        var before = LibraryFiles();

        SaveSettings(composition, s => s with { Canvas = CanvasAspect.Ratio4x3 });

        Assert.Equal(CanvasAspect.Ratio4x3, composition.OutputStage.Window.Aspect);
        Assert.Same(composition.OutputStage.Window, composition.CurrentPreview.Window);
        Assert.NotSame(thumbnails, composition.Thumbnails);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is { } now && !ReferenceEquals(now, shown));
        Assert.True(composition.Session!.State.IsPresenting);
        var written = LibraryFiles().Where(f => !before.TryGetValue(f.Key, out var t) || t != f.Value).Select(f => f.Key).ToList();
        Assert.EndsWith("library.json", Assert.Single(written)); // Q-012: warning only, no file rewritten
        Assert.True(Assert.Single(changes) is { IsOwn: true, Settings: true });
    });

    [Fact]
    public void REM_014_a_slide_of_the_open_service_has_a_picture_at_the_canvas_aspect_and_an_unknown_one_has_none() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var slide = composition.Session!.State.Sequence.All[0];
        byte[]? Picture(SlideRef of)
        {
            var picture = composition.PictureAsync(of, medium: true, default);
            Dispatching.Until(() => picture.IsCompleted);
            return picture.Result;
        }

        var before = Picture(slide);
        SaveSettings(composition, s => s with { Canvas = CanvasAspect.Ratio4x3 });

        Assert.NotNull(before);
        var after = System.Windows.Media.Imaging.BitmapFrame.Create(new MemoryStream(Picture(slide)!));
        Assert.Equal((267, 200), (after.PixelWidth, after.PixelHeight));
        Assert.Null(Picture(slide with { SlideId = Id<Slide>.New() }));
    });

    [Fact]
    public void LIVE_012_a_saved_logo_reaches_the_output_logo_layer() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        PresentFirstSlide(composition);
        composition.Session!.SetScreen(ScreenState.Logo, CommandOrigin.Operator);
        Dispatching.Until(() => composition.OutputStage.Showing.Logo is { Image: not null } && !composition.OutputStage.IsFading);

        SaveSettings(composition, s => s with { LogoPath = null });
        Dispatching.Until(() => composition.OutputStage.Showing.Logo is { Image: null, Missing: false }); // no logo set shows black (Q-004)

        var import = MediaFiles.Import(composition.Library.Layout, Path.Combine(LibraryFolder, "media", "images", "background-16x9.jpg"), MediaFileKind.Image);
        SaveSettings(composition, s => s with { LogoPath = import.Path });
        Dispatching.Until(() => composition.OutputStage.Showing.Logo is { Image: not null, Missing: false });
    });

    [Fact]
    public void LIVE_030_after_saving_cut_the_next_slide_change_is_a_cut() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        PresentFirstSlide(composition);
        SaveSettings(composition, s => s with { Transition = TransitionKind.Cut });
        Dispatching.Until(() => !composition.OutputStage.IsFading);
        var shown = composition.OutputStage.Showing.Slide;

        composition.Session!.Next(CommandOrigin.Operator);

        Dispatching.Until(() => composition.OutputStage.Showing.Slide is { } now && !ReferenceEquals(now, shown));
        Assert.False(composition.OutputStage.IsFading);
    });

    [Fact]
    public void TPL_010_a_saved_library_default_template_applies_to_a_show_with_no_other_template() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var session = composition.Session!;
        var welcome = session.State.Sequence.Items.First(i => i.Show?.Title == "Welcome");
        var slide = new SlideRef(welcome.ItemId, welcome.Slides[0].SlideId);
        var plain = composition.ModelFor(slide)!.TemplateId; // the Welcome Category has no default Template
        var other = composition.Loaded.TemplateSet.Templates.Keys.First(id => id != plain);

        SaveSettings(composition, s => s with { DefaultTemplateId = other });

        Assert.Equal(other, composition.ModelFor(slide)!.TemplateId);
    });

    [Fact]
    public void LIVE_001_set_output_display_moves_the_placement_and_null_goes_back_to_automatic() => OnUiThread(() =>
    {
        using var composition = Build(new FakeClock());
        var placements = new List<OutputPlacement>();
        composition.PlacementChanged += placements.Add;
        var second = new DisplayInfo(@"\\.\DISPLAY2", new PixelRect(640, 0, 800, 600), IsPrimary: false, RefreshHz: 60);
        var third = new DisplayInfo(@"\\.\DISPLAY3", new PixelRect(1440, 0, 1024, 768), IsPrimary: false, RefreshHz: 60);
        composition.SetDisplays([OneDisplay, second, third]);
        Assert.Equal(second, composition.Placement.Display); // automatic: the first that isn't the main one

        composition.SetOutputDisplay(third.DeviceName);
        Assert.Equal(third, composition.Placement.Display);
        Assert.Equal(new PixelSize(1024, 768), composition.OutputStage.Window.Output);

        composition.SetOutputDisplay(null);
        Assert.Equal(second, composition.Placement.Display);
        Assert.Equal(3, placements.Count);
    });

    [Fact]
    public void AS_03_a_cued_song_advances_the_output() => OnUiThread(() =>
    {
        var log = new List<string>();
        var player = new FakeAudioPlayer(log.Add);
        var composition = new Composition(new LocalDataPaths(LocalFolder), LibraryFolder, new FakeClock(), [OneDisplay],
            new FileLog(Path.Combine(LocalFolder, "logs", "app.log")), audio: player);
        var session = composition.Session!;
        var song = session.State.Sequence.Items.Single(i => i.Show?.Title == "River of Grace");
        session.StartPresenting(ServiceMode.Live, CommandOrigin.Operator);
        session.GoToItem(song.ItemId, CommandOrigin.Operator);
        session.StartAudio(CommandOrigin.Operator); // Play (C4.1 decision 1)
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is not null && !composition.OutputStage.IsFading);
        var first = composition.OutputStage.Showing.Slide;

        player.Position = TimeSpan.FromSeconds(20.5); // past the second slide's Cue at 20 s: the poller thread sees it

        var second = new SlideRef(song.ItemId, song.Slides[1].SlideId);
        Dispatching.Until(() => session.State.Current == second);
        Dispatching.Until(() => composition.OutputStage.Showing.Slide is { } now && !ReferenceEquals(now, first));
        Assert.Equal(TimeSpan.FromSeconds(20.5), session.Audio.Position);

        composition.Dispose(); // the session goes: audio stops
        Assert.Equal(["play media/audio/river-of-grace.mp3 0-end", "stop"], log);
    });
    [Fact]
    public void AUD_010_editor_audio_is_blocked_while_the_service_audio_plays() => OnUiThread(() =>
    {
        var serviceLog = new List<string>();
        var editorLog = new List<string>();
        using var composition = new Composition(new LocalDataPaths(LocalFolder), LibraryFolder, new FakeClock(), [OneDisplay],
            new FileLog(Path.Combine(LocalFolder, "logs", "app.log")), audio: new FakeAudioPlayer(serviceLog.Add), editorAudio: new FakeAudioPlayer(editorLog.Add));
        var editor = composition.AudioTools()!.Player;
        var blockedChanges = 0;
        editor.BlockedChanged += () => blockedChanges++;
        var song = LibraryRelativePath.Create("media/audio/river-of-grace.mp3");
        Assert.True(editor.Play(song, TimeSpan.FromSeconds(3), null, 1).IsStarted);

        var session = composition.Session!;
        var item = session.State.Sequence.Items.Single(i => i.Show?.Title == "River of Grace");
        session.StartPresenting(ServiceMode.Live, CommandOrigin.Operator);
        session.GoToItem(item.ItemId, CommandOrigin.Operator);
        session.StartAudio(CommandOrigin.Operator); // the operator's Play stops the editor's (C4.2 decision 5)

        Assert.True(editor.IsBlocked);
        Assert.False(editor.IsPlaying);
        Assert.Equal(["play media/audio/river-of-grace.mp3 3-end", "stop"], editorLog);
        Assert.False(editor.Play(song, TimeSpan.Zero, null, 1).IsStarted);

        session.StopAudio(CommandOrigin.Operator);
        Assert.False(editor.IsBlocked);
        Assert.Equal(2, blockedChanges);
        Assert.True(editor.Play(song, TimeSpan.Zero, null, 1).IsStarted);
    });

    [Fact]
    public void AUD_010_one_editor_play_takes_the_editor_player_from_another_which_sees_it_end() => OnUiThread(() =>
    {
        var editorLog = new List<string>();
        var player = new FakeAudioPlayer(editorLog.Add);
        using var composition = new Composition(new LocalDataPaths(LocalFolder), LibraryFolder, new FakeClock(), [OneDisplay],
            new FileLog(Path.Combine(LocalFolder, "logs", "app.log")), editorAudio: player);
        var first = composition.AudioTools()!.Player;
        var second = composition.AudioTools()!.Player;
        var firstEnded = 0;
        var secondEnded = 0;
        first.Ended += _ => firstEnded++;
        second.Ended += _ => secondEnded++;
        var song = LibraryRelativePath.Create("media/audio/river-of-grace.mp3");

        first.Play(song, TimeSpan.Zero, null, 1);
        player.Position = TimeSpan.FromSeconds(12);
        second.Play(song, TimeSpan.FromSeconds(40), null, 1);

        Assert.Equal(1, firstEnded);
        Assert.False(first.IsPlaying);
        Assert.Equal(TimeSpan.FromSeconds(12), first.Position); // where it was taken over
        Assert.True(second.IsPlaying);
        first.Stop(); // not its playback any more
        Assert.True(second.IsPlaying);

        player.RunOut(); // the end comes on the player's thread: marshalled to the editor that plays
        Dispatching.Until(() => secondEnded == 1);
        Assert.Equal(1, firstEnded);
    });

    [Fact]
    public void AUD_022_the_editor_player_stops_at_once() => OnUiThread(() =>
    {
        var editorLog = new List<string>();
        using var composition = new Composition(new LocalDataPaths(LocalFolder), LibraryFolder, new FakeClock(), [OneDisplay],
            new FileLog(Path.Combine(LocalFolder, "logs", "app.log")), editorAudio: new FakeAudioPlayer(editorLog.Add));
        var editor = composition.AudioTools()!.Player;
        editor.Play(LibraryRelativePath.Create("media/audio/river-of-grace.mp3"), TimeSpan.Zero, null, 1);

        editor.FadeOut(); // C10.3 decision 9: the editors' player cuts

        Assert.Equal("stop", editorLog[^1]);
        Assert.False(editor.IsPlaying);
    });
}
