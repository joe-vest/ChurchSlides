using ChurchSlides.Domain;
using System.Text.Json.Nodes;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Storage.Migration;

namespace ChurchSlides.Storage.Tests;

/// <summary>LIB-004 (versions and migration) and the save-time validation from the C1.3 plan, decision 6.</summary>
public class SchemaAndValidationTests
{
    private static string ShowPath(TempFolder temp, Show show) => temp.Combine("shows", $"{show.Id}.json");

    private static void MakeNewer(string path, Func<string, string>? alsoChange = null)
    {
        var text = File.ReadAllText(path);
        var current = $"\"schemaVersion\": {SchemaVersions.Show}";
        Assert.Contains(current, text);
        text = text.Replace(current, $"\"schemaVersion\": {SchemaVersions.Show + 1}");
        File.WriteAllText(path, alsoChange?.Invoke(text) ?? text);
    }

    // ---- LIB-004 ----

    [Fact]
    public void LIB_004_a_newer_file_loads_read_only_and_is_never_overwritten_or_deleted()
    {
        using var temp = new TempFolder();
        var lib = new FolderLibrary(temp.Path);
        var show = Samples.Show();
        lib.Shows.Save(show, null);
        MakeNewer(ShowPath(temp, show), t => t.Replace("\"title\"", "\"aFieldFromTheFuture\": 5,\n    \"title\""));
        var before = File.ReadAllBytes(ShowPath(temp, show));

        var loaded = lib.Shows.Load(show.Id)!;
        var save = lib.Shows.Save(show with { Title = "Changed" }, loaded.Stamp);
        var delete = lib.Shows.Delete(show.Id, loaded.Stamp);

        Assert.Equal(LoadStatus.ReadOnlyNewer, loaded.Result.Status);
        Assert.True(loaded.Result.IsReadOnly);
        Assert.Equal(show.Title, loaded.Result.Value!.Title);
        Assert.Equal(SaveOutcome.ReadOnlyNewer, save.Outcome);
        Assert.Equal(SaveOutcome.ReadOnlyNewer, delete.Outcome);
        Assert.Equal(before, File.ReadAllBytes(ShowPath(temp, show)));
    }

    [Fact]
    public void LIB_004_a_newer_file_blocks_a_save_even_when_the_caller_passes_no_stamp()
    {
        using var temp = new TempFolder();
        var lib = new FolderLibrary(temp.Path);
        var show = Samples.Show();
        lib.Shows.Save(show, null);
        MakeNewer(ShowPath(temp, show));

        Assert.Equal(SaveOutcome.ReadOnlyNewer, lib.Shows.Save(show, expected: null).Outcome);
    }

    [Fact]
    public void LIB_004_a_damaged_file_is_unreadable_names_the_file_and_does_not_stop_LoadAll()
    {
        using var temp = new TempFolder();
        var lib = new FolderLibrary(temp.Path);
        lib.Shows.Save(Samples.Show(1), null);
        lib.Shows.Save(Samples.Show(2, "Second"), null);
        var bad = temp.Combine("shows", $"{Guid.NewGuid()}.json");
        File.WriteAllText(bad, "this is { not json");

        var all = lib.Shows.LoadAll();

        Assert.Equal(3, all.Count);
        var damaged = Assert.Single(all, f => f.Result.Status == LoadStatus.Unreadable);
        Assert.Null(damaged.Result.Value);
        Assert.Contains(Path.GetFileName(bad), damaged.Result.Error);
        Assert.Equal(2, all.Count(f => f.Result.Status == LoadStatus.Ok));
    }

    [Fact]
    public void LIB_004_a_file_missing_a_required_field_is_unreadable_not_a_crash()
    {
        using var temp = new TempFolder();
        var lib = new FolderLibrary(temp.Path);
        var show = Samples.Show();
        lib.Shows.Save(show, null);
        File.WriteAllText(ShowPath(temp, show), "{ \"schemaVersion\": 1, \"data\": { \"id\": \"" + show.Id + "\" } }");

        var loaded = lib.Shows.Load(show.Id)!;

        Assert.Equal(LoadStatus.Unreadable, loaded.Result.Status);
        Assert.Equal(SaveOutcome.Saved, lib.Shows.Save(show, loaded.Stamp).Outcome); // a damaged file can be replaced by a deliberate save
    }

    [Fact]
    public void LIB_004_a_single_migration_step_can_add_a_newly_required_field()
    {
        var chain = new MigrationChain([
            new MigrationStep<Show>(1, data => data["newlyRequired"] = "default"),
        ]);
        var envelope = Envelope(1, new JsonObject { ["title"] = "Old song" });

        var outcome = chain.Migrate(envelope, typeof(Show), 1, 2);

        Assert.True(outcome.Ok);
        Assert.Equal(2, (int)envelope["schemaVersion"]!);
        Assert.Equal("default", (string)envelope["data"]!["newlyRequired"]!);
        Assert.Equal("Old song", (string)envelope["data"]!["title"]!);
    }

    [Fact]
    public void LIB_004_steps_run_in_order_from_the_files_version_only()
    {
        var log = new List<string>();
        var chain = new MigrationChain([
            new MigrationStep<Show>(1, _ => log.Add("show 1->2")),
            new MigrationStep<Show>(2, _ => log.Add("show 2->3")),
            new MigrationStep<Show>(3, _ => log.Add("show 3->4")),
            new MigrationStep<Service>(1, _ => log.Add("service 1->2")),
        ]);
        var envelope = Envelope(2, new JsonObject());

        var outcome = chain.Migrate(envelope, typeof(Show), 2, 4);

        Assert.True(outcome.Ok);
        Assert.Equal(["show 2->3", "show 3->4"], log);
        Assert.Equal(4, (int)envelope["schemaVersion"]!);
    }

    [Fact]
    public void LIB_004_a_gap_in_the_chain_fails_and_names_the_missing_step()
    {
        var chain = new MigrationChain([new MigrationStep<Show>(1, _ => { }), new MigrationStep<Show>(3, _ => { })]);
        var envelope = Envelope(1, new JsonObject());

        var outcome = chain.Migrate(envelope, typeof(Show), 1, 4);

        Assert.False(outcome.Ok);
        Assert.Contains("version 2 to 3", outcome.Error);
    }

    [Fact]
    public void LIB_004_two_steps_for_the_same_version_are_rejected()
    {
        Assert.Throws<ArgumentException>(() =>
            new MigrationChain([new MigrationStep<Show>(1, _ => { }), new MigrationStep<Show>(1, _ => { })]));
    }

    [Fact]
    public void LIB_004_a_file_without_a_data_section_cannot_be_migrated()
    {
        var outcome = new MigrationChain().Migrate(new JsonObject { ["schemaVersion"] = 1 }, typeof(Show), 1, 2);
        Assert.False(outcome.Ok);
    }

    private static JsonObject Envelope(int version, JsonObject data) => new() { ["schemaVersion"] = version, ["data"] = data };

    // ---- Validation (plan decision 6) ----

    public static TheoryData<string, Func<FolderLibrary, SaveResult>, string> InvalidSaves() => new()
    {
        { "empty Show Id", l => l.Shows.Save(Samples.Show() with { Id = default }, null), "Show: the Id is empty" },
        { "blank Show title", l => l.Shows.Save(Samples.Show(title: "  "), null), "title is empty" },
        {
            "empty Slide Id",
            l => l.Shows.Save(Samples.Show() with { Slides = [Samples.Show().Slides[0] with { Id = default }] }, null),
            "slide 1 has an empty Id"
        },
        {
            "empty Text Box Id deep inside",
            l =>
            {
                var slide = Samples.Show().Slides[0];
                return l.Shows.Save(Samples.Show() with { Slides = [slide with { TextBoxes = [slide.TextBoxes[0] with { Id = default }] }] }, null);
            },
            "slide 1, text box 1 has an empty Id"
        },
        { "empty Service Id", l => l.Services.Save(Samples.Service() with { Id = default }, null), "Service: the Id is empty" },
        { "blank Service name", l => l.Services.Save(Samples.Service(name: ""), null), "Service: the name is empty" },
        {
            "empty Service Item Id",
            l => l.Services.Save(Samples.Service() with { Items = [Samples.Service().Items[0] with { Id = default }] }, null),
            "Show 1: the Id is empty"
        },
        {
            "empty Id inside a local Show copy",
            l =>
            {
                var copy = (ShowCopyItem)Samples.Service().Items[1];
                var broken = copy with { LocalShow = copy.LocalShow with { Id = default } };
                return l.Services.Save(Samples.Service() with { Items = [broken] }, null);
            },
            "Show 1 (local Show): the Id is empty"
        },
        { "empty Template Id", l => l.Templates.Save(Samples.Template() with { Id = default }, null), "Template: the Id is empty" },
        { "blank Template name", l => l.Templates.Save(Samples.Template(name: " "), null), "Template: the name is empty" },
        { "blank Service Template name", l => l.ServiceTemplates.Save(Samples.ServiceTemplate(name: ""), null), "Service Template: the name is empty" },
        {
            "empty Service Template item Id",
            l => l.ServiceTemplates.Save(Samples.ServiceTemplate() with { Items = [Samples.ServiceTemplate().Items[0] with { Id = default }] }, null),
            "Placeholder 1: the Id is empty"
        },
        {
            "blank Category name",
            l => l.Categories.Save(new CategoryList { Categories = [new Category { Id = Samples.I<Category>(1), Name = "" }] }, null),
            "Category 1: the name is empty"
        },
        {
            "empty Category Id",
            l => l.Categories.Save(new CategoryList { Categories = [new Category { Name = "Hymns" }] }, null),
            "Category 1: the Id is empty"
        },
    };

    [Theory]
    [MemberData(nameof(InvalidSaves))]
    public void Decision_6_invalid_objects_are_refused_and_nothing_is_written(
        string name, Func<FolderLibrary, SaveResult> save, string expectedProblem)
    {
        using var temp = new TempFolder();
        var lib = new FolderLibrary(temp.Path);

        var result = save(lib);

        Assert.Equal(SaveOutcome.Invalid, result.Outcome);
        Assert.Contains(result.Problems!, p => p.Contains(expectedProblem));
        Assert.False(result.Succeeded);
        Assert.Empty(temp.Files());
        Assert.False(Directory.Exists(temp.Path), $"'{name}' must not even create folders");
    }

    [Fact]
    public void Decision_6_every_problem_is_listed_not_just_the_first()
    {
        var show = Samples.Show(title: "") with { Id = default };

        var problems = SaveValidation.Validate(show);

        Assert.Equal(2, problems.Count);
    }

    [Fact]
    public void Decision_6_a_valid_Service_with_a_local_copy_passes()
    {
        Assert.Empty(SaveValidation.Validate(Samples.Service()));
        Assert.Empty(SaveValidation.Validate(Samples.Show()));
        Assert.Empty(SaveValidation.Validate(Samples.Template()));
        Assert.Empty(SaveValidation.Validate(Samples.ServiceTemplate()));
        Assert.Empty(SaveValidation.Validate(Samples.Categories()));
    }

    [Fact]
    public void LIB_004_the_current_schema_versions()
    {
        // When this fails, a kind has been bumped again: add its migration step and an end-to-end load test.
        Assert.Equal(2, SchemaVersions.Current<Show>());
        Assert.Equal(5, SchemaVersions.Current<Service>());
        Assert.Equal(1, SchemaVersions.Current<Template>());
        Assert.Equal(5, SchemaVersions.Current<ServiceTemplate>());
        Assert.Equal(1, SchemaVersions.Current<CategoryList>());
        Assert.Equal(3, SchemaVersions.Current<LibrarySettings>());
        Assert.Equal(2, SchemaVersions.Current<ServiceState>());
    }

    // ---- LIB-004, TMR-001: the v1 -> v2 steps (C5.1c decision 2) ----

    private const string TimersV1 = """
        [
          { "name": "Countdown", "type": "CountdownDuration", "duration": "00:05:00", "endBehavior": "HoldAtZero", "warningThresholdSeconds": 60, "autoStartOnDisplay": true },
          { "name": "Sermon", "type": "CountdownDuration", "duration": "00:30:00", "endBehavior": "HoldAtZero", "warningThresholdSeconds": 0, "autoStartOnDisplay": true }
        ]
        """;

    /// <summary>A file as the C5.1b app wrote it: version 1, with a "timers" list (and the version 2 Scripture shape).</summary>
    private static void WriteVersion1(string path, string current, bool withTimers = true)
    {
        var envelope = JsonNode.Parse(current)!.AsObject();
        envelope["schemaVersion"] = 1;
        ToVersion2Scripture(envelope);
        if (withTimers) envelope["data"]!["timers"] = JsonNode.Parse(TimersV1);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, envelope.ToJsonString());
    }

    [Fact]
    public void LIB_004_TMR_001_a_version_1_service_opens_without_its_timers_and_reports_their_names()
    {
        using var temp = new TempFolder();
        var service = Samples.Service();
        var path = temp.Combine("services", $"{service.Id}.json");
        WriteVersion1(path, VersionedFile.Serialize(service));
        var dropped = new List<string>();

        var loaded = new FolderLibrary(temp.Path, migrations: LibraryMigrations.Create(dropped.Add)).Services.Load(service.Id)!;

        Assert.Equal(LoadStatus.Ok, loaded.Result.Status);
        Assert.Equal(1, loaded.Result.FileVersion);
        Assert.Equal(service.Name, loaded.Result.Value!.Name);
        Assert.Equal(["Countdown", "Sermon"], dropped);
    }

    [Fact]
    public void LIB_004_TMR_001_a_migrated_service_saves_as_the_current_version_without_timers()
    {
        using var temp = new TempFolder();
        var service = Samples.Service();
        var path = temp.Combine("services", $"{service.Id}.json");
        WriteVersion1(path, VersionedFile.Serialize(service));
        var lib = new FolderLibrary(temp.Path);
        var loaded = lib.Services.Load(service.Id)!;

        Assert.True(lib.Services.Save(loaded.Result.Value! with { Name = "Renamed" }, loaded.Stamp).Succeeded);

        var text = File.ReadAllText(path);
        Assert.Contains("\"schemaVersion\": 5", text);
        Assert.DoesNotContain("timers", text);
    }

    [Fact]
    public void LIB_004_TMR_001_a_version_1_service_template_opens_without_its_timers_and_reports_their_names()
    {
        using var temp = new TempFolder();
        var template = Samples.ServiceTemplate();
        WriteVersion1(temp.Combine("service-templates", $"{template.Id}.json"), VersionedFile.Serialize(template));
        var dropped = new List<string>();

        var loaded = new FolderLibrary(temp.Path, migrations: LibraryMigrations.Create(dropped.Add)).ServiceTemplates.Load(template.Id)!;

        Assert.Equal(template.Name, loaded.Result.Value!.Name);
        Assert.Equal(["Countdown", "Sermon"], dropped);
    }

    [Fact]
    public void LIB_004_a_version_1_service_without_timers_reports_nothing()
    {
        using var temp = new TempFolder();
        var service = Samples.Service();
        WriteVersion1(temp.Combine("services", $"{service.Id}.json"), VersionedFile.Serialize(service), withTimers: false);
        var dropped = new List<string>();

        var loaded = new FolderLibrary(temp.Path, migrations: LibraryMigrations.Create(dropped.Add)).Services.Load(service.Id)!;

        Assert.NotNull(loaded.Result.Value);
        Assert.Empty(dropped);
    }

    // ---- SCR-007, SCR-021, SCR-012: the v2 -> v3 steps (C7.2 decision 1) ----

    /// <summary>Turns the current Scripture shape back into version 2's: verses-per-slide, no label, no SlidesEdited.</summary>
    private static void ToVersion2Scripture(JsonObject envelope)
    {
        var items = envelope["data"]!["items"]?.AsArray() ?? [];
        foreach (var item in items.OfType<JsonObject>().Where(i => (string?)i["$type"] == "scripture"))
        {
            var spec = item["scripture"]!.AsObject();
            spec.Remove("label");
            spec["versesPerSlide"] = 2;
            item.Remove("slidesEdited");
        }
    }

    private static void WriteVersion2(string path, string current)
    {
        var envelope = JsonNode.Parse(current)!.AsObject();
        envelope["schemaVersion"] = 2;
        ToVersion2Scripture(envelope);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, envelope.ToJsonString());
    }

    private static ScriptureItem LabelledScripture(int id, string reference) => new()
    {
        Id = new Id<ServiceItem>(new Guid(id, 0, 0, new byte[8])),
        Scripture = new ScriptureSpec { Label = "Sermon text", BibleId = "esv", Reference = reference, ShowVerseNumbers = false },
        SlidesEdited = true,
    };

    [Fact]
    public void SCR_007_SCR_021_a_version_2_service_gets_an_empty_label_and_drops_verses_per_slide()
    {
        using var temp = new TempFolder();
        var service = Samples.Service() with { Items = [LabelledScripture(1, "Rom 8:28-39")] };
        var path = temp.Combine("services", $"{service.Id}.json");
        WriteVersion2(path, VersionedFile.Serialize(service));
        var lib = new FolderLibrary(temp.Path);

        var loaded = lib.Services.Load(service.Id)!;

        Assert.Equal(LoadStatus.Ok, loaded.Result.Status);
        Assert.Equal(2, loaded.Result.FileVersion);
        var item = Assert.IsType<ScriptureItem>(Assert.Single(loaded.Result.Value!.Items));
        Assert.Equal("", item.Scripture.Label);
        Assert.Equal("Rom 8:28-39", item.Scripture.Reference);
        Assert.False(item.Scripture.ShowVerseNumbers);
        Assert.False(item.SlidesEdited);

        Assert.True(lib.Services.Save(loaded.Result.Value, loaded.Stamp).Succeeded);
        var text = File.ReadAllText(path);
        Assert.Contains("\"schemaVersion\": 5", text);
        Assert.DoesNotContain("versesPerSlide", text);
    }

    [Fact]
    public void SCR_007_SCR_021_a_version_2_service_template_gets_an_empty_label_and_drops_verses_per_slide()
    {
        using var temp = new TempFolder();
        var template = Samples.ServiceTemplate() with { Items = [LabelledScripture(2, "")] };
        WriteVersion2(temp.Combine("service-templates", $"{template.Id}.json"), VersionedFile.Serialize(template));

        var loaded = new FolderLibrary(temp.Path).ServiceTemplates.Load(template.Id)!;

        Assert.Equal(LoadStatus.Ok, loaded.Result.Status);
        var item = Assert.IsType<ScriptureItem>(Assert.Single(loaded.Result.Value!.Items));
        Assert.Equal("", item.Scripture.Label);
        Assert.Equal("esv", item.Scripture.BibleId);
    }

    [Fact]
    public void SCR_007_SCR_012_the_version_3_scripture_shape_round_trips()
    {
        var service = Samples.Service() with { Items = [LabelledScripture(3, "John 3:16")] };

        var back = VersionedFile.Deserialize<Service>(VersionedFile.Serialize(service));

        Assert.Equal(LoadStatus.Ok, back.Status);
        var item = Assert.IsType<ScriptureItem>(Assert.Single(back.Value!.Items));
        Assert.Equal("Sermon text", item.Scripture.Label);
        Assert.True(item.SlidesEdited);
    }

    // ---- LIB-004, SVC-026, LIB-013: the C10.1 steps (decision 4) ----

    private static void WriteVersion(string path, string current, int version, Action<JsonObject>? change = null)
    {
        var envelope = JsonNode.Parse(current)!.AsObject();
        envelope["schemaVersion"] = version;
        change?.Invoke(envelope["data"]!.AsObject());
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, envelope.ToJsonString());
    }

    private static ShowReferenceItem TitledReference(int id) => new()
    {
        Id = new Id<ServiceItem>(new Guid(id, 0, 0, new byte[8])),
        ShowId = new Id<Show>(new Guid(id + 100, 0, 0, new byte[8])),
        ShowTitle = "Amazing Grace",
    };

    private static void DropTitles(JsonObject data)
    {
        foreach (var item in data["items"]!.AsArray().OfType<JsonObject>()) item.Remove("showTitle");
    }

    [Fact]
    public void LIB_004_a_version_3_Service_loads_with_no_titles()
    {
        using var temp = new TempFolder();
        var service = Samples.Service() with { Items = [TitledReference(1)] };
        var path = temp.Combine("services", $"{service.Id}.json");
        WriteVersion(path, VersionedFile.Serialize(service), 3, DropTitles);
        var lib = new FolderLibrary(temp.Path);

        var loaded = lib.Services.Load(service.Id)!;

        Assert.Equal((LoadStatus.Ok, 3), (loaded.Result.Status, loaded.Result.FileVersion));
        var item = Assert.IsType<ShowReferenceItem>(Assert.Single(loaded.Result.Value!.Items));
        Assert.Null(item.ShowTitle);
        Assert.True(lib.Services.Save(loaded.Result.Value, loaded.Stamp).Succeeded);
        Assert.Contains("\"schemaVersion\": 5", File.ReadAllText(path));
    }

    [Fact]
    public void LIB_004_a_version_3_Service_Template_loads_with_no_titles()
    {
        using var temp = new TempFolder();
        var template = Samples.ServiceTemplate() with { Items = [TitledReference(2)] };
        WriteVersion(temp.Combine("service-templates", $"{template.Id}.json"), VersionedFile.Serialize(template), 3, DropTitles);

        var loaded = new FolderLibrary(temp.Path).ServiceTemplates.Load(template.Id)!;

        Assert.Equal(LoadStatus.Ok, loaded.Result.Status);
        Assert.Null(Assert.IsType<ShowReferenceItem>(Assert.Single(loaded.Result.Value!.Items)).ShowTitle);
    }

    [Fact]
    public void LIB_004_a_version_4_Service_keeps_its_titles()
    {
        var service = Samples.Service() with { Items = [TitledReference(3)] };

        var back = VersionedFile.Deserialize<Service>(VersionedFile.Serialize(service));

        Assert.Equal("Amazing Grace", Assert.IsType<ShowReferenceItem>(Assert.Single(back.Value!.Items)).ShowTitle);
    }

    [Fact]
    public void LIB_013_a_version_1_state_file_loads_without_LogPromptDeclined()
    {
        using var temp = new TempFolder();
        var serviceId = Samples.Service().Id;
        var state = ServiceState.Defaults(serviceId) with
        {
            Mode = ServiceMode.Live,
            Dismissals = [new CheckDismissal { Rule = "VariableEmpty", Target = "preacher" }],
        };
        var path = temp.Combine("service-state", $"{serviceId}.json");
        WriteVersion(path, VersionedFile.Serialize(state), 1, data => data["logPromptDeclined"] = true);
        var lib = new FolderLibrary(temp.Path);

        var loaded = lib.ServiceStates.Load(serviceId);

        Assert.Equal(LoadStatus.Ok, loaded.Status);
        Assert.Equal(state.Mode, loaded.State.Mode);
        Assert.Equal(state.Dismissals.ToArray(), loaded.State.Dismissals.ToArray());
        Assert.True(lib.ServiceStates.Save(loaded.State).Succeeded);
        var text = File.ReadAllText(path);
        Assert.Contains("\"schemaVersion\": 2", text);
        Assert.DoesNotContain("logPromptDeclined", text);
    }

    // ---- LIB-004, SHOW-009, AUD-023: the C10.2 steps (decision 1) ----

    private static Show ColoredShow(int n, string title) => Samples.Show(n, title) with
    {
        Slides = [Samples.Show(n, title).Slides[0] with { LabelColor = "pink" }],
        Audio = new AudioTrack { MediaPath = LibraryRelativePath.Create("media/audio/a.mp3"), Volume = 0.5 },
    };

    private static void DropColorsAndVolume(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject o:
                o.Remove("labelColor");
                o.Remove("volume");
                foreach (var (_, child) in o.ToList()) DropColorsAndVolume(child);
                break;
            case JsonArray a:
                foreach (var child in a) DropColorsAndVolume(child);
                break;
        }
    }

    [Fact]
    public void LIB_004_a_version_1_Show_loads_with_automatic_colors_and_full_volume()
    {
        using var temp = new TempFolder();
        var show = ColoredShow(1, "Amazing Grace");
        var path = ShowPath(temp, show);
        WriteVersion(path, VersionedFile.Serialize(show), 1, DropColorsAndVolume);
        var lib = new FolderLibrary(temp.Path);

        var loaded = lib.Shows.Load(show.Id)!;

        Assert.Equal((LoadStatus.Ok, 1), (loaded.Result.Status, loaded.Result.FileVersion));
        Assert.Null(Assert.Single(loaded.Result.Value!.Slides).LabelColor);
        Assert.Equal(1, loaded.Result.Value.Audio!.Volume);
        Assert.True(lib.Shows.Save(loaded.Result.Value, loaded.Stamp).Succeeded);
        var text = File.ReadAllText(path);
        Assert.Contains("\"schemaVersion\": 2", text);
        Assert.DoesNotContain("labelColor", text);
        Assert.DoesNotContain("volume", text);
    }

    [Fact]
    public void LIB_004_a_version_4_Service_with_a_Show_Copy_loads()
    {
        using var temp = new TempFolder();
        var service = Samples.Service() with
        {
            Items = [new ShowCopyItem { Id = Samples.I<ServiceItem>(1), LocalShow = ColoredShow(9, "Local copy"), OriginShowId = Samples.I<Show>(1) }],
        };
        var path = temp.Combine("services", $"{service.Id}.json");
        WriteVersion(path, VersionedFile.Serialize(service), 4, DropColorsAndVolume);
        var lib = new FolderLibrary(temp.Path);

        var loaded = lib.Services.Load(service.Id)!;

        Assert.Equal((LoadStatus.Ok, 4), (loaded.Result.Status, loaded.Result.FileVersion));
        var copy = Assert.IsType<ShowCopyItem>(Assert.Single(loaded.Result.Value!.Items));
        Assert.Null(Assert.Single(copy.LocalShow.Slides).LabelColor);
        Assert.Equal(1, copy.LocalShow.Audio!.Volume);
        Assert.True(lib.Services.Save(loaded.Result.Value, loaded.Stamp).Succeeded);
        Assert.Contains("\"schemaVersion\": 5", File.ReadAllText(path));
    }

    [Fact]
    public void LIB_004_a_version_4_Service_Template_loads()
    {
        using var temp = new TempFolder();
        var template = Samples.ServiceTemplate() with
        {
            Items = [new ShowCopyItem { Id = Samples.I<ServiceItem>(1), LocalShow = ColoredShow(9, "Local copy"), OriginShowId = Samples.I<Show>(1) }],
        };
        WriteVersion(temp.Combine("service-templates", $"{template.Id}.json"), VersionedFile.Serialize(template), 4, DropColorsAndVolume);

        var loaded = new FolderLibrary(temp.Path).ServiceTemplates.Load(template.Id)!;

        Assert.Equal((LoadStatus.Ok, 4), (loaded.Result.Status, loaded.Result.FileVersion));
        Assert.IsType<ShowCopyItem>(Assert.Single(loaded.Result.Value!.Items));
    }

    [Fact]
    public void LIB_004_a_version_5_Service_keeps_its_copies_colors_and_volume()
    {
        var service = Samples.Service() with
        {
            Items = [new ShowCopyItem { Id = Samples.I<ServiceItem>(1), LocalShow = ColoredShow(9, "Local copy"), OriginShowId = Samples.I<Show>(1) }],
        };

        var copy = Assert.IsType<ShowCopyItem>(Assert.Single(VersionedFile.Deserialize<Service>(VersionedFile.Serialize(service)).Value!.Items));

        Assert.Equal("pink", Assert.Single(copy.LocalShow.Slides).LabelColor);
        Assert.Equal(0.5, copy.LocalShow.Audio!.Volume);
    }

    [Fact]
    public void LIB_004_a_version_1_library_json_opens_unchanged()
    {
        using var temp = new TempFolder();
        var settings = new LibrarySettings { CcliLicenseNumber = "42", Variables = [new VariableDefinition { Name = "preacher" }] };
        WriteVersion1(temp.Combine("library.json"), VersionedFile.Serialize(settings), withTimers: false);

        var loaded = new FolderLibrary(temp.Path).Settings.Load();

        Assert.Equal(1, loaded.Result.FileVersion);
        Assert.Equal("42", loaded.Result.Value!.CcliLicenseNumber);
        Assert.Equal("preacher", Assert.Single(loaded.Result.Value.Variables).Name);
        Assert.Empty(loaded.Result.Value.Timers);
    }

    [Fact]
    public void LIB_004_CCLI_022_a_library_json_with_the_old_ccli_reporting_dates_loads_at_version_3()
    {
        // 1.1.0 had two never-set fields for a CCLI reporting period; C11.2 decision 16 removed them without a step.
        using var temp = new TempFolder();
        var envelope = JsonNode.Parse(VersionedFile.Serialize(new LibrarySettings { CcliLicenseNumber = "42" }))!.AsObject();
        Assert.Equal(3, envelope["schemaVersion"]!.GetValue<int>());
        envelope["data"]!["ccliReportingPeriodStart"] = "2026-01-01";
        envelope["data"]!["ccliReportingPeriodEnd"] = "2026-12-31";
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(temp.Combine("library.json"), envelope.ToJsonString());
        var lib = new FolderLibrary(temp.Path);

        var loaded = lib.Settings.Load();
        Assert.Equal(LoadStatus.Ok, loaded.Result.Status);
        Assert.Equal(3, loaded.Result.FileVersion);
        Assert.Equal("42", loaded.Result.Value!.CcliLicenseNumber);

        // Saved again, the two names are gone and the version stays.
        Assert.True(lib.Settings.Save(loaded.Result.Value with { CcliLicenseNumber = "43" }, loaded.Stamp).Succeeded);
        var saved = File.ReadAllText(temp.Combine("library.json"));
        Assert.Contains("\"schemaVersion\": 3", saved);
        Assert.DoesNotContain("ccliReportingPeriod", saved);
    }

    [Fact]
    public void LIB_004_SLD_021d_a_schema_2_library_file_reads_with_no_standard_fonts()
    {
        using var temp = new TempFolder();
        var envelope = JsonNode.Parse(VersionedFile.Serialize(new LibrarySettings { CcliLicenseNumber = "42" }))!.AsObject();
        envelope["schemaVersion"] = 2;
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(temp.Combine("library.json"), envelope.ToJsonString());
        var lib = new FolderLibrary(temp.Path);

        var loaded = lib.Settings.Load();

        Assert.Equal(LoadStatus.Ok, loaded.Result.Status);
        Assert.Equal(2, loaded.Result.FileVersion);
        Assert.Equal("42", loaded.Result.Value!.CcliLicenseNumber);
        Assert.Empty(loaded.Result.Value.StandardFonts);

        // Saved again, it is a schema 3 file with the list.
        Assert.True(lib.Settings.Save(loaded.Result.Value with { StandardFonts = ["Georgia"] }, loaded.Stamp).Succeeded);
        Assert.Contains("\"schemaVersion\": 3", File.ReadAllText(temp.Combine("library.json")));
        Assert.Equal(["Georgia"], lib.Settings.Load().Result.Value!.StandardFonts.ToArray());
    }

    [Theory]
    [InlineData("Georgia", " ")]
    [InlineData("Georgia", "GEORGIA")]
    public void SLD_021d_validation_refuses_blank_and_duplicate_font_names(string first, string second) =>
        Assert.Single(SaveValidation.Validate(new LibrarySettings { StandardFonts = [first, second] }));

    [Fact]
    public void SLD_021d_a_good_standard_font_list_passes() =>
        Assert.Empty(SaveValidation.Validate(new LibrarySettings { StandardFonts = ["Georgia", "Segoe UI"] }));

    [Theory]
    [InlineData(50)]
    [InlineData(1500)]
    public void LIVE_030_a_crossfade_outside_100_to_1000_ms_is_refused(int ms) =>
        Assert.Single(SaveValidation.Validate(new LibrarySettings { CrossfadeMilliseconds = ms }));

    [Theory]
    [InlineData(100)]
    [InlineData(1000)]
    public void LIVE_030_a_crossfade_of_100_or_1000_ms_passes(int ms) =>
        Assert.Empty(SaveValidation.Validate(new LibrarySettings { CrossfadeMilliseconds = ms }));

    [Theory]
    [InlineData("sermon title")]
    [InlineData("")]
    public void VAR_009_a_library_variable_name_that_breaks_the_name_rule_is_refused(string name) =>
        Assert.Single(SaveValidation.Validate(new LibrarySettings { Variables = [new VariableDefinition { Name = name }] }));

    [Fact]
    public void VAR_009_library_variable_names_used_twice_ignoring_case_are_refused() =>
        Assert.Single(SaveValidation.Validate(new LibrarySettings
        {
            Variables = [new VariableDefinition { Name = "preacher" }, new VariableDefinition { Name = "Preacher" }],
        }));

    [Theory]
    [InlineData("Service Start", "Countdown")]
    [InlineData("Countdown", "COUNTDOWN")]
    public void TMR_001_library_timer_names_that_break_the_name_rule_or_repeat_are_refused(string first, string second) =>
        Assert.Single(SaveValidation.Validate(new LibrarySettings
        {
            Timers = [TimerListEditing.NewTimer(first), TimerListEditing.NewTimer(second)],
        }));

    [Fact]
    public void VAR_009_choices_on_a_long_text_variable_are_refused() =>
        Assert.Single(SaveValidation.Validate(new LibrarySettings
        {
            Variables = [new VariableDefinition { Name = "answer", Kind = VariableKind.LongText, Choices = ["a"] }],
        }));

    [Fact]
    public void VAR_009_a_good_library_variable_list_passes() =>
        Assert.Empty(SaveValidation.Validate(new LibrarySettings
        {
            Variables =
            [
                new VariableDefinition { Name = "preacher", Choices = ["Pastor Sam"] },
                new VariableDefinition { Name = "answer", Kind = VariableKind.LongText },
            ],
        }));

    // ---- TPL-001: Template Box rules for hand-edited files (C3.1 decision 7) ----

    private static TemplateBox Box(string name, double x = 0.1, double y = 0.1, double w = 0.5, double h = 0.5, bool copyright = false) =>
        new() { Name = name, Geometry = new RectRelative(x, y, w, h), IsCopyrightBox = copyright };

    [Fact]
    public void TPL_001_two_copyright_boxes_are_refused() =>
        Assert.Single(SaveValidation.Validate(Samples.Template() with
        {
            Boxes = [Box("body"), Box("a", copyright: true), Box("b", copyright: true)],
        }));

    [Fact]
    public void TPL_001_box_names_used_twice_ignoring_case_or_empty_are_refused() =>
        Assert.Equal(2, SaveValidation.Validate(Samples.Template() with { Boxes = [Box("body"), Box("BODY"), Box(" ")] }).Count);

    [Theory]
    [InlineData(-0.1, 0, 0.5, 0.5)]
    [InlineData(0.6, 0, 0.5, 0.5)]
    [InlineData(0, 0.7, 0.5, 0.5)]
    [InlineData(0, 0, 0, 0.5)]
    [InlineData(0, 0, 0.5, -0.1)]
    public void TPL_001_a_box_outside_the_canvas_or_without_size_is_refused(double x, double y, double w, double h) =>
        Assert.Single(SaveValidation.Validate(Samples.Template() with { Boxes = [Box("body", x, y, w, h)] }));

    [Fact]
    public void TPL_001_a_box_filling_the_canvas_passes() =>
        Assert.Empty(SaveValidation.Validate(Samples.Template() with { Boxes = [Box("body", 0, 0, 1, 1), Box("c", 0, 0.9, 1, 0.1, copyright: true)] }));
    // ---- SLD-030, SLD-033: Picture Box rules for hand-edited files (C3.1M) ----

    private static SlidePictureBox Picture(double x = 0.7, double y = 0.05, double w = 0.2, double h = 0.2, string? file = "media/images/logo.png") => new()
    {
        Geometry = new RectRelative(x, y, w, h),
        MediaPath = file is null ? default : LibraryRelativePath.Create(file),
    };

    private static Show ShowWithPicture(SlidePictureBox picture)
    {
        var show = Samples.Show();
        return show with { Slides = [show.Slides[0] with { PictureBoxes = [picture] }, .. show.Slides.Skip(1)] };
    }

    [Theory]
    [InlineData(-0.1, 0, 0.5, 0.5)]
    [InlineData(0.6, 0, 0.5, 0.5)]
    [InlineData(0, 0.7, 0.5, 0.5)]
    [InlineData(0, 0, 0, 0.5)]
    [InlineData(0, 0, 0.5, -0.1)]
    public void SLD_030_a_picture_outside_the_canvas_or_without_size_is_refused(double x, double y, double w, double h)
    {
        Assert.Single(SaveValidation.Validate(ShowWithPicture(Picture(x, y, w, h))));
        Assert.Single(SaveValidation.Validate(Samples.Template() with { PictureBoxes = [Picture(x, y, w, h)] }));
    }

    [Fact]
    public void SLD_030_a_picture_without_a_media_path_is_refused()
    {
        Assert.Single(SaveValidation.Validate(ShowWithPicture(Picture(file: null))));
        Assert.Single(SaveValidation.Validate(Samples.Template() with { PictureBoxes = [Picture(file: null)] }));
    }

    [Fact]
    public void SLD_030_a_good_picture_passes_on_a_show_and_a_template()
    {
        Assert.Empty(SaveValidation.Validate(ShowWithPicture(Picture(0, 0, 1, 1))));
        Assert.Empty(SaveValidation.Validate(Samples.Template() with { PictureBoxes = [Picture()] }));
    }
}
