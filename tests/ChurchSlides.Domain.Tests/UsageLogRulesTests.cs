using ChurchSlides.Domain.Ccli;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;

namespace ChurchSlides.Domain.Tests;

/// <summary>What goes into a Service's CCLI usage log (CCLI-002, CCLI-011, CCLI-012, CCLI-014, DEC-011): every found Show, reportable or not..</summary>
public class UsageLogRulesTests
{
    private static readonly DateOnly Day = new(2026, 12, 6);
    private static readonly DateTimeOffset Noon = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private static Show Song(int n, string? ccli = "100", bool publicDomain = false, string? authors = "Writer") => new()
    {
        Id = Fx.I<Show>(n),
        Title = $"Song {n}",
        Kind = ShowKind.Song,
        CategoryId = Fx.I<Category>(1),
        CopyrightPlacement = CopyrightPlacement.FirstSlide,
        Metadata = new SongMetadata { Authors = authors, Copyright = "2020 Music", CcliSongNumber = ccli, IsPublicDomain = publicDomain },
    };

    private static ShowReferenceItem Ref(int item, int show, params int[] skipped) =>
        new() { Id = Fx.I<ServiceItem>(item), ShowId = Fx.I<Show>(show), SkippedSlideIds = [.. skipped.Select(Fx.I<Slide>)] };

    private static Service Service(params ServiceItem[] items) =>
        new() { Id = Fx.I<Service>(1), Name = "Sunday", Date = Day, Items = [.. items] };

    private static Func<Id<Show>, Show?> Catalog(params Show[] shows) => id => shows.FirstOrDefault(s => s.Id == id);

    private static int Number(Id<Show> id) => int.Parse(id.ToString()[^12..], System.Globalization.CultureInfo.InvariantCulture);

    private static IEnumerable<int> Logged(Service service, Func<Id<Show>, Show?> find) =>
        UsageLogRules.Build(service, find, Noon).Entries.Select(e => Number(e.ShowId));

    private static Show Presentation(int n) => new()
    {
        Id = Fx.I<Show>(n),
        Title = $"Talk {n}",
        Kind = ShowKind.Presentation,
        CategoryId = Fx.I<Category>(2),
        CopyrightPlacement = CopyrightPlacement.None,
    };

    [Fact]
    public void CCLI_011_every_found_Show_of_every_Kind_is_logged_with_a_reportable_flag()
    {
        var log = UsageLogRules.Build(Service(Ref(11, 1), Ref(12, 2)), Catalog(Song(1, ccli: "111"), Presentation(2)), Noon);

        Assert.Equal([(1, true), (2, false)], log.Entries.Select(e => (Number(e.ShowId), e.Reportable)));
        Assert.Equal(["111", null], log.Entries.Select(e => e.CcliSongNumber));
    }

    [Fact]
    public void CCLI_011_public_domain_and_numberless_Shows_are_logged_not_reportable()
    {
        var find = Catalog(Song(1), Song(2, publicDomain: true), Song(3, ccli: "  "), Song(4, ccli: null), Song(5) with { Metadata = null });

        var log = UsageLogRules.Build(Service(Ref(11, 1), Ref(12, 2), Ref(13, 3), Ref(14, 4), Ref(15, 5)), find, Noon);

        Assert.Equal([1, 2, 3, 4, 5], log.Entries.Select(e => Number(e.ShowId)));
        Assert.Equal([true, false, false, false, false], log.Entries.Select(e => e.Reportable));
        Assert.Equal(["100", "100", null, null, null], log.Entries.Select(e => e.CcliSongNumber));
    }

    [Fact]
    public void CCLI_011_placeholders_scripture_and_missing_Shows_are_still_left_out()
    {
        var service = Service(
            Ref(11, 1),
            new PlaceholderItem { Id = Fx.I<ServiceItem>(13), Placeholder = new PlaceholderSpec { Label = "Song" } },
            new ScriptureItem { Id = Fx.I<ServiceItem>(14), Scripture = new ScriptureSpec { BibleId = "kjv", Reference = "John 3:16" } },
            Ref(15, 9));

        Assert.Equal([1], Logged(service, Catalog(Song(1))));
    }

    [Fact]
    public void CCLI_011_a_Show_Copy_is_logged_with_its_own_metadata_and_its_origin_Show_Id()
    {
        var forked = new ShowCopyItem { Id = Fx.I<ServiceItem>(12), LocalShow = Song(2, ccli: "222") with { Title = "Forked" }, OriginShowId = Fx.I<Show>(1) };
        var made = new ShowCopyItem { Id = Fx.I<ServiceItem>(13), LocalShow = Song(3, ccli: "333") };

        var log = UsageLogRules.Build(Service(forked, made), Catalog(Song(1, ccli: "111")), Noon);

        Assert.Equal([1, 3], log.Entries.Select(e => Number(e.ShowId)));
        Assert.Equal(["222", "333"], log.Entries.Select(e => e.CcliSongNumber));
        Assert.Equal("Forked", log.Entries[0].Title);
    }

    [Fact]
    public void DEC_011_CCLI_011_an_undisplayed_and_a_skipped_song_are_both_logged_in_service_order()
    {
        // Logging doesn't look at what was shown: a song with every slide skipped is still logged.
        var service = Service(Ref(11, 2, 21, 22), Ref(12, 1));

        Assert.Equal([2, 1], Logged(service, Catalog(Song(1), Song(2))));
    }

    [Fact]
    public void CCLI_012_CCLI_014_the_log_is_a_snapshot_dated_with_the_service_date()
    {
        var log = UsageLogRules.Build(Service(Ref(11, 1)), Catalog(Song(1, ccli: " 7654321 ")), Noon);

        Assert.Equal(Fx.I<Service>(1), log.ServiceId);
        Assert.Equal("Sunday", log.ServiceName);
        Assert.Equal(Day, log.ServiceDate);
        Assert.Equal(Noon, log.LoggedAt);
        var entry = Assert.Single(log.Entries);
        Assert.Equal(new UsageLogEntry { ShowId = Fx.I<Show>(1), Title = "Song 1", Authors = "Writer", Copyright = "2020 Music", CcliSongNumber = "7654321", Reportable = true }, entry);
    }

    [Fact]
    public void CCLI_010_same_content_ignores_logged_at_and_sees_a_swapped_song()
    {
        var find = Catalog(Song(1, ccli: "111"), Song(2, ccli: "222"));
        var first = UsageLogRules.Build(Service(Ref(11, 1)), find, Noon);

        Assert.True(UsageLogRules.SameContent(first, UsageLogRules.Build(Service(Ref(11, 1)), find, Noon.AddHours(1))));
        Assert.False(UsageLogRules.SameContent(first, UsageLogRules.Build(Service(Ref(11, 2)), find, Noon)));
        Assert.False(UsageLogRules.SameContent(first, UsageLogRules.Build(Service(Ref(11, 1)) with { Name = "Evening" }, find, Noon)));
    }

    [Fact]
    public void CCLI_014_the_log_round_trips()
    {
        var log = UsageLogRules.Build(Service(Ref(11, 1)), Catalog(Song(1)), Noon);
        var json = VersionedFile.Serialize(log);

        var loaded = VersionedFile.Deserialize<ServiceUsageLog>(json);

        Assert.Equal(LoadStatus.Ok, loaded.Status);
        Assert.Equal(json, VersionedFile.Serialize(loaded.Value!));
    }
}
