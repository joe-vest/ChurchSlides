using System.Security.Cryptography;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Storage.Tests;

/// <summary>LIB-008 (machine-local data) and SAFE-001/002 (the draft store).</summary>
public class LocalDataTests
{
    private static string Fingerprint(TempFolder folder) =>
        string.Join("|", folder.Files().Select(f =>
            f + ":" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(folder.Combine(f.Split('/')))))));

    // ---- LIB-008 ----

    [Fact]
    public void LIB_008_the_default_local_folder_is_under_local_app_data_and_every_path_is_inside_it()
    {
        var paths = LocalDataPaths.Default();
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.Equal(Path.Combine(localAppData, "ChurchSlides"), paths.Root);
        foreach (var path in new[]
        {
            paths.SettingsFile, paths.ImageCacheFolder, paths.BibleCacheFolder, paths.WaveformCacheFolder,
            paths.DraftsFolder, paths.LogFile, paths.LastSessionFile,
        })
            Assert.StartsWith(paths.Root + Path.DirectorySeparatorChar, path);
    }

    [Fact]
    public void LIB_008_settings_round_trip_and_keep_the_library_path_with_spaces_and_accents()
    {
        using var temp = new TempFolder();
        var store = new LocalSettingsStore(new LocalDataPaths(temp.Path));
        var settings = new LocalSettings { LibraryPath = @"G:\Mon Drive\Église\Library" };

        var saved = store.Save(settings);

        Assert.Equal(SaveOutcome.Saved, saved.Outcome);
        Assert.Equal(settings, store.Load());
        Assert.Equal(["settings.json"], temp.Files());
    }

    [Fact]
    public void LIB_008_a_missing_settings_file_gives_defaults_and_creates_nothing()
    {
        using var temp = new TempFolder();

        var loaded = new LocalSettingsStore(new LocalDataPaths(temp.Path)).Load();

        Assert.Null(loaded.LibraryPath);
        Assert.False(Directory.Exists(temp.Path));
    }

    [Theory]
    [InlineData("this is { not json")]
    [InlineData("")]
    [InlineData("[1, 2, 3]")]
    public void LIB_008_a_damaged_settings_file_gives_defaults_and_does_not_throw(string content)
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(temp.Combine("settings.json"), content);
        var store = new LocalSettingsStore(new LocalDataPaths(temp.Path));

        Assert.Null(store.Load().LibraryPath);
        Assert.Equal(SaveOutcome.Saved, store.Save(new LocalSettings { LibraryPath = "D:\\Lib" }).Outcome); // and can be repaired
        Assert.Equal("D:\\Lib", store.Load().LibraryPath);
    }

    // ---- LIVE-001 / LIVE-002: the chosen Output display (C2.2 decision 6) ----

    [Fact]
    public void LIVE_001_the_output_display_round_trips_beside_the_library_path()
    {
        using var temp = new TempFolder();
        var store = new LocalSettingsStore(new LocalDataPaths(temp.Path));
        var settings = new LocalSettings { LibraryPath = @"D:\Lib", OutputDisplay = @"\\.\DISPLAY2" };

        store.Save(settings);

        Assert.Equal(settings, store.Load());
        Assert.Contains("\"outputDisplay\"", File.ReadAllText(temp.Combine("settings.json")));
    }

    [Fact]
    public void LIVE_002_a_settings_file_from_before_the_output_display_loads_with_it_unset()
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(temp.Combine("settings.json"), """{ "schemaVersion": 1, "libraryPath": "D:\\Lib" }""");

        var loaded = new LocalSettingsStore(new LocalDataPaths(temp.Path)).Load();

        Assert.Equal(@"D:\Lib", loaded.LibraryPath);
        Assert.Null(loaded.OutputDisplay);
    }

    // ---- SVC-002: the Bible last chosen on this computer (C7.2 decision 14) ----

    [Fact]
    public void SVC_002_the_last_chosen_Bible_round_trips_and_is_optional()
    {
        using var temp = new TempFolder();
        var store = new LocalSettingsStore(new LocalDataPaths(temp.Path));
        var settings = new LocalSettings { LibraryPath = @"D:\Lib", LastBibleId = "0f8fad5b-d9cb-469f-a165-70867728950e" };

        store.Save(settings);

        Assert.Equal(settings, store.Load());
        Assert.Contains("\"schemaVersion\": 1", File.ReadAllText(temp.Combine("settings.json")));
        store.Save(settings with { LastBibleId = null });
        Assert.DoesNotContain("lastBibleId", File.ReadAllText(temp.Combine("settings.json")));
    }

    // ---- LIB-008: the Show Editor's Slide pane, open or closed on this computer (C11.3 decision 9) ----

    [Fact]
    public void LIB_008_the_slide_pane_state_round_trips_and_an_old_file_loads_it_open()
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(temp.Combine("settings.json"), """{ "schemaVersion": 1, "libraryPath": "D:\\Lib" }""");
        var store = new LocalSettingsStore(new LocalDataPaths(temp.Path));

        Assert.True(store.Load().SlidePaneOpen);
        store.Save(store.Load() with { SlidePaneOpen = false });
        Assert.False(store.Load().SlidePaneOpen);
        Assert.Contains("\"slidePaneOpen\": false", File.ReadAllText(temp.Combine("settings.json")));
        store.Save(store.Load() with { SlidePaneOpen = true });
        Assert.True(store.Load().SlidePaneOpen);
        Assert.DoesNotContain("slidePaneOpen", File.ReadAllText(temp.Combine("settings.json"))); // the default isn't written
    }

    // ---- REM-002 / REM-003: the phone remote (C8.1 decision 7) ----

    [Fact]
    public void REM_002_remote_settings_round_trip_and_old_file_loads_off()
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(temp.Combine("settings.json"), """{ "schemaVersion": 1, "libraryPath": "D:\\Lib" }""");
        var store = new LocalSettingsStore(new LocalDataPaths(temp.Path));

        var old = store.Load();
        Assert.False(old.RemoteEnabled);
        Assert.Equal(8088, old.RemotePort);
        Assert.Null(old.RemoteToken);
        Assert.False(old.RemoteNoteShown);

        var settings = old with { RemoteEnabled = true, RemotePort = 9000, RemoteToken = "abc_-123", RemoteNoteShown = true };
        store.Save(settings);

        Assert.Equal(settings, store.Load());
        Assert.Contains("\"schemaVersion\": 1", File.ReadAllText(temp.Combine("settings.json")));
    }

    [Fact]
    public void REM_012_app_password_round_trips_and_an_old_file_has_none()
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(temp.Combine("settings.json"), """{ "schemaVersion": 1, "remoteEnabled": true, "remoteToken": "abc" }""");
        var store = new LocalSettingsStore(new LocalDataPaths(temp.Path));

        var old = store.Load();
        Assert.Null(old.RemoteAppPassword);

        var settings = old with { RemoteAppPassword = " más allá: ✝ " };
        store.Save(settings);

        Assert.Equal(settings, store.Load());
        Assert.Contains("\"schemaVersion\": 1", File.ReadAllText(temp.Combine("settings.json")));
    }

    // ---- PRJ-001: the projectors (C11.5 decision 8) ----

    [Fact]
    public void PRJ_001_the_projectors_round_trip_and_an_old_file_has_none()
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(temp.Combine("settings.json"), """{ "schemaVersion": 1, "libraryPath": "D:\\Lib" }""");
        var store = new LocalSettingsStore(new LocalDataPaths(temp.Path));

        var old = store.Load();
        Assert.Equal(new ProjectorSettings("Front"), old.Projector1);
        Assert.Equal(new ProjectorSettings("Rear"), old.Projector2);
        store.Save(old);
        Assert.DoesNotContain("projector", File.ReadAllText(temp.Combine("settings.json"))); // the defaults aren't written

        var settings = old with { Projector1 = new("Église", "COM7"), Projector2 = new("Balcony") };
        store.Save(settings);

        Assert.Equal(settings, store.Load());
        Assert.Contains("\"schemaVersion\": 1", File.ReadAllText(temp.Combine("settings.json")));
    }

    [Fact]
    public void PRJ_001_a_projector_with_no_name_in_the_file_gets_its_first_one()
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(temp.Combine("settings.json"), """{ "schemaVersion": 1, "projector2": { "name": " ", "port": "COM7" } }""");

        Assert.Equal(new ProjectorSettings("Rear", "COM7"), new LocalSettingsStore(new LocalDataPaths(temp.Path)).Load().Projector2);
    }

    // ---- SAFE-001 / SAFE-002 ----

    [Fact]
    public void SAFE_002_saving_a_draft_leaves_the_library_byte_identical()
    {
        using var library = new TempFolder();
        using var local = new TempFolder();
        var lib = new FolderLibrary(library.Path);
        var show = Samples.Show();
        lib.Shows.Save(show, null);
        lib.Categories.Save(Samples.Categories(), null);
        var before = Fingerprint(library);
        var drafts = new FileDraftStore(new LocalDataPaths(local.Path));

        var result = drafts.Save(DraftKind.Show, show.Id.Value, VersionedFile.Serialize(show with { Title = "Half edited" }), lib.Shows.Load(show.Id)!.Stamp);

        Assert.Equal(SaveOutcome.Saved, result.Outcome);
        Assert.Equal(before, Fingerprint(library));
        Assert.Equal([$"drafts/show/{show.Id}.json"], local.Files());
        Assert.DoesNotContain(local.Path, library.Path); // sanity: two separate roots
    }

    [Fact]
    public void SAFE_002_a_draft_round_trips_lists_and_discards()
    {
        using var local = new TempFolder();
        var drafts = new FileDraftStore(new LocalDataPaths(local.Path));
        var showId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        var text = VersionedFile.Serialize(Samples.Show() with { Title = "Señor — draft" });
        var stamp = new FileStamp(new DateTime(2026, 11, 23, 8, 0, 0, DateTimeKind.Utc), "ABC123");

        drafts.Save(DraftKind.Show, showId, text, stamp);
        drafts.Save(DraftKind.Service, serviceId, "service text", null);

        var loaded = drafts.Load(DraftKind.Show, showId)!;
        Assert.Equal(text, loaded.Text);
        Assert.Equal(stamp, loaded.BaseStamp);
        Assert.Equal(DraftKind.Show, loaded.Kind);
        Assert.Equal(showId, loaded.Id);
        Assert.True((DateTime.UtcNow - loaded.SavedUtc).Duration() < TimeSpan.FromMinutes(5));
        Assert.Null(drafts.Load(DraftKind.Service, showId)); // same Id, other kind

        var listing = drafts.List();
        Assert.Empty(listing.Problems);
        Assert.Equal(2, listing.Drafts.Count);
        Assert.Null(listing.Drafts.Single(d => d.Kind == DraftKind.Service).BaseStamp);

        Assert.Equal(SaveOutcome.Deleted, drafts.Discard(DraftKind.Show, showId).Outcome);
        Assert.Null(drafts.Load(DraftKind.Show, showId));
        Assert.Single(drafts.List().Drafts);
        Assert.True(drafts.Discard(DraftKind.Show, showId).Succeeded); // already gone
    }

    [Fact]
    public void SAFE_002_saving_a_draft_again_replaces_the_first()
    {
        using var local = new TempFolder();
        var drafts = new FileDraftStore(new LocalDataPaths(local.Path));
        var id = Guid.NewGuid();

        drafts.Save(DraftKind.Template, id, "first", null);
        drafts.Save(DraftKind.Template, id, "second", null);

        Assert.Equal("second", drafts.Load(DraftKind.Template, id)!.Text);
        Assert.Single(drafts.List().Drafts);
        Assert.DoesNotContain(local.Files(), f => f.EndsWith(".saving"));
    }

    [Fact]
    public void SAFE_002_a_damaged_draft_is_reported_not_thrown_and_other_drafts_still_list()
    {
        using var local = new TempFolder();
        var drafts = new FileDraftStore(new LocalDataPaths(local.Path));
        var good = Guid.NewGuid();
        var bad = Guid.NewGuid();
        drafts.Save(DraftKind.Show, good, "fine", null);
        drafts.Save(DraftKind.Show, bad, "will be damaged", null);
        File.WriteAllText(local.Combine("drafts", "show", $"{bad}.json"), "{ nope");
        File.WriteAllText(local.Combine("drafts", "show", "not-an-id.json"), "{}");
        File.WriteAllText(local.Combine("drafts", "show", $"{Guid.NewGuid()}.json.saving"), "half"); // crash leftover

        var listing = drafts.List();

        Assert.Equal(good, Assert.Single(listing.Drafts).Id);
        Assert.Equal(2, listing.Problems.Count);
        Assert.Contains(listing.Problems, p => p.Contains(bad.ToString()));
        Assert.Contains(listing.Problems, p => p.Contains("not-an-id.json"));
        Assert.Null(drafts.Load(DraftKind.Show, bad));
    }

    [Fact]
    public void SAFE_002_listing_with_no_drafts_folder_is_empty()
    {
        using var local = new TempFolder();

        var listing = new FileDraftStore(new LocalDataPaths(local.Path)).List();

        Assert.Empty(listing.Drafts);
        Assert.Empty(listing.Problems);
        Assert.False(Directory.Exists(local.Path));
    }

    [Fact]
    public void SAFE_001_a_draft_remembers_its_base_so_a_caller_can_tell_the_library_file_moved_on()
    {
        using var library = new TempFolder();
        using var local = new TempFolder();
        var lib = new FolderLibrary(library.Path);
        var show = Samples.Show();
        var started = lib.Shows.Save(show, null).Stamp;
        var drafts = new FileDraftStore(new LocalDataPaths(local.Path));
        drafts.Save(DraftKind.Show, show.Id.Value, VersionedFile.Serialize(show with { Title = "My draft" }), started);

        var stillCurrent = drafts.Load(DraftKind.Show, show.Id.Value)!;
        Assert.True(lib.Shows.Load(show.Id)!.Stamp!.SameContentAs(stillCurrent.BaseStamp));

        lib.Shows.Save(show with { Title = "Edited on the other machine" }, started); // the Library file moves on

        var restored = drafts.Load(DraftKind.Show, show.Id.Value)!;
        Assert.False(lib.Shows.Load(show.Id)!.Stamp!.SameContentAs(restored.BaseStamp));
        Assert.Equal("My draft", VersionedFile.Deserialize<Show>(restored.Text).Value!.Title); // the text is a normal Library file body
    }
}
