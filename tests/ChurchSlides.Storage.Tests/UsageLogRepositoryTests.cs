using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using static ChurchSlides.Storage.Tests.Samples;

namespace ChurchSlides.Storage.Tests;

/// <summary>The CCLI usage logs in <c>logs/ccli/</c> (CCLI-013, CCLI-014, CCLI-015).</summary>
public class UsageLogRepositoryTests
{
    private static readonly string ServiceFile = $"logs/ccli/{I<Service>(1)}.json";

    private static ServiceUsageLog Log(int service = 1, params string[] numbers) => new()
    {
        ServiceId = I<Service>(service),
        ServiceName = "Sunday",
        ServiceDate = new DateOnly(2026, 12, 6),
        LoggedAt = new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero),
        Entries = [.. numbers.Select((n, i) => new UsageLogEntry { ShowId = I<Show>(i + 1), Title = $"Song {n}", CcliSongNumber = n })],
    };

    [Fact]
    public void CCLI_013_saving_writes_one_file_per_service_and_replaces_it()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);

        Assert.Equal(SaveOutcome.Saved, library.UsageLogs.Save(Log(1, "111", "222")).Outcome);
        Assert.Equal(SaveOutcome.Saved, library.UsageLogs.Save(Log(1, "333")).Outcome);

        Assert.Equal([ServiceFile], temp.Files());
        Assert.Equal(["333"], library.UsageLogs.Load(I<Service>(1))!.Entries.Select(e => e.CcliSongNumber));
    }

    [Fact]
    public void CCLI_013_a_save_from_another_machine_is_simply_replaced()
    {
        using var temp = new TempFolder();
        Assert.True(new FolderLibrary(temp.Path).UsageLogs.Save(Log(1, "111")).Succeeded);
        var library = new FolderLibrary(temp.Path);

        Assert.True(library.UsageLogs.Save(Log(1, "222")).Succeeded);

        Assert.Equal("222", Assert.Single(library.UsageLogs.Load(I<Service>(1))!.Entries).CcliSongNumber);
    }

    [Fact]
    public void CCLI_015_deleting_the_service_keeps_its_log()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        var service = new Service { Id = I<Service>(1), Name = "Sunday", Date = new DateOnly(2026, 12, 6) };
        Assert.True(library.Services.Save(service, null).Succeeded);
        Assert.True(library.UsageLogs.Save(Log(1, "111")).Succeeded);

        Assert.Equal(SaveOutcome.Deleted, library.Services.Delete(service.Id, library.Services.Load(service.Id)!.Stamp).Outcome);

        Assert.Equal([ServiceFile], temp.Files());
        Assert.Single(library.UsageLogs.LoadAll().Logs);
    }

    [Fact]
    public void CCLI_014_a_later_show_edit_does_not_change_a_saved_log()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        Assert.True(library.Shows.Save(Show(1, "Old title"), null).Succeeded);
        Assert.True(library.UsageLogs.Save(Log(1, "111") with
        {
            Entries = [new UsageLogEntry { ShowId = I<Show>(1), Title = "Old title", CcliSongNumber = "111" }],
        }).Succeeded);

        Assert.True(library.Shows.Save(Show(1, "New title"), library.Shows.Load(I<Show>(1))!.Stamp).Succeeded);

        Assert.Equal("Old title", Assert.Single(library.UsageLogs.Load(I<Service>(1))!.Entries).Title);
    }

    [Fact]
    public void CCLI_020_load_all_skips_a_broken_file_and_names_it()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        Assert.True(library.UsageLogs.Save(Log(1, "111")).Succeeded);
        Assert.True(library.UsageLogs.Save(Log(2, "222")).Succeeded);
        File.WriteAllText(temp.Combine("logs", "ccli", $"{I<Service>(3)}.json"), "{ not json");

        var all = library.UsageLogs.LoadAll();

        Assert.Equal([I<Service>(1), I<Service>(2)], all.Logs.Select(l => l.ServiceId));
        Assert.Contains(I<Service>(3).ToString(), Assert.Single(all.Skipped), StringComparison.Ordinal);
        Assert.Null(library.UsageLogs.Load(I<Service>(3)));
    }

    [Fact]
    public void CCLI_020_no_log_folder_gives_nothing()
    {
        using var temp = new TempFolder();
        var all = new FolderLibrary(temp.Path).UsageLogs.LoadAll();

        Assert.Empty(all.Logs);
        Assert.Empty(all.Skipped);
        Assert.Null(new FolderLibrary(temp.Path).UsageLogs.Load(I<Service>(1)));
    }

    [Fact]
    public void CCLI_013_an_empty_service_id_is_refused()
    {
        using var temp = new TempFolder();

        Assert.Equal(SaveOutcome.Invalid, new FolderLibrary(temp.Path).UsageLogs.Save(Log() with { ServiceId = default(Id<Service>) }).Outcome);
        Assert.Empty(temp.Files());
    }
}
