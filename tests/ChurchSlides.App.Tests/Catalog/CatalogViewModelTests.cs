using ChurchSlides.App.Catalog;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Catalog;

/// <summary>The Catalog window's buttons (C2.4b decisions 4-7; CAT-007, SHOW-004, TPL-026).</summary>
public sealed class CatalogViewModelTests : IDisposable
{
    private readonly CatalogHarness h = new();

    private CatalogViewModel Vm => h.ViewModel;

    public void Dispose() => h.Dispose();

    private void Select(string title) => Vm.Search.Selected = Vm.Search.Results.Single(r => r.Title == title);

    [Fact]
    public void CAT_007_new_song_creates_selects_and_opens_it_in_the_editor()
    {
        var worship = h.CategoryNamed("Worship");
        h.Prompts.NewShows.Enqueue(new NewShowAnswer("Blessed Assurance", worship));
        Vm.Search.Text = "zzz"; // a search that hides the new Show

        Vm.NewSongCommand.Execute(null);

        var show = h.ShowTitled("Blessed Assurance");
        Assert.Equal(ShowKind.Song, show.Kind);
        Assert.Equal(worship, show.CategoryId);
        Assert.Equal(CopyrightPlacement.FirstSlide, show.CopyrightPlacement); // SHOW-004
        Assert.Single(show.Slides); // TPL-026
        Assert.NotNull(h.Library.Shows.Load(show.Id));
        Assert.Equal(show.Id, Vm.Search.Selected?.ShowId);
        Assert.Equal([show.Id], h.Opened);
    }

    [Fact]
    public void CAT_007_new_presentation_presets_the_category_filter()
    {
        var welcome = h.CategoryNamed("Welcome");
        Vm.Search.Category = Vm.Search.Categories.Single(c => c.Id == welcome);
        h.Prompts.NewShows.Enqueue(new NewShowAnswer("Announcements", welcome));

        Vm.NewPresentationCommand.Execute(null);

        Assert.Equal(welcome, h.Prompts.LastPreset);
        var show = h.ShowTitled("Announcements");
        Assert.Equal(ShowKind.Presentation, show.Kind);
        Assert.Equal(CopyrightPlacement.None, show.CopyrightPlacement);
    }

    [Fact]
    public void CAT_007_new_without_a_category_filter_presets_the_first_category_by_name()
    {
        h.Prompts.NewShows.Enqueue(null);

        Vm.NewSongCommand.Execute(null);

        Assert.Equal(h.CategoryNamed("Communion liturgy"), h.Prompts.LastPreset);
        Assert.Empty(h.Opened);
        Assert.Equal(11, h.Loaded.Shows.Count);
    }

    [Fact]
    public void CAT_007_an_empty_title_is_refused_with_the_reason()
    {
        h.Prompts.NewShows.Enqueue(new NewShowAnswer("  ", h.CategoryNamed("Hymns")));

        Vm.NewSongCommand.Execute(null);

        Assert.Equal([CatalogOperations.EmptyTitleReason], h.Prompts.Errors);
        Assert.Equal(11, h.Loaded.Shows.Count);
    }

    private const string Pasted = "Fields of Morning\n\nVerse 1\nThe light comes over hills\n\nChorus\nSing out\n\nCCLI Song # 7654321\nAnn Example";

    /// <summary>Answers New Show from text: types the words, then Create (or closes the dialog when <paramref name="create"/> is false).</summary>
    private List<NewShowFromTextViewModel> AnswerFromText(string text, bool create = true, Action<NewShowFromTextViewModel>? change = null)
    {
        var dialogs = new List<NewShowFromTextViewModel>();
        Vm.NewFromTextRequested += dialog =>
        {
            dialogs.Add(dialog);
            dialog.Text = text;
            change?.Invoke(dialog);
            if (create) dialog.CreateCommand.Execute(null);
        };
        return dialogs;
    }

    [Fact]
    public void IMP_003_category_is_preset_like_new_song()
    {
        var dialogs = AnswerFromText(Pasted, create: false);

        Vm.NewFromTextCommand.Execute(null);
        Assert.Equal(h.CategoryNamed("Communion liturgy"), Assert.Single(dialogs).Category!.Id);

        var welcome = h.CategoryNamed("Welcome");
        Vm.Search.Category = Vm.Search.Categories.Single(c => c.Id == welcome);
        Vm.NewFromTextCommand.Execute(null);
        Assert.Equal(welcome, dialogs[1].Category!.Id);
    }

    [Fact]
    public void IMP_003_create_reveals_and_opens_the_new_show()
    {
        var worship = h.CategoryNamed("Worship");
        AnswerFromText(Pasted, change: d => d.Category = d.Categories.Single(c => c.Id == worship));
        Vm.Search.Text = "zzz"; // a search that hides the new Show

        Vm.NewFromTextCommand.Execute(null);

        var show = h.ShowTitled("Fields of Morning");
        Assert.Equal(ShowKind.Song, show.Kind);
        Assert.Equal(worship, show.CategoryId);
        Assert.Equal(["Verse 1", "Chorus"], show.Slides.Select(s => s.Label));
        Assert.Equal("7654321", show.Metadata?.CcliSongNumber);
        Assert.NotNull(h.Library.Shows.Load(show.Id));
        Assert.Equal(show.Id, Vm.Search.Selected?.ShowId);
        Assert.Equal([show.Id], h.Opened);
        Assert.Empty(h.Prompts.Errors);
    }

    [Fact]
    public void IMP_003_cancel_creates_nothing()
    {
        AnswerFromText(Pasted, create: false);

        Vm.NewFromTextCommand.Execute(null);

        Assert.Equal(11, h.Loaded.Shows.Count);
        Assert.Empty(h.Opened);
    }

    [Fact]
    public async Task IMP_001_import_from_freeshow_puts_the_ticked_shows_in_the_catalog()
    {
        var folder = Path.Combine(Path.GetTempPath(), "churchslides-freeshow-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "Shows"));
        try
        {
            File.WriteAllText(Path.Combine(folder, "Shows", "Fields.show"), FreeShowJson("Fields of Morning"));
            File.WriteAllText(Path.Combine(folder, "Shows", "Doxology.show"), FreeShowJson("Doxology")); // in the sample Library
            h.Prompts.Folders.Enqueue(folder);
            FreeShowImportViewModel? dialog = null;
            Vm.ImportFreeShowRequested += d => dialog = d;
            Vm.Search.Category = Vm.Search.Categories.Single(c => c.Id == h.CategoryNamed("Welcome"));

            Vm.ImportFreeShowCommand.Execute(null);
            Assert.NotNull(dialog);
            Assert.Equal(h.CategoryNamed("Welcome"), dialog.Category!.Id); // preset as New Song
            await dialog.ChooseFolderAsync();
            Assert.Equal([FreeShowImportRow.AlreadyInCatalog, null], dialog.Rows.Select(r => r.Note)); // by file name
            dialog.TickAllCommand.Execute(null);
            await dialog.ImportAsync();

            var show = h.ShowTitled("Fields of Morning");
            Assert.Equal(h.CategoryNamed("Welcome"), show.CategoryId);
            Assert.Equal(["Verse"], show.Slides.Select(s => s.Label));
            Assert.NotNull(h.Library.Shows.Load(show.Id));
            Assert.Contains(Vm.Search.Results, r => r.ShowId == show.Id); // the list followed
            Assert.Equal("1 imported", dialog.Status);
            Assert.All(dialog.Rows, r => Assert.Equal(FreeShowImportRow.AlreadyInCatalog, r.Note));
            Assert.Contains("FreeShow import: 1 imported, 0 skipped, 0 failed", h.Log);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string FreeShowJson(string name) => $$"""
        ["id", {
          "name": "{{name}}", "settings": { "activeLayout": "L" }, "meta": {},
          "layouts": { "L": { "slides": [ { "id": "a" } ] } },
          "slides": { "a": { "group": "", "globalGroup": "verse", "items": [ { "lines": [ { "text": [ { "style": "", "value": "words" } ] } ] } ] } }
        }]
        """;

    [Fact]
    public void CAT_007_edit_opens_the_selected_show()
    {
        Select("Doxology");
        Vm.EditCommand.Execute(null);
        Assert.Equal([h.ShowTitled("Doxology").Id], h.Opened);
    }

    [Fact]
    public void CAT_007_commands_that_need_a_show_are_off_with_nothing_selected()
    {
        Vm.Search.Text = "no such show";

        Assert.False(Vm.EditCommand.CanExecute(null));
        Assert.False(Vm.DuplicateCommand.CanExecute(null));
        Assert.False(Vm.RenameCommand.CanExecute(null));
        Assert.False(Vm.ChangeCategoryCommand.CanExecute(null));
        Assert.False(Vm.DeleteCommand.CanExecute(null));
        Assert.True(Vm.NewSongCommand.CanExecute(null));

        Vm.Search.Text = "";
        Assert.True(Vm.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public void DEC_005_duplicate_selects_the_copy_without_opening_it()
    {
        Select("Doxology");

        Vm.DuplicateCommand.Execute(null);

        var copy = h.ShowTitled("Doxology (copy)");
        Assert.NotEqual(h.ShowTitled("Doxology").Id, copy.Id);
        Assert.Equal(copy.Id, Vm.Search.Selected?.ShowId);
        Assert.Empty(h.Opened);
    }

    [Fact]
    public void CAT_007_rename_asks_for_the_title_and_saves_it()
    {
        Select("Doxology");
        h.Prompts.Texts.Enqueue("Old Hundredth");

        Vm.RenameCommand.Execute(null);

        Assert.Equal("Old Hundredth", Vm.Search.Selected?.Title);
        Assert.Equal("Old Hundredth", h.Library.Shows.Load(Vm.Search.Selected!.ShowId)!.Result.Value!.Title);
    }

    [Fact]
    public void CAT_007_change_category_saves_the_chosen_category()
    {
        Select("Doxology");
        var worship = h.CategoryNamed("Worship");
        h.Prompts.Categories.Enqueue(worship);

        Vm.ChangeCategoryCommand.Execute(null);

        Assert.Equal(h.CategoryNamed("Hymns"), h.Prompts.LastPreset);
        Assert.Equal(worship, h.ShowTitled("Doxology").CategoryId);
        Assert.Equal("Worship", Vm.Search.Selected?.Category);
    }

    [Fact]
    public void CAT_007_delete_lists_the_referring_services_and_does_nothing_on_cancel()
    {
        Select("Amazing Grace");
        h.Prompts.Confirms.Enqueue(false);

        Vm.DeleteCommand.Execute(null);

        var message = Assert.Single(h.Prompts.Asked);
        Assert.Contains("Amazing Grace", message);
        Assert.Contains("Sunday Service", message);
        Assert.NotNull(h.Library.Shows.Load(SampleLibrary.AmazingGraceId));
        Assert.NotNull(h.Loaded.FindShow(SampleLibrary.AmazingGraceId));
    }

    [Fact]
    public void CAT_007_delete_confirmed_removes_the_show_from_disk_and_the_list()
    {
        Select("Amazing Grace");
        h.Prompts.Confirms.Enqueue(true);

        Vm.DeleteCommand.Execute(null);

        Assert.Null(h.Library.Shows.Load(SampleLibrary.AmazingGraceId));
        Assert.DoesNotContain(Vm.Search.Results, r => r.ShowId == SampleLibrary.AmazingGraceId);
    }

    [Fact]
    public void CAT_007_a_show_no_service_uses_is_deleted_after_a_plain_question()
    {
        h.Prompts.NewShows.Enqueue(new NewShowAnswer("Spare", h.CategoryNamed("Hymns")));
        Vm.NewSongCommand.Execute(null);
        h.Prompts.Confirms.Enqueue(true);

        Vm.DeleteCommand.Execute(null);

        Assert.DoesNotContain("refer", h.Prompts.Asked[^1]);
        Assert.DoesNotContain(Vm.Search.Results, r => r.Title == "Spare");
    }

    [Theory]
    [InlineData("rename")]
    [InlineData("category")]
    [InlineData("delete")]
    public void Decision_6_a_show_open_in_an_editor_says_so_and_brings_the_editor_forward(string command)
    {
        Select("Amazing Grace");
        h.OpenInEditor.Add(SampleLibrary.AmazingGraceId);

        (command switch
        {
            "rename" => Vm.RenameCommand,
            "category" => Vm.ChangeCategoryCommand,
            _ => Vm.DeleteCommand,
        }).Execute(null);

        Assert.Equal([CatalogOperations.OpenInEditorReason], h.Prompts.Errors);
        Assert.Empty(h.Prompts.Asked);
        Assert.Equal([SampleLibrary.AmazingGraceId], h.Opened);
    }

    [Fact]
    public void LIB_006_a_show_changed_elsewhere_is_reported()
    {
        Select("Doxology");
        var id = Vm.Search.Selected!.ShowId;
        File.Delete(Directory.GetFiles(h.Library.Layout.ShowsFolder, id.Value + "*").Single());
        h.Prompts.Texts.Enqueue("New title");

        Vm.RenameCommand.Execute(null);

        Assert.Contains("changed or deleted elsewhere", Assert.Single(h.Prompts.Errors));
    }

    [Fact]
    public void CAT_002_categories_asks_the_window_for_the_dialog()
    {
        var asked = 0;
        Vm.CategoriesRequested += () => asked++;
        Vm.CategoriesCommand.Execute(null);
        Assert.Equal(1, asked);
    }

    // ---- CAT-009: the usage figures (C10.4 decision 6) ----

    private ServiceUsageLog UsageLog(int service, DateOnly date, params string[] titles) => new()
    {
        ServiceId = new Id<Service>(new Guid(service, 0, 0, new byte[8])),
        ServiceName = $"Service {service}",
        ServiceDate = date,
        LoggedAt = h.Clock.Now,
        Entries = [.. titles.Select(t => new UsageLogEntry { ShowId = h.ShowTitled(t).Id, Title = t })],
    };

    private ShowSearchRow Row(string title) => Vm.Search.Results.Single(r => r.Title == title);

    [Fact]
    public async Task CAT_009_catalog_loads_figures_on_open_with_today_from_the_clock()
    {
        Assert.True(h.Library.UsageLogs.Save(UsageLog(1, new DateOnly(2025, 12, 1), "Welcome", "Doxology")).Succeeded);
        Assert.True(h.Library.UsageLogs.Save(UsageLog(2, new DateOnly(2026, 12, 6), "Welcome")).Succeeded);
        Assert.Null(Row("Welcome").TimesUsed); // blank until read

        await Vm.LoadUsageAsync();

        Assert.Equal((new DateOnly(2026, 12, 6), 1), (Row("Welcome").LastUsed, Row("Welcome").TimesUsed)); // 1 Dec 2025 is before 8 Dec 2025
        Assert.Equal((new DateOnly(2025, 12, 1), 0), (Row("Doxology").LastUsed, Row("Doxology").TimesUsed));
        Assert.Null(Row("Benediction").LastUsed);

        h.Clock.Now = new DateTimeOffset(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
        await Vm.LoadUsageAsync();
        Assert.Equal(2, Row("Welcome").TimesUsed);
    }

    [Fact]
    public async Task CAT_009_a_saved_log_updates_an_open_Catalog()
    {
        Assert.True(h.Library.UsageLogs.Save(UsageLog(1, new DateOnly(2026, 11, 29), "Welcome")).Succeeded);
        await Vm.LoadUsageAsync();

        Vm.OnUsageLogSaved(UsageLog(2, new DateOnly(2026, 12, 6), "Welcome", "Doxology"));
        Assert.Equal((new DateOnly(2026, 12, 6), 2), (Row("Welcome").LastUsed, Row("Welcome").TimesUsed));

        Vm.OnUsageLogSaved(UsageLog(2, new DateOnly(2026, 12, 6), "Doxology")); // the same Service, its song swapped
        Assert.Equal((new DateOnly(2026, 11, 29), 1), (Row("Welcome").LastUsed, Row("Welcome").TimesUsed));
        Assert.Equal(1, Row("Doxology").TimesUsed);
    }

    [Fact]
    public async Task CAT_009_a_log_saved_while_reading_is_kept()
    {
        Assert.True(h.Library.UsageLogs.Save(UsageLog(1, new DateOnly(2026, 11, 29), "Welcome")).Succeeded);
        Vm.OnUsageLogSaved(UsageLog(1, new DateOnly(2026, 11, 29), "Doxology")); // newer than the file read below

        await Vm.LoadUsageAsync();

        Assert.Null(Row("Welcome").TimesUsed);
        Assert.Equal(1, Row("Doxology").TimesUsed);
    }

    [Fact]
    public async Task CAT_009_reading_the_logs_writes_the_count_and_time_to_the_log()
    {
        Assert.True(h.Library.UsageLogs.Save(UsageLog(1, new DateOnly(2026, 11, 29), "Welcome")).Succeeded);
        Assert.True(h.Library.UsageLogs.Save(UsageLog(2, new DateOnly(2026, 12, 6), "Welcome")).Succeeded);

        await Vm.LoadUsageAsync();

        Assert.Matches(@"^Usage figures: 2 logs in \d+ ms$", Assert.Single(h.Log));
    }
}
